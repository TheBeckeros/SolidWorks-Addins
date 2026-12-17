using System;
using System.Collections.Generic;
using System.Linq;
using SolidWorks.Interop.sldworks;
using System.Windows.Forms;
using Button=System.Windows.Forms.Button;
using ComboBox=System.Windows.Forms.ComboBox;
public partial class AVPanel {
 const string LibraryName="Značka z knihovny SW";
 static readonly string[] tokens={"MOD-DIAM","HOLE-DEPTH","HOLE-SPOT","HOLE-SINK","MOD-SPHDIA","MOD-BOX","MOD-PM","MOD-CTPR","MOD-SLP1","MOD-EP","MOD-MMC","MOD-LMC","MOD-FREES","MOD-CF"};
 static readonly string[] sampleSymbols={"Ø","↧","⌴","⌵","SØ","□","±","▷","⊿","Ⓔ","Ⓜ","Ⓛ","Ⓕ","CF"};
 const string WeldName="Značka svaru", GtolName="Geometrická tolerance", DatumName="Značka základny", EdgeName="Hrany neurčitého tvaru", LocalName="Drsnost u hrany";
 static bool Direct(Recipe r){
  return r!=null && new[]{LibraryName,WeldName,GtolName,DatumName,EdgeName,NativeName,LocalName}.Contains(r.Name);
 }
 static readonly string[] weldKeys={"FILL","BUSQ","BUSV","BUSVBR","BUSU","BUSJ","BUSB","SPOT","SEAM","PLUG","BUSBR","BACK","BUTT","SPOTC","SEAMC"};
 static readonly string[] frameKeys={"STRAIGHT","FLAT","CIRC","CYL","LPROF","SPROF","PARA","PERP","ANGULAR","POSI","CONC","SYMMETRY","SRUN","TRUN"};

