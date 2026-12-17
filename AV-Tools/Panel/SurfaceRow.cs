using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using SolidWorks.Interop.sldworks;
using SurfaceView = SolidWorks.Interop.sldworks.View;

public partial class AVPanel {
 const string ExtraPrefix="AVTOOLS_RoughnessExtra_";
 internal const string SingleFinish="Jen hlavní značka", LegacyFinish="Celá značka v závorce",
  ListFinish="Výjimky v závorce", EmptyFinish="Prázdná značka v závorce";
 static readonly string[] FinishModes={SingleFinish,LegacyFinish,ListFinish,EmptyFinish};

 static string[] ExceptionsFor(string[] v){
  if(v.Length<4||v[2]!=ListFinish)return new string[0];
  return v[3].Split(';').Select(x=>x.Trim().Replace('.',',')).Select(x=>Regex.IsMatch(x,@"^R[az]\s*")?
     x.Substring(0,2)+" "+x.Substring(2).Trim():v[0]+" "+x).ToArray();
 }
 static string FinishId(string s){
  var m=Regex.Match(s,@"^(Ra|Rz) ([0-9]{1,4}(?:[.,][0-9]{1,5})?)$");
  if(!m.Success)return null;
  decimal number=decimal.Parse(m.Groups[2].Value.Replace(',','.'),CultureInfo.InvariantCulture);
  return number<=0?null:m.Groups[1].Value+number.ToString("0.#####",CultureInfo.InvariantCulture);
 }
 internal static string ValidateFinish(string[] v){
  string id=FinishId(v[0]+" "+v[1]);
  if(id==null)return "Zadej kladnou hodnotu v µm.";
  if(v.Length>4&&(v[4].Length!=1+ExceptionsFor(v).Length||!Regex.IsMatch(v[4],"^[012]+$")))return "Zkontroluj volbu úběru.";
  if(v[2]!=ListFinish)return null;
  if(v.Length<4||v[3].Trim()=="")return "Vyber alespoň jednu výjimku.";
  var items=ExceptionsFor(v);
  if(items.Length>5)return "Do jedné řady se vejde nejvýše pět výjimek.";
  var unique=new HashSet<string>{id};
  foreach(string item in items){
   var key=FinishId(item);
   if(key==null)return "Výjimky odděl středníkem, např. 0,8; 1,6; Rz 10.";
   if(!unique.Add(key))return "Každou hodnotu uveď jednou včetně hlavní značky.";
  }
  return null;
 }
 // The old single digit means unrestricted processing, including in AVSET2.
 static string FinishCode(string mode,string methods){
  return methods.All(c=>c=='0')?mode:mode+"T"+methods;
 }
 static string RowMethods(string[] row){
  int count=row.Length-2;
  Require(Regex.IsMatch(row[2],@"^[0-3](T[012]{1,6})?$")&&(row[2].Length==1||row[2].Length==count+2),"Neplatná volba úběru.");
  return row[2].Length==1?new string('0',count):row[2].Substring(2);
 }
 static string[] PackFinish(string[] v){
  var code=Array.IndexOf(FinishModes,v[2]);
  Require(code>=0&&ValidateFinish(v)==null,"Zkontroluj hodnoty drsností.");
  var types=v.Length>4?v[4]:new string('1',1+ExceptionsFor(v).Length);
  Require(types.Length==1+ExceptionsFor(v).Length&&Regex.IsMatch(types,"^[012]+$"),"Vyber úběr pro každou drsnost.");
  return new[]{v[0],v[1].Replace('.',','),FinishCode(code.ToString(),types)}.Concat(ExceptionsFor(v)).ToArray();
 }
 static string[] UnpackFinish(string[] row){
  Require(row.Length>=3&&row[2].Length>0&&(row[2][0]=='2'?row.Length>3:row.Length==3),"Neplatná řada drsností.");
  var methods=RowMethods(row);
  var v=new[]{row[0],row[1],FinishModes[row[2][0]-'0'],String.Join("; ",row.Skip(3)),methods};
  Require(ValidateFinish(v)==null&&SurfaceKey(PackFinish(v))==SurfaceKey(row),"Neplatná drsnost.");
  return v;
 }
 static string FinishText(string[] row){
  return FinishValues(row)+"  ·  úběr "+String.Join(" / ",RowMethods(row).Select(c=>new[]{"volný","povinný","zakázaný"}[c-'0']));
 }
 static string FinishValues(string[] row){
  var main=row[0]+" "+row[1];
  if(row[2][0]=='1')return "( "+main+" ) µm";
  if(row[2][0]=='3')return main+" µm  ( základní značka )";
  return main+(row[2][0]=='2'?"  ( "+String.Join(" · ",row.Skip(3))+" )":"")+" µm";
 }
 static double FinishPitch(string value){return value==""?.015:.027+Math.Max(0,value.Length-6)*.0025;}
 static double FinishWidth(string[] row){
  if(row==null||row[2][0]=='0'||row[2][0]=='1')return PrescriptionSurfaceWidth;
  return Math.Max(PrescriptionSurfaceWidth,.021+FinishPitch(row[0]+" "+row[1])+(row[2][0]=='3'?.015:row.Skip(3).Sum(x=>FinishPitch(x))));
 }
 static string ExtraTag(int i){return ExtraPrefix+i+"_";}
 static IEnumerable<Annotation> ManagedFinish(SurfaceView view){
  for(var a=view.GetFirstAnnotation3();a!=null;a=a.GetNext3()){
   string n=a.GetName()??"";
   if(n.StartsWith(SurfaceMark)||n.StartsWith(SurfaceLeft)||n.StartsWith(SurfaceRight)||n.StartsWith(ExtraPrefix))yield return a;
  }
 }
 static string[] ReadFinishExtras(SurfaceView view,string[] main){
  var items=ManagedFinish(view).Where(a=>a.GetName().StartsWith(ExtraPrefix)).OrderBy(a=>a.GetName()).ToList();
  if(items.Count==0)return main;
  Require(main[2]=="1","Ve skupině drsností chybí závorka. Obnov obě závorky nebo odeber skupinu.");
  var extra=items.Select(a=>GetSurfaceTexture((SFSymbol)a.GetSpecificAnnotation()).Trim()).ToArray();
  if(extra.Length==1&&extra[0]==""){main[2]="3";return main;}
  main[2]="2";
  var row=main.Concat(extra).ToArray();UnpackFinish(row);return row;
 }
 static void WriteFinish(ModelDoc2 d,Sheet h,string[] row,double x,double y){
  var view=SurfaceSheetView(d,h,true);
  DeleteFinishBlock(d,FinishBlock(view));
  bool series=row[2][0]=='2'||row[2][0]=='3';
  var methods=RowMethods(row);
  PutMainSurface(d,h,methods[0]-'0',row[0],row[1],row[2][0]=='1',x,y);
  string[] extras=row[2][0]=='3'?new[]{""}:row.Skip(3).ToArray();
  double next=x+FinishPitch(row[0]+" "+row[1]);
  if(series){
   PutSurfaceBracket(d,view,SurfaceLeft,"(",next-.0035,y+.0074,.0066);
   next+=.005;
  }
  for(int i=0;i<extras.Length;i++){
   var a=FindSurfaceAnnotation(view,ExtraTag(i));
   SFSymbol symbol;
   if(a!=null&&((GetSurfaceTexture((SFSymbol)a.GetSpecificAnnotation()).Trim()=="")!=(extras[i]==""))){
    RemoveSurfaceAnnotation(d,a);a=null;
   }
   if(a==null){
    d.ClearSelection2(true);
    symbol=d.Extension.InsertSurfaceFinishSymbol3(extras[i]==""?0:methods[i+1]-'0',SurfaceNoLeader,next,y,0,SurfaceNoLay,SurfaceNoArrow,"","","","","","","");
    Require(symbol!=null,"Nepodařilo se vytvořit výjimku drsnosti.");
    a=symbol.IGetAnnotation();
    if(!a.SetName(ExtraTag(i)+Guid.NewGuid().ToString("N"))){RemoveSurfaceAnnotation(d,a);throw new Exception("Nelze označit výjimku.");}
   }else symbol=(SFSymbol)a.GetSpecificAnnotation();
   if(extras[i]!=""){SetSurfaceProcess(symbol,methods[i+1]-'0');SetSurfaceTexture(symbol,extras[i]);}
   Require(a.SetPosition2(next,y,0),"Výjimku nelze umístit.");
   next+=FinishPitch(extras[i]);
  }
  foreach(var a in ManagedFinish(view).Where(a=>a.GetName().StartsWith(ExtraPrefix)).ToArray())
    if(!Enumerable.Range(0,extras.Length).Any(i=>a.GetName().StartsWith(ExtraTag(i))))RemoveSurfaceAnnotation(d,a);
  if(series)PutSurfaceBracket(d,view,SurfaceRight,")",next-.008,y+.0074,.0066);
  if(row[2][0]!='0')BakeFinish(d,view,row,x,y);d.GraphicsRedraw2();
 }
 public static void PutSurface(ModelDoc2 d,Sheet h,string parameter,string value,bool brackets,double x,double y){
  PutSurfaceRow(d,h,new[]{parameter,value.Replace('.',','),brackets?"1":"0"},x,y);
 }
 internal static void PutSurfaceRow(ModelDoc2 d,Sheet h,string[] row,double x,double y){
  UnpackFinish(row);
  double w=0,t=0;h.GetSize(ref w,ref t);
  Require(x>=.008&&y>0&&x+FinishWidth(row)-.008<=w&&y+.015<t,"Řada drsností přesahuje list.");
  var before=ReadSurface(d,h);
  var view=SurfaceSheetView(d,h,false);
  var old=FindSurfaceAnnotation(view,SurfaceMark);
  var block=FinishBlock(view);
  if(block!=null)Require(block.Definition.GetInstanceCount()==1,"Odděl kopie bloku drsností před úpravou.");
  var point=block!=null?(double[])block.InstancePosition.ArrayData:old==null?null:(double[])old.GetPosition();
  if(block!=null){double scale=SheetScale(h);point[0]*=scale;point[1]*=scale;}
  Require(old==null||before!=null,"Neznámá drsnost AV. Nejdřív ji zkontroluj na listu.");
  try{
   WriteFinish(d,h,row,x,y);
   Require(SurfaceKey(ReadSurface(d,h))==SurfaceKey(row),"SOLIDWORKS neuložil celou řadu drsností.");
  }catch(Exception ex){
   try{if(before==null)DeleteSurface(d,h);else WriteFinish(d,h,before,point[0],point[1]);}
   catch(Exception failure){throw new Exception(ex.Message+" Obnovení selhalo. "+failure.Message);}
   throw;
  }
 }
}
