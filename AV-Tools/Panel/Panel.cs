using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using Note=SolidWorks.Interop.sldworks.Note;
using Label=System.Windows.Forms.Label;
using TextBox=System.Windows.Forms.TextBox;
using Button=System.Windows.Forms.Button;
using CheckBox=System.Windows.Forms.CheckBox;
using ComboBox=System.Windows.Forms.ComboBox;
using Panel=System.Windows.Forms.Panel;
[ComVisible(false)]
public partial class AVPanel: UserControl {
 [StructLayout(LayoutKind.Sequential)] struct Rect {public int Left,Top,Right,Bottom;}
 [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rect rect);
 [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);
 internal void Fit(){
 Rect rect;
 if(GetClientRect(GetParent(Handle),out rect)&&rect.Right>100&&rect.Bottom>100){
 var newSize=new Size(rect.Right,rect.Bottom);
 if(newSize!=Size){ Bounds=new Rectangle(Point.Empty,newSize);PerformLayout();Invalidate(true); }
 }}
 [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
 static float WindowScale(SldWorks app){
 try{return Math.Max(1f,GetDpiForWindow(new IntPtr(app.IFrameObject().GetHWndx64()))/96f);}
 catch(EntryPointNotFoundException){return 1f;}
 }
 float dpi=1;
 readonly Dictionary<string,string> rawCase=new Dictionary<string,string>();

 string Back(string key,string actual){
 string raw;
 return rawCase.TryGetValue(key,out raw)&&Upper(raw)==actual?raw:actual;
 }
 const string tag="AV_PREDPISY_2026";
 static readonly string[] legacyKeys="Název|Číslo|Druh|Revize|Polotovar|Číslo sestavy|Číslo kusovníku|Jazyk|Hrubá hmotnost|Vyhotovil|Schválil|Datum schválení|Technologie|Povrch".Split('|');
 const string ToleranceKey="Všeobecné tolerance";
 static readonly string[] modernKeys="Název|Číslo|Revize|Druh|Polotovar|Všeobecné tolerance|Projekt|Číslo sestavy|Ks na sestavu|Vyhotovil|Schválil".Split('|');
 static readonly string[] keys=legacyKeys.Union(modernKeys).ToArray();
 IEnumerable<string> TitleKeys {get{return modernTitle?modernKeys:legacyKeys;}}
 bool modernTitle;
 static bool IsModernTitle(IEnumerable<Note> titleNotes){
  return titleNotes.Any(n=>LinkedTo(n,ToleranceKey));
 }
 static bool IsModernTitle(Sheet h){
  return h!=null&&h.TitleBlock!=null&&IsModernTitle(notes((object)h.TitleBlock.GetNotes()));
 }
 static bool LinkedTo(Note note,string key){
  return (note.PropertyLinkedText??"").Contains("AV "+key+"\"");
 }
 static string TitleValue(IEnumerable<Note> titleNotes,string key){
  var note=titleNotes.FirstOrDefault(n=>LinkedTo(n,key));
  return note==null?"":canon(note.GetText());
 }
 static string FormatTitleField(string key,string value,bool upper){
  return upper&&key!=ToleranceKey&&!value.StartsWith("$")?Upper(value):value;
 }
 static readonly string[] autoKeys={"Materiál","Čistá hmotnost","Datum vydání"};
 static readonly string[] links={"$PRPSHEET:\"AV Materiál\"","$PRPSHEET:\"AV Čistá hmotnost\" kg","$PRP:\"SW-Short Date\""};
 static readonly Color ink=Color.FromArgb(33,33,33),accent=Color.FromArgb(0,120,199);
 readonly SldWorks sw;
 ModelDoc2 doc; Sheet sheet; string title,initial="";
 Dictionary<string,string> original=new Dictionary<string,string>();
 Dictionary<string,Control> fields=new Dictionary<string,Control>();
 readonly Dictionary<string,string> loadedFields=new Dictionary<string,string>();
 bool loadedCaps, hasAvTitle;
 List<string[]> catalog=new List<string[]>();
 CheckBox caps=new CheckBox{Text="Velká písmena   (zachovat jednotky)",Checked=false,AutoSize=true};
 TextBox phrase=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill};
 TextBox draft=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,AcceptsReturn=true};
 Label info=new Label{Dock=DockStyle.Fill,ForeColor=ink,AutoEllipsis=true};
 Label status=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
 Label autoLabel=new Label{Dock=DockStyle.Fill,ForeColor=accent};

 Deck pages=new Deck{Dock=DockStyle.Fill};
 static string read(CustomPropertyManager p,string key){
 string v,t;bool resolved;p.Get5("AV "+key,false,out v,out t,out resolved);return v??"";}
 static void write(CustomPropertyManager p,string key,string text){
 if(read(p,key)==text)return;
 if(p.Add3("AV "+key,30,text,2)!=0)throw new Exception("Nezapsáno pole "+key);}
 static IEnumerable<Note> notes(object a){return (a as object[]??new object[0]).OfType<Note>();}
 static string canon(string s){return (s??"").Replace("\r","").Trim();}
 static bool ValidToleranceClass(string text){
  foreach(Match m in Regex.Matches(text??"", @"ISO\s+2768:2026(?:,?\s+třída\s+|\s*/\s*)([\p{L}]+)",RegexOptions.IgnoreCase))
   if(!Regex.IsMatch(m.Groups[1].Value,@"^[fmcv]$"))return false;
  return true;
 }
 static string CompactTolerance(string value){
  var text=Regex.Replace(canon(value),@"\s+"," ");
  var current=Regex.Match(text,@"^Všeobecné tolerance lineárních a úhlových rozměrů velikosti dle ISO 2768:2026, třída ([fmcv]), rozsah (?:všechny )?jednotlivě netolerované rozměry velikosti\.$",RegexOptions.IgnoreCase);
  if(current.Success&&Regex.IsMatch(current.Groups[1].Value,@"^[fmcv]$"))return "ISO 2768:2026 / "+current.Groups[1].Value;
  var legacy=Regex.Match(text,@"^Všeobecné rozměrové tolerance dle ISO 2768-1:1989, třída ([fmcv]), rozsah (?:všechny )?jednotlivě netolerované (?:prvky|rozměry)\.$",RegexOptions.IgnoreCase);
  if(!legacy.Success)legacy=Regex.Match(text,@"^Netolerované délkové a úhlové rozměry dle ISO 2768-1:1989, třída ([fmcv])\.$",RegexOptions.IgnoreCase);
  if(legacy.Success&&Regex.IsMatch(legacy.Groups[1].Value,@"^[fmcv]$"))return "ISO 2768-1:1989 / "+legacy.Groups[1].Value;
  return null;
 }
 static string ToleranceStandard(string value){
  var match=Regex.Match(value??"", @"\bISO\s+2768(?:-1)?(?::\d{4})?\b",RegexOptions.IgnoreCase);
  return match.Success?match.Value:"";
 }
 static bool ToleranceNotesContain(string text,string norm){
  return Regex.IsMatch(Regex.Replace(text,@"\s+"," "),Regex.Escape(norm)+@"(?![\d:-])",RegexOptions.IgnoreCase);
 }
 static string Upper(string s){
 return Regex.Replace(s,@"[\p{L}]+(?:·[\p{L}]+)*",m=>{
 string w=m.Value;
 if(w.Length==1&&Regex.IsMatch(s.Substring(0,m.Index),@"(?:třída |TŘÍDA |rozsah |ROZSAH )$"))return w;
 if(Regex.IsMatch(w,@"^(?:kg|g|mg|t|µg|µm|μm|nm|mm|cm|dm|m|km|l|ml|s|ms|min|h|Hz|kHz|MHz|GHz|kW|W|MW|kN|N|Nm|N·m|N·mm|mA|mV|kV|mW|mPa|bar|mbar|Pa|kPa|MPa|GPa|J|kJ|K|°C|Ra|Rz|Rp|Rm|Rt|RSm|Rmr|µ|ks|ot|rad|daN|pH|HV|HRC|mmHg|rpm|kWh|Wh|dB|mol|mmol|ns|µs|mg|mL|mT|mN|μg|µl|mΩ|kΩ|mmHg|rev)$")||Regex.IsMatch(s.Substring(Math.Max(0,m.Index-5),Math.Min(5,m.Index)),@"(?:2768-|\d)$")&&w.Length==1)return w;
 if(Regex.IsMatch(w,@"^(?:[a-z]?[A-Z][a-z]+){2,}$")&&Regex.IsMatch(s.Substring(Math.Max(0,m.Index-1),Math.Min(1,m.Index)),@"[0-9]"))return w;
 return w.ToUpperInvariant();});}
 static Note Find(ModelDoc2 d){
 var v=((DrawingDoc)d).IGetFirstView();
 var found=notes((object)v.GetNotes()).Where(n=>n.TagName==tag||n.GetName()==tag).ToList();
 if(found.Count>1)throw new Exception("Více bloků AV na listu. Zkontroluj kopie.");
 return found.FirstOrDefault();}
 static void Require(bool ok,string msg){if(!ok)throw new Exception(msg);}
 static string Wrap(string data,int max=45){
 var lines=new List<string>();
 foreach(string row in canon(data).Split('\n')){
 string line="";
 foreach(string w in row.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)){
 Require(w.Length<=max,"Příliš dlouhé slovo. Rozděl text.");
 if(line.Length>0&&line.Length+w.Length>=max){lines.Add(line);line="";}
 line+=(line==""?"":" ")+w;}
 if(line!="")lines.Add(line);}
 Require(lines.Count<=20,"Nad razítko vlož maximálně 20 řádků.");
 return String.Join("\r\n",lines);}
 static void Place(ModelDoc2 d,Sheet h,string data,Note n,double[] pos){
 double w=0,y=0;h.GetSize(ref w,ref y);
 var dr=(DrawingDoc)d;
 int count=data.Split('\n').Length;
 Require(w>=.209 && y>.084+.006*count,"Na listu není dost místa.");
 d.ClearSelection2(true);
 if(n==null){
 dr.ActivateView("");
 n=d.IInsertNote(data);
 Require(n!=null,"Poznámku nelze vložit. Ukonči úpravu skici.");
 n.TagName=tag;
 if(n.TagName!=tag)n.SetName(tag);
 }else if(canon(n.GetText())!=canon(data))Require(n.SetText(data),"Nelze upravit poznámku.");
 n.AllUpperCase=false;
 var an=n.IGetAnnotation();
 var tf=an.IGetTextFormat(0);
 var format=d.Extension.GetUserPreferenceTextFormat(0,0);
 tf.TypeFaceName=format==null?"ISOCPEUR":format.TypeFaceName;tf.CharHeight=.0035;
 an.ISetTextFormat(0,false,tf);
 n.SetTextJustification(1);
 Require(an.SetPosition2(pos[0],pos[1],0),"Nelze umístit poznámku.");
 d.ClearSelection2(true);
 Require(Find(d)!=null,"Zkontroluj značku poznámky. Další vložení zastaveno.");
 }
 static readonly Dictionary<string,double> modernCellWidth=new Dictionary<string,double>{
  {"Název",65},{"Číslo",70},{"Revize",20},{"Materiál",46},{"Polotovar",44},
  {ToleranceKey,46},{"Čistá hmotnost",24},{"Projekt",46},{"Číslo sestavy",44},
  {"Ks na sestavu",26},{"Druh",46},{"Vyhotovil",44},{"Schválil",46},{"Datum vydání",44}
 };
 static double NominalHeight(string key){
  return key=="Název"?5.3:key=="Číslo"||key=="Revize"?6.2:key==ToleranceKey?2.8:3.0;
 }
 static double GlyphWidthInCapHeights(string value,FontFamily family,FontStyle style){
  if(String.IsNullOrWhiteSpace(value))return 0;
  using(var cap=new System.Drawing.Drawing2D.GraphicsPath())
  using(var path=new System.Drawing.Drawing2D.GraphicsPath()){
   if(!family.IsStyleAvailable(style))style=FontStyle.Regular;
   cap.AddString("H",family,(int)style,100f,PointF.Empty,StringFormat.GenericTypographic);
   path.AddString(value,family,(int)style,100f,PointF.Empty,StringFormat.GenericTypographic);
   return path.GetBounds().Width/Math.Max(1f,cap.GetBounds().Height);
  }
 }
 static double TitleWidthRatio(string value,FontFamily family,FontStyle style,double nominalHeight,double cellWidth){
  // The actual cap height is used by SOLIDWORKS. Reserve both cell margins and some clearance.
  double width=GlyphWidthInCapHeights(value,family,style)*nominalHeight;
  return width<=0?1:Math.Min(1,(cellWidth-4.5)/width);
 }
 static bool FitModernTitle(Note n,string key){
  var an=n.IGetAnnotation();
  var ft=an.IGetTextFormat(0);if(ft==null)return true;
  double nominal=NominalHeight(key),ratio;
  var style=ft.Bold?FontStyle.Bold:FontStyle.Regular;if(ft.Italic)style|=FontStyle.Italic;
  using(var font=new Font(ft.TypeFaceName,14f,style)){
   ratio=TitleWidthRatio(canon(n.GetText()),font.FontFamily,style,nominal,modernCellWidth[key]);
  }
  double shrink=Math.Min(1,ratio/.78);
  double height=Math.Max(1.8,nominal*shrink);
  double widthFactor=Math.Min(1,ratio*nominal/height);
  bool readable=widthFactor>=.62;
  widthFactor=Math.Max(.62,widthFactor);
  if(Math.Abs(ft.CharHeight-height/1000)>.000001||Math.Abs(ft.WidthFactor-widthFactor)>.005){
   ft.CharHeight=height/1000;ft.WidthFactor=widthFactor;
   Require(an.ISetTextFormat(0,false,ft),"Nepodařilo se upravit velikost hodnoty "+key+".");
  }
  return readable;
 }
 static string Style(Sheet h,bool upper){
  if(h==null||h.TitleBlock==null)return "";
  bool modern=IsModernTitle(h);
  var overflow=new List<string>();
  foreach(var n in notes((object)h.TitleBlock.GetNotes())){
   string l=n.PropertyLinkedText??"";
   bool change=upper&&Regex.IsMatch(l,"AV (Vyhotovil|Schválil|Druh|Jazyk|Číslo|Revize|Název)") && Upper(n.GetText())==n.GetText().ToUpperInvariant();
   if(n.AllUpperCase!=change)n.AllUpperCase=change;
   if(modern){
    var key=modernCellWidth.Keys.FirstOrDefault(k=>LinkedTo(n,k));
    if(key!=null&&!FitModernTitle(n,key))overflow.Add(key);
   }
   else if(l.Contains("AV Materiál")){
    var an=n.IGetAnnotation();var ft=an.IGetTextFormat(0);ft.WidthFactor=n.GetText().Length>17?.76:1.0;an.ISetTextFormat(0,false,ft);
   }
  }
  return String.Join(", ",overflow);
 }
 void Message(string text,bool err=false){status.ForeColor=err?Color.Firebrick:accent;status.Text=text;}
 void Safe(Action a){try{a();}catch(Exception e){Message(e.Message,true);}}
 Button Btn(string label,Action action,bool main=false){
 var b=new Button{Text=label,Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat,BackColor=main?accent:Color.FromArgb(243,243,243),ForeColor=main?Color.White:ink};
 b.FlatAppearance.BorderSize=main?0:1;b.FlatAppearance.BorderColor=Color.FromArgb(202,202,202);b.FlatAppearance.MouseOverBackColor=main?Color.FromArgb(0,92,160):Color.FromArgb(218,237,253);b.Click+=(o,e)=>Safe(action);return b;}
 TableLayoutPanel Grid(Control parent,params int[] rows){
 var g=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=rows.Length,Margin=Padding.Empty};
 g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
 foreach(int row in rows)g.RowStyles.Add(new RowStyle(row>0?SizeType.Absolute:SizeType.Percent,row>0?row*dpi:Math.Abs(row)));
 parent.Controls.Add(g);return g;}
 Panel Page(string name){var p=new Panel{AccessibleName=name,BackColor=Color.White,Padding=new Padding(1,Px(5),1,0),Dock=DockStyle.Fill,Visible=false,AutoScroll=true};pages.TabPages.Add(p);pages.Controls.Add(p);return p;}
 bool Add(){
 string val=canon(phrase.Text);
 string compact=CompactTolerance(val);
 if(modernTitle&&compact!=null){
  fields[ToleranceKey].Text=compact;
  Message("Předpis je připravený v poli všeobecných tolerancí razítka. Použij razítko na list.");
  return true;
 }
 AddText(val,Regex.IsMatch(val,@"^(Obecná geometrická|Všeobecné (rozměrové )?tolerance|Obecné rozměrové tolerance)",RegexOptions.IgnoreCase)?1:0);
 if(!ValidToleranceClass(val))Message("Ověř třídu ISO 2768:2026 podle vydání normy a zadání.",true);
 return false;
 }
 public AVPanel(SldWorks app,string root):this(app,root,1f){}
 internal AVPanel(SldWorks app,string root,float scale){
 pdfHelper=Path.GetFullPath(Path.Combine(root,"PdfExport.py"));
 profilePath=Path.GetFullPath(Path.Combine(root,"..","Standards",ProfileName+".sldstd"));
 sw=app;AutoScaleMode=AutoScaleMode.None;Size=new Size(520,1000);dpi=sw==null?scale:WindowScale(sw);Font=new Font("Segoe UI",12.5f*dpi,FontStyle.Regular,GraphicsUnit.Pixel);BackColor=Color.White;ForeColor=ink;Padding=new Padding(6);
 catalog=File.ReadAllLines(Path.Combine(root,"Predpisy.txt")).Where(x=>x.Length>0&&!x.StartsWith("#")).Select(x=>x.Split('|')).ToList();
 Require(catalog.All(x=>x.Length==4),"Chyba katalogu předpisů.");
 AvPreferences.Initialize();caps.Checked=AvPreferences.DefaultCaps;
 Shell();
 caps.CheckedChanged+=(o,e)=>{
 if(!caps.Checked)foreach(var item in fields.Where(f=>f.Key!=ToleranceKey))item.Value.Text=Back(item.Key,item.Value.Text);
 RenderQueue();};
 if(sw!=null)Safe(Reload);else Message("Náhled  •  bez výkresu");}
 internal void ContextChanged(){
 if(PlacementActive)CancelMarkPlacement();
 if(Dirty()){
 Message("Změnil se dokument nebo list. Rozpracovaný obsah panelu zůstal zachovaný. Načtení aktivního výkresu ho nahradí.",true);
 return;
 }
 Safe(Reload);
 }
 void Reload(){
 Require(!PlacementActive,"Nejdřív umísti značku nebo stiskni Esc.");
 var d=sw.IActiveDoc2;
 if(d==null||((IModelDoc2)d).GetType()!=3){
 doc=null;sheet=null;modernTitle=false;hasAvTitle=false;initial="";draft.Clear();original.Clear();rawCase.Clear();
 UpdateTitleFields();
 foreach(var field in fields.Values){field.Text="";field.Enabled=false;}
 contextLabel.Text="Bez aktivního výkresu";LoadSet();autoLabel.Text="Otevři výkres.";Message("Otevři výkres a vyber list.");
 return;
 }
 var h=((DrawingDoc)d).IGetCurrentSheet();
 var titleBlock=h.TitleBlock;
 var titleNotes=titleBlock==null?new Note[0]:notes((object)titleBlock.GetNotes()).ToArray();
 hasAvTitle=titleNotes.Any(n=>LinkedTo(n,"Název"));
 modernTitle=IsModernTitle(titleNotes);
 UpdateTitleFields();
 var note=Find(d);
 if(doc!=d||sheet!=h){rawCase.Clear();}doc=d;sheet=h;title=d.GetTitle();
 initial=note==null?"":canon(note.GetText());draft.Text=initial.Replace("\n","\r\n");
 original.Clear();
 foreach(var field in fields){
  field.Value.Enabled=hasAvTitle&&TitleKeys.Contains(field.Key);field.Value.Text="";
  UpdateTitleTooltip(field.Key,field.Value);
 }
 if(hasAvTitle){
 var p=d.Extension.get_CustomPropertyManager("");
 foreach(string k in TitleKeys.Concat(autoKeys)){
 string val=read(p,k);original[k]=val;
 if(fields.ContainsKey(k)){
  bool linked=val.StartsWith("$PRPSHEET:");
  fields[k].Text=linked?"":val==""?AvPreferences.TitleDefault(k):val;
  if(linked)tips.SetToolTip(fields[k],"Z modelu: "+TitleValue(titleNotes,k)+". Prázdné pole zachová automatickou vazbu, vlastní hodnota ji nahradí.");
 } }

 var flag=read(p,"Verzálky");
 bool fromTemplate=String.IsNullOrEmpty(d.GetPathName())&&read(p,"Volba verzálek")!="1";
 caps.Checked=fromTemplate||flag==""?AvPreferences.DefaultCaps:flag=="1";
 autoLabel.Text="Materiál   "+TitleValue(titleNotes,"Materiál")+"\r\nHmotnost   "+TitleValue(titleNotes,"Čistá hmotnost")+"\r\nVydáno   "+TitleValue(titleNotes,"Datum vydání");
 }else{
 caps.Checked=AvPreferences.DefaultCaps;
 autoLabel.Text="List má jiný formát. Předpisy můžeš vložit, úpravy razítka jsou dostupné ve formátech AV a VSB.";
 }
 foreach(var entry in fields)loadedFields[entry.Key]=entry.Value.Text;
 loadedCaps=caps.Checked;
 contextLabel.Text=title.EndsWith(" - "+h.GetName())?title:title+"   •   "+h.GetName();
 tips.SetToolTip(contextLabel,contextLabel.Text);LoadSet();UpdatePrimary();Message("Načteno. Vyber předpis nebo uprav razítko.");}
 void Guard(){
 Require(!PlacementActive,"Nejdřív umísti značku nebo stiskni Esc.");
 Require(doc!=null&&sw.IActiveDoc2==doc&&doc.GetTitle()==title&&((DrawingDoc)doc).IGetCurrentSheet()==sheet,"Změnil se list. Klikni na Načíst aktivní výkres.");
 var n=Find(doc);
 Require((n==null?"":canon(n.GetText()))==initial,"Poznámka byla změněna. Znovu načti výkres.");}
 void Remove(){
 Guard();var n=Find(doc);Require(n!=null,"Na listu není blok AV.");
 doc.ClearSelection2(true);
 Require(n.IGetAnnotation().Select3(false,null)&&doc.Extension.DeleteSelection2(0),"Blok se nepodařilo odebrat.");
 initial="";draft.Clear();Message("Blok AV byl odebrán.");}
 void Apply(){
 Guard();
 var titleBlock=sheet.TitleBlock;
 bool currentHasAvTitle=titleBlock!=null&&notes((object)titleBlock.GetNotes()).Any(n=>LinkedTo(n,"Název"));
 Require(hasAvTitle==currentHasAvTitle&&modernTitle==IsModernTitle(sheet),"Formát listu se změnil. Znovu načti výkres.");
 // General tolerances with the full standard scope belong in the title field.
 // Custom ranges and geometric specifications stay in the notes.
 var titleEntries=modernTitle?queue.Where(x=>x.Enabled&&x.Surface==null&&CompactTolerance(x.Text)!=null).ToList():new List<Entry>();
 string titleTolerance=modernTitle?fields[ToleranceKey].Text.Trim():"";
 if(titleEntries.Count>0){
  var values=titleEntries.Select(x=>CompactTolerance(x.Text)).Distinct().ToArray();
  Require(values.Length==1,"Ve výběru jsou různé všeobecné rozměrové tolerance. Nech zapnutý jeden předpis.");
  Require(titleTolerance==""||titleTolerance==values[0],"Výběr a pole všeobecných tolerancí razítka obsahují různé údaje. Sjednoť je, nebo pole razítka vymaž.");
  titleTolerance=values[0];
 }
 string text=String.Join("\r\n",queue.Where(x=>x.Enabled&&x.Surface==null&&!titleEntries.Contains(x)).Select(x=>x.Text)).Trim();
 if(modernTitle){
  Require(!Regex.IsMatch(titleTolerance,@"[\r\n\[\]<>$]"),"Všeobecné tolerance zadej jako krátký prostý zápis.");
  Require(!Regex.IsMatch(fields["Ks na sestavu"].Text.Trim(),@"[^0-9]"),"Počet kusů na sestavu uveď celým kladným číslem.");
  if(fields["Ks na sestavu"].Text.Trim()!="")Require(fields["Ks na sestavu"].Text.Trim().TrimStart('0')!="","Počet kusů musí být kladný.");
  string norm=ToleranceStandard(titleTolerance);
  Require(norm==""||!ToleranceNotesContain(text,norm),"Stejná norma je uvedená v razítku i v předpisu s vlastním rozsahem. Nech úplný předpis nad razítkem a pole razítka vymaž nebo uveď „Viz předpisy“.");
 }
 Require(!Regex.IsMatch(text,@"[\[\]]|\$PRP|<FONT",RegexOptions.IgnoreCase),"Doplň parametry a používej prostý text.");
 var native=queue.FirstOrDefault(x=>x.Enabled&&x.Surface!=null);
 Require(SurfaceKey(ReadSurface(doc,sheet))==SurfaceKey(originalSurface),"Drsnost byla mezitím změněna. Načti znovu výkres.");
 bool removeText=initial!=""&&text=="";
 bool removeSymbol=originalSurface!=null&&native==null;
 if((removeText||removeSymbol)&&MessageBox.Show(this,"Z listu se odebere "+(removeText&&removeSymbol?"blok AV a značka drsnosti":removeText?"blok AV":"značka drsnosti AV")+". Pokračovat?","AV Tools",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 bool toleranceWarning=!ValidToleranceClass(text)||!ValidToleranceClass(titleTolerance);
 string formatted=Wrap(caps.Checked?Upper(text):text);
 var pos=LocateBlock(doc,sheet,formatted.Length==0?0:formatted.Split('\n').Length,native!=null,FinishWidth(native==null?null:native.Surface));
 string titleOverflow="";
 if(hasAvTitle){
 var p=doc.Extension.get_CustomPropertyManager("");
 foreach(var kv in original)Require(read(p,kv.Key)==kv.Value,"Změna mimo panel. Načti znovu pole "+kv.Key+".");
 foreach(var k in TitleKeys){
 string val=k==ToleranceKey?titleTolerance:fields[k].Text.Trim();
 if(val==""&&original[k].StartsWith("$PRPSHEET:"))continue;
 if(!caps.Checked||Back(k,val)==val)rawCase[k]=val;
 val=FormatTitleField(k,val,caps.Checked);
 write(p,k,val);}
 for(int j=0;j<3;j++){
 var old=original[autoKeys[j]];
 if(old==""||old.StartsWith("$PRP"))write(p,autoKeys[j],modernTitle&&j==1?"$PRPSHEET:\"AV Čistá hmotnost\"":links[j]);}
 write(p,"Verzálky",caps.Checked?"1":"0");
 write(p,"Volba verzálek","1");
 doc.ForceRebuild3(false);
 titleOverflow=Style(sheet,caps.Checked);
 // Drawing-level properties are shared across sheets. Fit the same values wherever the new format is used.
 var drawing=(DrawingDoc)doc;
 foreach(string sheetName in (drawing.GetSheetNames() as object[]??new object[0]).OfType<string>()){
  if(sheetName==sheet.GetName())continue;
  try{
   var other=drawing.get_Sheet(sheetName);
   if(IsModernTitle(other)){
    var overflow=Style(other,caps.Checked);
    if(overflow!="")titleOverflow+=(titleOverflow==""?"":", ")+sheetName+" ("+overflow+")";
   }
  }catch(Exception){titleOverflow+=(titleOverflow==""?"":", ")+sheetName+" (ověř šířku)";
  }
 }
 }else Require(formatted!=""||native!=null||removeText||removeSymbol,"Nejdřív vyber předpisy k vložení.");
 if(native!=null)PutSurfaceRow(doc,sheet,native.Surface,pos[2],pos[3]);
 if(formatted!="")Place(doc,sheet,formatted,Find(doc),pos);
 if(removeText)Remove();
 if(removeSymbol)DeleteSurface(doc,sheet);
 doc.ForceRebuild3(false);doc.GraphicsRedraw2();
 string warning=toleranceWarning?"Použito. Ověř třídu ISO 2768:2026 podle vydání normy a zadání.":"";
 if(titleOverflow!="")warning+=(warning==""?"":" ")+"Zkrať příliš dlouhé údaje razítka: "+titleOverflow+". ";
 if(titleEntries.Count>0){queue.RemoveAll(x=>titleEntries.Contains(x));}
 try{RememberSet();}catch(Exception){warning+=(warning==""?"":" ")+"Výběr se nepodařilo uložit lokálně.";}
 Reload();Message(warning==""?"Použito. Zkontroluj pohledy a ulož výkres.":warning,warning!="");}
 public static void Run(string root,bool test){
 var sw=(SldWorks)Marshal.GetActiveObject("SldWorks.Application");
 Application.EnableVisualStyles();
 bool owner;
 var mutex=new System.Threading.Mutex(true,"Local\\AVPanelTask29_"+sw.GetProcessID(),out owner);
 if(!owner){mutex.Dispose();return;}
 var ctrl=new AVPanel(sw,root);
 var pane=sw.CreateTaskpaneView2(Path.Combine(root,"AV.bmp"),"AV Tools 2.9");
 var timer=new System.Windows.Forms.Timer{Interval=500};
 try{
 Require(pane.DisplayWindowFromHandlex64(ctrl.Handle.ToInt64()),"Nelze vložit panel.");
 pane.ShowView();ctrl.Visible=true;ctrl.Fit();
 Application.DoEvents();
 if(test){
 Console.WriteLine(ctrl.status.Text+" / "+ctrl.Size+" / "+ctrl.catalog.Count);
 Require(Upper("Deska 5 mm 2 kg Ra 3,2 µm 50 N·m")=="DESKA 5 mm 2 kg Ra 3,2 µm 50 N·m","Jednotky");
 return;}
 int pid=sw.GetProcessID();
 var stop=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\AVPanelStop29_"+pid);
 var process=System.Diagnostics.Process.GetProcessById(pid);
 var lastDoc=ctrl.doc;var lastSheet=ctrl.sheet;
 timer.Tick+=(o,e)=>{try{ctrl.Fit();
 try{
 var active=sw.IActiveDoc2;
 var currentSheet=active!=null&&((IModelDoc2)active).GetType()==3?((DrawingDoc)active).IGetCurrentSheet():null;
 if(active!=lastDoc||currentSheet!=lastSheet){if(active!=lastDoc)ctrl.SwitchDocumentMode();lastDoc=active;lastSheet=currentSheet;ctrl.ContextChanged();}
 }catch(COMException){}
 if(stop.WaitOne(0)||process.HasExited||ctrl.IsDisposed)Application.ExitThread();}catch{Application.ExitThread();}};
 timer.Start();Application.Run();
 } finally {timer.Dispose();try{pane.DeleteView();}catch{}ctrl.Dispose();mutex.ReleaseMutex();mutex.Dispose();}
 }
}