 static int Option(Recipe r,int index,string value){return Array.IndexOf(r.Fields[index].Split('|')[2].Split(';'),value);}
 static string SymbolCaption(Recipe r,string[] v){
  if(r.Name==NativeName)return FinishText(PackFinish(v));
  if(r.Name==LocalName)return FinishText(new[]{v[0],v[1],FinishCode("0",v[2])});
  if(r.Name==LibraryName)return sampleSymbols[Option(r,0,v[0])]+" "+v[1];
  if(r.Name==GtolName)return String.Join("  │  ",new[]{v[0],(v[2]=="⌀"?"⌀":"")+v[1]+(v[3]=="Bez"?"":" "+v[3]),v[4],v[5],v[6]}.Where(a=>a!=""));
  if(r.Name==WeldName)return String.Format(r.Pattern,v.Cast<object>().ToArray()).Trim()+(v[5]=="Ano"?" • po obvodu":"")+(v[6]=="Ano"?" • montážní":"")+(v[7]=="Ano"?" • střídavě":"");
  return String.Format(r.Pattern,v.Cast<object>().ToArray());
 }
 bool QuickSurface(string[] v){
  Require(SurfaceKey(ReadSurface(doc,sheet))==SurfaceKey(originalSurface),"Drsnost se změnila mimo panel. Obnov list.");
  var note=Find(doc);
  var pos=LocateBlock(doc,sheet,note==null?0:initial.Split('\n').Length,true,FinishWidth(PackFinish(v)));
  var previous=note==null?null:(double[])note.IGetAnnotation().GetPosition();
  if(previous!=null)Require(note.IGetAnnotation().SetPosition2(pos[0],pos[1],0),"Nelze přesunout blok nad značku.");
  try{PutSurfaceRow(doc,sheet,PackFinish(v),pos[2],pos[3]);}
  catch{if(previous!=null)note.IGetAnnotation().SetPosition2(previous[0],previous[1],0);throw;}
  originalSurface=ReadSurface(doc,sheet);
  Require(originalSurface!=null,"Zkontroluj značku na listu a obnov obsah panelu.");
  bool pending=changed;
  SetSurface(v);changed=pending;
  if(!pending){
   try{RememberSet();}catch(Exception){Message("Značka vložena, lokální kopii nelze uložit.",true);return false;}
  }
  return true;
 }
 static Annotation LocalSurface(ModelDoc2 d,string[] v,double[] xy){
  var s=d.Extension.InsertSurfaceFinishSymbol3(v[2][0]-'0',1,xy[0],xy[1],0,0,0,"","","","","","","");
  Require(s!=null,"Vyber hranu v pohledu pro místní drsnost.");
  var a=s.IGetAnnotation();
  try{
   SetSurfaceTexture(s,v[0]+" "+v[1].Replace('.',','));
   Require(a.GetAttachedEntityCount3()>0,"Drsnost nelze připojit k tomuto výběru.");
   Require(a.SetPosition2(xy[0],xy[1],0),"Drsnost nelze umístit.");
   a.SetName("AVTOOLS_Local_"+Guid.NewGuid().ToString("N"));return a;
  }catch{RemoveSurfaceAnnotation(d,a);throw;}
 }
 static Annotation Datum(ModelDoc2 d,string label,double[] xy){
  for(var v=((DrawingDoc)d).IGetFirstView();v!=null;v=v.IGetNextView()){
   var tags=v.GetDatumTags() as object[];
   if(tags!=null)Require(!tags.OfType<DatumTag>().Any(z=>z.GetLabel()==label),"Tato základna už na listu je.");
  }
  var mark=d.IInsertDatumTag2();
  Require(mark!=null,"Na vybraný prvek nelze vložit základnu.");
  var a=mark.IGetAnnotation();
  try{
   Require(mark.GetLabel()==label||mark.SetLabel(label),"SOLIDWORKS odmítl označení základny.");
   Require(a.GetAttachedEntityCount3()>0,"Základnu nelze připojit k vybranému prvku.");
   Require(a.SetPosition2(xy[0],xy[1],0),"Základnu nelze umístit.");
   a.SetName("AVTOOLS_Local_"+Guid.NewGuid().ToString("N"));return a;
  }catch{RemoveSurfaceAnnotation(d,a);throw;}
 }
 Annotation LibraryNote(string[] v,bool local,double[] xy){
  var token=tokens[Option(current,0,v[0])];
  var n=doc.IInsertNote("<"+token+">"+v[1]);
  Require(n!=null,"Symbol nelze vložit.");
  var a=n.IGetAnnotation();
  try{
   Require(a.SetName("AVTOOLS_Symbol_"+Guid.NewGuid().ToString("N")),"Nelze označit symbol.");
   a.SetLeader3(local?1:0,1,false,false,false,false);
   Require(!local||a.GetAttachedEntityCount3()>0,"Značku nelze připojit k výběru.");
   Require(a.SetPosition2(xy[0],xy[1],0),"Popis nelze umístit.");
   return a;
  }catch{RemoveSurfaceAnnotation(doc,a);throw;}
 }
 void InsertRecipeNow(){
  Require(current!=null&&!Direct(current)&&validRecipe&&current.Validate(Values())==null,"Vyber platný textový předpis.");
  InsertStandaloneNote(Formatted());
 }
 void InsertStandaloneNote(string raw){
  Guard();
  Require(((DrawingDoc)doc).GetEditSheet(),"Ukonči úpravu formátu listu.");
  string text=canon(raw);
  Require(text!=""&&!System.Text.RegularExpressions.Regex.IsMatch(text,@"[\[\]<>$]"),"Doplň údaje předpisu prostým textem.");
  var data=Wrap(caps.Checked?Upper(text):text);
  double width=0,height=0;sheet.GetSize(ref width,ref height);
  var titleBounds=TitleBounds(sheet,width,height);
  var spot=ComputeBlockLocation(width,height,titleBounds.Left,titleBounds.Top,
   data.Split('\n').Length,false,SheetObstacles((DrawingDoc)doc,true));
  doc.ClearSelection2(true);
  ((DrawingDoc)doc).ActivateView("");
  var n=doc.IInsertNote(data);
  Require(n!=null,"Samostatnou poznámku nelze vložit.");
  var ann=n.IGetAnnotation();
  try{
   n.AllUpperCase=false;
   var format=ann.IGetTextFormat(0);
   var preferred=doc.Extension.GetUserPreferenceTextFormat(0,0);
   format.TypeFaceName=preferred==null?"ISOCPEUR":preferred.TypeFaceName;
   format.CharHeight=.0035;
   Require(ann.ISetTextFormat(0,false,format),"Nelze nastavit formát poznámky.");
   n.SetTextJustification(1);
   ann.SetLeader3(0,1,false,false,false,false);
   Require(ann.SetName("AVTOOLS_Note_"+Guid.NewGuid().ToString("N")),"Nelze označit poznámku.");
   Require(ann.SetPosition2(spot[0],spot[1],0),"Nelze umístit samostatnou poznámku.");
  }catch{RemoveSurfaceAnnotation(doc,ann);throw;}
  doc.ClearSelection2(true);
  doc.GraphicsRedraw2();
  Message("✓ Samostatná poznámka vložena na list.");
 }
 bool UsesCursor(){
  return Direct(current)&&current.Name!=NativeName&&(current.Name!=EdgeName||InputValue(inputs[0])=="Vybraná hrana");
 }
 void PlacementControls(bool enabled){
  pages.Enabled=nativeMenu.Enabled=enabled;
  foreach(var button in navigation)button.Enabled=enabled;
  UpdatePrimary();
 }
 void InsertDirect(bool forceAutomatic=false){
  Guard();Require(((DrawingDoc)doc).GetEditSheet(),"Ukonči úpravu formátu listu.");var v=Values();
  Require(validRecipe&&current.Validate(v)==null,"Zkontroluj vyplněné hodnoty.");
  if(current.Name==NativeName){if(!QuickSurface(v))return;}
  else{
   bool local=current.Name==LibraryName?v[2]=="Vybraný prvek":current.Name==EdgeName?v[0]=="Vybraná hrana":current.Name!=GtolName||v[7]!="Volný rámeček";
   if(local)Require(doc.ISelectionManager.GetSelectedObjectCount2(-1)==1&&doc.ISelectionManager.GetSelectedObjectsDrawingView2(1,-1)!=null,"Vyber jeden prvek v pohledu.");
   Func<double,double,Annotation> create=(x,y)=>{
   var xy=new[]{x,y};
   if(!local){doc.ClearSelection2(true);((DrawingDoc)doc).ActivateView("");}
   Annotation added;
   switch(current.Name){
    case LibraryName:added=LibraryNote(v,local,xy);break;
    case EdgeName:added=InsertEdgeMark(doc,sheet,v[1],v[2],local,xy[0],xy[1]);break;
    case WeldName:
     added=InsertNativeWeld(doc,sheet,weldKeys[Option(current,0,v[0])],new[]{"arrow","other","both"}[Option(current,1,v[1])],
       v[2].Replace('.',','),v[3].Replace('×','x').Replace('.',','),v[5]=="Ano",v[6]=="Ano",v[7]=="Ano",v[4],xy[0],xy[1]);break;
    case GtolName:
     added=InsertNativeGtol(doc,sheet,frameKeys[Option(current,0,v[0])],v[1].Replace('.',','),v[2]=="⌀",v[3]=="Bez"?"":v[3],v[4],v[5],v[6],xy[0],xy[1]);break;
    case DatumName:added=Datum(doc,v[0],xy);break;
    case LocalName:added=LocalSurface(doc,v,xy);break;
    default:throw new InvalidOperationException();
   }
   return added;
   };
   if(UsesCursor()&&!forceAutomatic){
    BeginMarkPlacement(doc,sheet,create,(ok,error)=>{
     PlacementControls(true);
     Message(error??(ok?"Značka umístěna.":"Umístění zrušeno."),error!=null);
    });
    if(PlacementActive){PlacementControls(false);Message("Klikni na list pro umístění. Pravé tlačítko nebo Esc zruší vložení.");}
    return;
   }
   var point=MarkLocation(doc,sheet,current.Name==WeldName||current.Name==GtolName&&local,local,current.Name==EdgeName&&!local);
   var attachedView=local?(double[])doc.ISelectionManager.GetSelectedObjectsDrawingView2(1,-1).GetOutline():null;
   var result=create(point[0],point[1]);
   doc.ClearSelection2(true);
   if(local){
    bool placed=false;
    try{placed=RefineLeader(doc,sheet,result,current.Name,attachedView);}catch(System.Runtime.InteropServices.COMException){placed=false;}
    if(!placed){doc.GraphicsRedraw2();Message("Značka vložena. Zkontroluj a případně přesuň odkazovou čáru.",true);return;}
   }
  }
  UpdatePrimary();doc.GraphicsRedraw2();Message("Značka na listu. Ověř polohu a návaznost na prvek.");
 }

