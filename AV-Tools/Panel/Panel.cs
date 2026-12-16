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
public class AVPanel: UserControl {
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
 string previousNote="";
 string Back(string key,string actual){
 string raw;
 return rawCase.TryGetValue(key,out raw)&&Upper(raw)==actual?raw:actual;
 }
 const string tag="AV_PREDPISY_2026";
 static readonly string[] keys="Název|Číslo|Druh|Revize|Polotovar|Číslo sestavy|Číslo kusovníku|Jazyk|Hrubá hmotnost|Vyhotovil|Schválil|Datum schválení|Technologie|Povrch".Split('|');
 static readonly string[] autoKeys={"Materiál","Čistá hmotnost","Datum vydání"};
 static readonly string[] links={"$PRPSHEET:\"AV Materiál\"","$PRPSHEET:\"AV Čistá hmotnost\" kg","$PRP:\"SW-Short Date\""};
 static readonly Color ink=Color.FromArgb(24,49,68),accent=Color.FromArgb(0,109,108);
 readonly SldWorks sw;
 ModelDoc2 doc; Sheet sheet; string title,initial="";
 Dictionary<string,string> original=new Dictionary<string,string>();
 Dictionary<string,TextBox> fields=new Dictionary<string,TextBox>();
 readonly Dictionary<string,string> loadedFields=new Dictionary<string,string>();
 bool loadedCaps, hasAvTitle;
 List<string[]> catalog=new List<string[]>();
 CheckBox caps=new CheckBox{Text="VELKÁ PÍSMENA   •   jednotky ponechat",Checked=true,AutoSize=true};
 ComboBox group=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList};
 ListBox choices=new ListBox{Dock=DockStyle.Fill,IntegralHeight=false};
 TextBox phrase=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill};
 TextBox draft=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,AcceptsReturn=true};
 Label info=new Label{Dock=DockStyle.Fill,ForeColor=ink,AutoEllipsis=true};
 Label status=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
 Label autoLabel=new Label{Dock=DockStyle.Fill,ForeColor=accent};
 TextBox filter=new TextBox{Dock=DockStyle.Fill};
 TabControl pages=new TabControl{Dock=DockStyle.Fill};
 static string read(CustomPropertyManager p,string key){
 string v,t;bool resolved;p.Get5("AV "+key,false,out v,out t,out resolved);return v??"";}
 static void write(CustomPropertyManager p,string key,string text){
 if(read(p,key)==text)return;
 if(p.Add3("AV "+key,30,text,2)!=0)throw new Exception("Nezapsáno pole "+key);}
 static IEnumerable<Note> notes(object a){return (a as object[]??new object[0]).OfType<Note>();}
 static string canon(string s){return (s??"").Replace("\r","").Trim();}
 static string Upper(string s){
 return Regex.Replace(s,@"[\p{L}]+(?:·[\p{L}]+)*",m=>{
 string w=m.Value;
 if(Regex.IsMatch(w,@"^(?:kg|g|mg|t|µg|µm|μm|nm|mm|cm|dm|m|km|l|ml|s|ms|min|h|Hz|kHz|MHz|GHz|kW|W|MW|kN|N|Nm|N·m|N·mm|mA|mV|kV|mW|mPa|bar|mbar|Pa|kPa|MPa|GPa|J|kJ|K|°C|Ra|Rz|Rp|Rm|Rt|RSm|Rmr|µ|ks|ot|rad|daN|pH|HV|HRC|mmHg|rpm|kWh|Wh|dB|mol|mmol|ns|µs|mg|mL|mT|mN|μg|µl|mΩ|kΩ|mmHg|rev)$")||Regex.IsMatch(s.Substring(Math.Max(0,m.Index-5),Math.Min(5,m.Index)),@"(?:2768-|\d)$")&&w.Length==1)return w;
 if(Regex.IsMatch(w,@"^(?:[a-z]?[A-Z][a-z]+){2,}$")&&Regex.IsMatch(s.Substring(Math.Max(0,m.Index-1),Math.Min(1,m.Index)),@"[0-9]"))return w;
 return w.ToUpperInvariant();});}
 static Note Find(ModelDoc2 d){
 var v=((DrawingDoc)d).IGetFirstView();
 var found=notes((object)v.GetNotes()).Where(n=>n.TagName==tag||n.GetName()==tag).ToList();
 if(found.Count>1)throw new Exception("Více bloků AV na listu. Zkontroluj kopie.");
 return found.FirstOrDefault();}
 static void Require(bool ok,string msg){if(!ok)throw new Exception(msg);}
 static string Wrap(string data){
 var lines=new List<string>();
 foreach(string row in canon(data).Split('\n')){
 string line="";
 foreach(string w in row.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)){
 Require(w.Length<=62,"Příliš dlouhé slovo. Rozděl text.");
 if(line.Length+w.Length>61){lines.Add(line);line="";}
 line+=(line==""?"":" ")+w;}
 if(line!="")lines.Add(line);}
 Require(lines.Count<=20,"Nad razítko vlož maximálně 20 řádků.");
 return String.Join("\r\n",lines);}
 static void Place(ModelDoc2 d,Sheet h,string data,Note n){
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
 var tf=an.IGetTextFormat(0);tf.CharHeight=.0025;
 an.ISetTextFormat(0,false,tf);
 n.SetTextJustification(1);
 Require(an.SetPosition2(w-.188,.066+.005*count,0),"Nelze umístit poznámku.");
 d.ClearSelection2(true);
 Require(Find(d)!=null,"Zkontroluj značku poznámky. Další vložení zastaveno.");
 }
 static void Style(Sheet h,bool upper){
 foreach(var n in notes((object)h.TitleBlock.GetNotes())){
 string l=n.PropertyLinkedText??"";
 bool change=upper&&Regex.IsMatch(l,"AV (Vyhotovil|Schválil|Druh|Jazyk|Číslo|Revize|Název)") && Upper(n.GetText())==n.GetText().ToUpperInvariant();
 if(n.AllUpperCase!=change)n.AllUpperCase=change;
 if(l.Contains("AV Materiál")){var an=n.IGetAnnotation();var ft=an.IGetTextFormat(0);ft.WidthFactor=n.GetText().Length>17?0.76:1.0;an.ISetTextFormat(0,false,ft);}
 }}
 void Message(string text,bool err=false){status.ForeColor=err?Color.Firebrick:accent;status.Text=text;}
 void Safe(Action a){try{a();}catch(Exception e){Message(e.Message,true);}}
 Button Btn(string label,Action action,bool main=false){
 var b=new Button{Text=label,Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat,BackColor=main?accent:Color.FromArgb(224,238,241),ForeColor=main?Color.White:ink};
 b.FlatAppearance.BorderSize=0;b.Click+=(o,e)=>Safe(action);return b;}
 TableLayoutPanel Grid(Control parent,params int[] rows){
 var g=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=rows.Length,Margin=Padding.Empty};
 g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
 foreach(int row in rows)g.RowStyles.Add(new RowStyle(row>0?SizeType.Absolute:SizeType.Percent,row>0?row*dpi:Math.Abs(row)));
 parent.Controls.Add(g);return g;}
 TabPage Page(string name){var p=new TabPage(name){BackColor=Color.White,Padding=new Padding(5),AutoScroll=true};pages.TabPages.Add(p);return p;}
 void Filter(){
 string q=filter.Text.Trim();
 choices.Items.Clear();
 foreach(var row in catalog.Where(x=>(group.SelectedIndex==0||x[0]==group.Text)&&(q==""||String.Join(" ",x).IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0)))
 choices.Items.Add(row[0]+"  /  "+row[1]);
 if(choices.Items.Count>0)choices.SelectedIndex=0;else{phrase.Clear();info.Text="Žádná shoda.";}}
 void Suggest(){
 if(choices.SelectedIndex<0)return;
 var row=catalog.First(x=>x[0]+"  /  "+x[1]==choices.Text);
 phrase.Text=row[2];info.Text=row[3];}
 void Add(){
 string val=canon(phrase.Text);
 Require(val!=""&&!Regex.IsMatch(val,@"[\[\]]"),"Nejdřív doplň hodnoty místo hranatých závorek.");
 Require(!canon(draft.Text).Split('\n').Any(x=>String.Equals(x,val,StringComparison.OrdinalIgnoreCase)),"Tento řádek už je vybraný.");
 draft.Text=(draft.Text.Trim()+"\r\n"+val).Trim();
 Message("Přidáno do výběru. Použít vloží celý výběr na list.");}
 public AVPanel(SldWorks app,string root){
 sw=app;AutoScaleMode=AutoScaleMode.None;Size=new Size(520,1000);dpi=WindowScale(sw);Font=new Font("Segoe UI",12.5f*dpi,FontStyle.Regular,GraphicsUnit.Pixel);BackColor=Color.White;ForeColor=ink;Padding=new Padding(6);
 catalog=File.ReadAllLines(Path.Combine(root,"Predpisy.txt")).Where(x=>x.Length>0&&!x.StartsWith("#")).Select(x=>x.Split('|')).ToList();
 Require(catalog.All(x=>x.Length==4),"Chyba katalogu předpisů.");
 var g=Grid(this,35,30,-100,40,52);
 g.Controls.Add(Btn("AV   /   Načíst aktivní výkres",Reload));
 g.Controls.Add(caps);g.Controls.Add(pages);g.Controls.Add(Btn("Použít na aktuální list",Apply,true));g.Controls.Add(status);
 var a=Page("Razítko");var form=new TableLayoutPanel{AutoSize=true,Dock=DockStyle.Top,ColumnCount=1};
 form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));a.Controls.Add(form);
 autoLabel.AutoSize=true;autoLabel.MaximumSize=new Size(310,0);form.Controls.Add(autoLabel);
 foreach(var key in keys){
 form.Controls.Add(new Label{Text=key,AutoSize=true,Margin=new Padding(3,6,0,0)});
 var f=new TextBox{Dock=DockStyle.Top};fields[key]=f;form.Controls.Add(f);}
 var b=Page("Předpisy");var gg=Grid(b,31,20,29,-100,89,68,35);
 gg.Controls.Add(group);gg.Controls.Add(new Label{Text="Hledat v oblasti",Dock=DockStyle.Fill});gg.Controls.Add(filter);gg.Controls.Add(choices);gg.Controls.Add(info);gg.Controls.Add(phrase);gg.Controls.Add(Btn("+ Přidat do výběru",Add));
 group.Items.Add("Všechny oblasti");foreach(var s in catalog.Select(x=>x[0]).Distinct())group.Items.Add(s);
 choices.SelectedIndexChanged+=(o,e)=>Suggest();filter.TextChanged+=(o,e)=>Filter();group.SelectedIndexChanged+=(o,e)=>Filter();group.SelectedIndex=0;
 var end=Grid(Page("Výběr"),50,-100,38,38);
 end.Controls.Add(new Label{Dock=DockStyle.Fill,Text="Jeden předpis na řádek. Uprav pořadí nebo připiš vlastní text."});
 end.Controls.Add(draft);end.Controls.Add(Btn("Přidat další předpis",()=>pages.SelectedIndex=1));
 end.Controls.Add(Btn("Odebrat blok AV z listu",Remove));
 foreach(Control a1 in new Control[]{pages,group,filter,choices,draft,phrase,caps,info,autoLabel,status})a1.Font=Font;
 foreach(var f in fields.Values)f.Font=Font;
 autoLabel.MaximumSize=new Size((int)(275*dpi),0);
 caps.CheckedChanged+=(o,e)=>{if(!caps.Checked){
 foreach(var item in fields)item.Value.Text=Back(item.Key,item.Value.Text);
 if(canon(Wrap(Upper(previousNote)))==canon(draft.Text))draft.Text=previousNote;
 }};

 Safe(Reload);}
 internal void ContextChanged(){
 if(doc!=null&&(caps.Checked!=loadedCaps||canon(draft.Text)!=initial||
 fields.Any(entry=>loadedFields[entry.Key]!=entry.Value.Text))){
 Message("Změnil se dokument nebo list. Rozpracovaný obsah panelu zůstal zachovaný. Načtení aktivního výkresu ho nahradí.",true);
 return;
 }
 Safe(Reload);
 }
 void Reload(){
 var d=sw.IActiveDoc2;
 if(d==null||((IModelDoc2)d).GetType()!=3){
 doc=null;sheet=null;initial="";draft.Clear();original.Clear();rawCase.Clear();previousNote="";
 foreach(var field in fields.Values){field.Clear();field.Enabled=false;}
 autoLabel.Text="Otevři výkres.";Message("Otevři výkres a vyber list.");
 return;
 }
 var h=((DrawingDoc)d).IGetCurrentSheet();
 var titleBlock=h.TitleBlock;
 var titleNotes=titleBlock==null?new Note[0]:notes((object)titleBlock.GetNotes()).ToArray();
 hasAvTitle=titleNotes.Any(n=>(n.PropertyLinkedText??"").Contains("AV Název"));
 var note=Find(d);
 if(doc!=d||sheet!=h){rawCase.Clear();previousNote="";}doc=d;sheet=h;title=d.GetTitle();
 initial=note==null?"":canon(note.GetText());draft.Text=initial.Replace("\n","\r\n");
 original.Clear();
 foreach(var field in fields.Values){field.Enabled=hasAvTitle;field.Clear();}
 if(hasAvTitle){
 var p=d.Extension.get_CustomPropertyManager("");
 foreach(string k in keys.Concat(autoKeys)){
 string val=read(p,k);original[k]=val;
 if(fields.ContainsKey(k))fields[k].Text=val.StartsWith("$PRPSHEET:")?"":val;}
 if(fields["Vyhotovil"].Text=="")fields["Vyhotovil"].Text="Albert Vychodil";
 caps.Checked=read(p,"Verzálky")!="0";
 var texts=titleNotes.Select(n=>n.GetText()).ToArray();
 autoLabel.Text="Z modelu   /   "+String.Join("   ",texts.Skip(4).Take(2))+"\r\nDatum   /   "+(texts.Length>8?texts[8]:"");
 }else{
 autoLabel.Text="List má jiný formát. Předpisy můžeš vložit, úpravy razítka jsou dostupné ve formátech AV a VSB.";
 }
 foreach(var entry in fields)loadedFields[entry.Key]=entry.Value.Text;
 loadedCaps=caps.Checked;
 Message(title+"   •   "+h.GetName());}
 void Guard(){
 Require(doc!=null&&sw.IActiveDoc2==doc&&doc.GetTitle()==title&&((DrawingDoc)doc).IGetCurrentSheet()==sheet,"Změnil se list. Klikni na Načíst aktivní výkres.");
 var n=Find(doc);
 Require((n==null?"":canon(n.GetText()))==initial,"Poznámka byla změněna. Znovu načti výkres.");}
 void Remove(){
 Guard();var n=Find(doc);Require(n!=null,"Na listu není blok AV.");
 if(MessageBox.Show(this,"Odebrat poznámku AV z tohoto listu?","Výběr AV",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 doc.ClearSelection2(true);
 Require(n.IGetAnnotation().Select3(false,null)&&doc.Extension.DeleteSelection2(0),"Blok se nepodařilo odebrat.");
 initial="";draft.Clear();Message("Blok AV byl odebrán.");}
 void Apply(){
 Guard();
 var titleBlock=sheet.TitleBlock;
 bool currentHasAvTitle=titleBlock!=null&&notes((object)titleBlock.GetNotes()).Any(n=>(n.PropertyLinkedText??"").Contains("AV Název"));
 Require(hasAvTitle==currentHasAvTitle,"Formát listu se změnil. Znovu načti výkres.");
 string text=draft.Text.Trim();
 Require(!Regex.IsMatch(text,@"[\[\]]|\$PRP|<FONT",RegexOptions.IgnoreCase),"Doplň parametry a používej prostý text.");
 Require(initial==""||text!="","Pro smazání použij Odebrat blok AV.");
 string formatted=Wrap(caps.Checked?Upper(text):text);
 if(!caps.Checked||canon(Wrap(Upper(previousNote)))!=canon(text))previousNote=text;
 if(hasAvTitle){
 var p=doc.Extension.get_CustomPropertyManager("");
 foreach(var kv in original)Require(read(p,kv.Key)==kv.Value,"Změna mimo panel. Načti znovu pole "+kv.Key+".");
 foreach(var k in keys){
 string val=fields[k].Text.Trim();
 if(val==""&&original[k].StartsWith("$PRPSHEET:"))continue;
 if(!caps.Checked||Back(k,val)==val)rawCase[k]=val;
 if(caps.Checked&&!val.StartsWith("$"))val=Upper(val);
 write(p,k,val);}
 for(int j=0;j<3;j++){
 var old=original[autoKeys[j]];
 if(old==""||old.StartsWith("$PRP"))write(p,autoKeys[j],links[j]);}
 write(p,"Verzálky",caps.Checked?"1":"0");
 Style(sheet,caps.Checked);
 }else Require(formatted!="","Nejdřív vyber předpisy k vložení.");
 if(formatted!="")Place(doc,sheet,formatted,Find(doc));
 doc.ForceRebuild3(false);doc.GraphicsRedraw2();
 Reload();Message("Použito. Ověř prostor nad razítkem a ulož výkres.");}
 public static void Run(string root,bool test){
 var sw=(SldWorks)Marshal.GetActiveObject("SldWorks.Application");
 Application.EnableVisualStyles();
 bool owner;
 var mutex=new System.Threading.Mutex(true,"Local\\AVPanelTask"+sw.GetProcessID(),out owner);
 if(!owner){mutex.Dispose();return;}
 var ctrl=new AVPanel(sw,root);
 var pane=sw.CreateTaskpaneView2(Path.Combine(root,"AV.bmp"),"AV • Výkres a předpisy");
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
 var stop=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\AVPanelStop"+pid);
 var process=System.Diagnostics.Process.GetProcessById(pid);
 timer.Tick+=(o,e)=>{try{ctrl.Fit();if(stop.WaitOne(0)||process.HasExited||ctrl.IsDisposed)Application.ExitThread();}catch{Application.ExitThread();}};
 timer.Start();Application.Run();
 } finally {timer.Dispose();try{pane.DeleteView();}catch{}ctrl.Dispose();mutex.ReleaseMutex();mutex.Dispose();}
 }
}