 // IDs from the installed SOLIDWORKS 2026 swCommands_e type library.
 Button NativeCommands(){
  var menu=new ContextMenuStrip{Font=Font};
  var button=Btn("Další značky SOLIDWORKS  ▾",()=>{});
  button.Disposed+=(o,e)=>menu.Dispose();
  Action<string,int> add=(title,id)=>menu.Items.Add(title,null,(o,e)=>Safe(()=>{
   Guard();Require(sw.RunCommand(id,""),"Tento příkaz není pro aktuální výběr dostupný.");
   Message("Dokonči příkaz v SOLIDWORKSu • "+title);
  }));
  add("Značka svaru",131);add("Housenka svaru",516);add("Zakončení svaru",517);
  menu.Items.Add(new ToolStripSeparator());
  add("Geometrická tolerance",58);add("Základna",114);add("Dílčí základna",122);add("Drsnost povrchu",112);
  menu.Items.Add(new ToolStripSeparator());
  add("Popis díry",121);add("Kosmetický závit",115);add("Kóta zkosení",366);
  add("Značka středu",95);add("Osa",425);add("Značka kolíku",369);
  menu.Items.Add(new ToolStripSeparator());
  add("Pozice kusovníku",37);add("Sdružené pozice",319);add("Značka revize",457);add("Revizní obláček",3052);add("Lomená odkazová čára",367);
  button.Click+=(o,e)=>menu.Show(button,new System.Drawing.Point(0,0),ToolStripDropDownDirection.AboveRight);
  return button;
 }
}
