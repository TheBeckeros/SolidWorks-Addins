using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;
using System.IO;

public partial class AVPanel {
 sealed class Deck:Panel {
  public List<Panel> TabPages=new List<Panel>();
  public event Action Changed;
  int index=-1;
  public Panel SelectedTab {get{return index<0?null:TabPages[index];}set{SelectedIndex=TabPages.IndexOf(value);}}
  public int SelectedIndex {get{return index;}set{
   if(value<0||index==value)return;
   SuspendLayout();index=value;
   foreach(var p in TabPages)p.Visible=p==SelectedTab;
   SelectedTab.BringToFront();ResumeLayout(true);SelectedTab.Invalidate(true);
   if(Changed!=null)Changed();
  }}
 }
 Label contextLabel;
 readonly List<Button> navigation=new List<Button>();
 readonly Color secondary=Color.FromArgb(74,74,74);
 Label Section(string text){
  var l=Caption(text,true);l.ForeColor=Color.FromArgb(40,40,40);l.BackColor=Color.FromArgb(237,237,237);
  l.Margin=new Padding(0,3,0,3);l.Padding=new Padding(Px(7),0,0,0);l.Dock=DockStyle.Fill;return l;
 }
 Button Command(string name,string help,Action action){
  var b=Btn("",action);b.AccessibleName=help;b.Margin=new Padding(1,2,1,2);
  b.BackColor=Color.White;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(219,235,250);
  tips.SetToolTip(b,help);
  b.Paint+=(o,e)=>DrawGlyph(e.Graphics,b.ClientRectangle,name,b.Enabled?name=="delete"?Color.Firebrick:accent:Color.Silver);
  return b;
 }
 static void DrawGlyph(Graphics g,Rectangle bounds,string name,Color color){
  var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
  float size=Math.Min(bounds.Width,bounds.Height)*.71f;
  g.TranslateTransform(bounds.Left+(bounds.Width-size)/2,bounds.Top+(bounds.Height-size)/2);
  g.ScaleTransform(size/24f,size/24f);
  using(var p=new Pen(color,1.8f)){
   p.StartCap=p.EndCap=LineCap.Round;
   switch(name){
    case "search":g.DrawEllipse(p,3,3,13,13);g.DrawLine(p,14,14,21,21);break;
    case "copy":g.DrawRectangle(p,8,7,12,15);g.DrawLines(p,new[]{new Point(5,17),new Point(3,17),new Point(3,2),new Point(15,2),new Point(15,4)});break;
    case "save":g.DrawRectangle(p,3,3,18,18);g.DrawRectangle(p,7,3,9,6);g.DrawRectangle(p,7,13,10,8);break;
    case "delete":g.DrawLines(p,new[]{new Point(5,7),new Point(6,21),new Point(18,21),new Point(19,7)});g.DrawLine(p,3,5,21,5);g.DrawLine(p,9,2,15,2);g.DrawLine(p,10,9,10,17);g.DrawLine(p,14,9,14,17);break;
    case "edit":g.DrawPolygon(p,new[]{new Point(3,21),new Point(4,16),new Point(17,3),new Point(21,7),new Point(8,20)});g.DrawLine(p,14,6,18,10);break;
    case "up":case "down":if(name=="down"){g.TranslateTransform(24,24);g.RotateTransform(180);}
     g.DrawLine(p,12,4,12,20);g.DrawLine(p,12,4,5,11);g.DrawLine(p,12,4,19,11);break;
    case "reload":g.DrawArc(p,4,4,16,16,8,309);g.DrawLines(p,new[]{new Point(18,2),new Point(18,7),new Point(13,7)});break;
    case "undo":g.DrawArc(p,7,7,14,13,-95,210);g.DrawLine(p,14,7,3,7);g.DrawLine(p,3,7,8,2);g.DrawLine(p,3,7,8,12);break;
    case "check":g.DrawRectangle(p,4,3,16,18);g.DrawLine(p,7,11,11,15);g.DrawLine(p,11,15,17,8);break;
    case "close":g.DrawLine(p,6,6,18,18);g.DrawLine(p,6,18,18,6);break;
    case "grip":for(int y=5;y<21;y+=7){g.DrawLine(p,8,y,9,y);g.DrawLine(p,15,y,16,y);}break;
   }
  }g.Restore(state);
 }
 TableLayoutPanel Strip(Control[] items,params int[] widths){
  var t=new TableLayoutPanel{Dock=DockStyle.Fill,Margin=Padding.Empty,ColumnCount=items.Length,RowCount=1};
  t.RowStyles.Add(new RowStyle(SizeType.Percent,100));
  for(int i=0;i<items.Length;i++){var w=widths[i];t.ColumnStyles.Add(new ColumnStyle(w>0?SizeType.Absolute:SizeType.Percent,w>0?Px(w):-w));items[i].Dock=DockStyle.Fill;t.Controls.Add(items[i],i,0);}
  return t;
 }
 Button primary,nativeMenu,instant,stageSurface;
 TableLayoutPanel actions;
 Button GuideButton(Action open,string title){
  var b=Btn("?",open);b.AccessibleName=title;b.Margin=new Padding(1);b.ForeColor=accent;
  b.Font=new Font(Font,FontStyle.Bold);tips.SetToolTip(b,title);return b;
 }
 Button TitleGuide(){return GuideButton(()=>HelpWindow.Open(this,"Razítko"),"Nápověda k razítku");}
 void UpdatePrimary(){
  if(primary==null)return;
  if(PlacementActive){primary.Text="Zrušit umístění  ·  Esc";primary.Enabled=true;return;}
  bool generate=pages.SelectedIndex==3;

  bool solo=generate&&!Direct(current);
  instant.Visible=solo;instant.Enabled=validRecipe;
  actions.ColumnStyles[1].Width=solo?Px(100):0;
  stageSurface.Visible=generate&&current!=null&&current.Name==NativeName;
  stageSurface.Enabled=validRecipe;
  primary.Text=generate?(Direct(current)?(current.Name==NativeName&&originalSurface!=null?"Aktualizovat drsnost na listu":UsesCursor()?"Umístit kurzorem":"Vložit nad razítko"):(modernTitle&&current!=null&&validRecipe&&CompactTolerance(Formatted())!=null?"Připravit v razítku":"Do výběru")):pages.SelectedIndex==1?"Zobrazit výběr":"Použít výběr a razítko na list";
  primary.Enabled=!generate||validRecipe;
  primary.BackColor=primary.Enabled?accent:Color.FromArgb(224,231,237);
 }
 void Shell(){
  Padding=Padding.Empty;BackColor=Color.White;
  var drawing=MainShell();
  drawing.AutoScroll=true;
  var root=Grid(drawing,30,21,31,-100,34,29);
  root.MinimumSize=new Size(Px(208),Px(320));
  var pdf=DrawingAction("PDF",5,ExportPdf);
  root.Controls.Add(Strip(new Control[]{DrawingAction("ČSN/ISO",3,ProfileDialog),DrawingAction("Kontrola",4,Audit),pdf,Command("reload","Načíst aktivní výkres",ManualReload)},-36,-36,-28,31));
  contextLabel=Caption("Bez aktivního výkresu",false);contextLabel.Dock=DockStyle.Fill;contextLabel.ForeColor=secondary;
  contextLabel.AutoEllipsis=true;
  contextLabel.TextChanged+=(s,e)=>tips.SetToolTip(contextLabel,contextLabel.Text);
  root.Controls.Add(contextLabel);
  string[] names={"Razítko","Oblíbené","Výběr","Generátor"};
  foreach(int i in new[]{3,1,2,0}){
   int id=i;var b=Btn(names[id],()=>pages.SelectedIndex=id);b.Tag=id;b.Margin=Padding.Empty;
   b.AccessibleName=names[id];tips.SetToolTip(b,names[id]);
   b.SizeChanged+=(sender,ev)=>{b.Text=b.Width<Px(new[]{56,60,48,68}[id])?new[]{"Údaje","Sady","Výběr","Tvorba"}[id]:names[id];};
   b.Font=new Font(Font.FontFamily,11.7f*dpi,FontStyle.Regular,GraphicsUnit.Pixel);
   b.Paint+=(o,e)=>{if(pages.SelectedIndex==id)using(var a=new SolidBrush(accent))e.Graphics.FillRectangle(a,0,b.Height-Px(3),b.Width,Px(3));};
   navigation.Add(b);
  }
  pages.Changed+=()=>{UpdatePrimary();
   if(pages.SelectedIndex==3)RefreshPreview();
   else Message(pages.SelectedIndex==1?"Načtení sady nahradí výběr. Změnu lze vrátit.":pages.SelectedIndex==2?"Na list se vloží zapnuté položky.":hasAvTitle?"Prázdné propojené pole přebírá hodnotu z modelu.":"Pro úpravy otevři výkres s razítkem AV.");
   foreach(var b in navigation){bool selected=pages.SelectedIndex==(int)b.Tag;b.BackColor=selected?Color.FromArgb(219,236,251):paper;b.ForeColor=selected?accent:ink;b.Invalidate();}
   if(pages.SelectedIndex==2)RenderQueue();
   if(pages.SelectedIndex==1)RefreshFavorites();
  };
  root.Controls.Add(Strip(navigation.Take(4).ToArray(),-29,-25,-22,-24));

  root.Controls.Add(pages);
  nativeMenu=NativeCommands();nativeMenu.Text="Ω ▾";nativeMenu.Margin=Padding.Empty;
  nativeMenu.AccessibleName="Další značky SOLIDWORKS";tips.SetToolTip(nativeMenu,nativeMenu.AccessibleName);
  stageSurface=Btn("Do výběru",StageRecipe);
  primary=Btn("",()=>{if(PlacementActive){CancelMarkPlacement();return;}if(pages.SelectedIndex==3){if(Direct(current))InsertDirect();else StageRecipe();}else if(pages.SelectedIndex==1)pages.SelectedIndex=2;else if(pages.SelectedIndex<4) Apply();},true);
  instant=Btn("Přidat ihned",InsertRecipeNow);
  tips.SetToolTip(instant,"Vložit na list samostatnou textovou poznámku bez změny výběru.");
  actions=Strip(new Control[]{primary,instant},-100,100);
  root.Controls.Add(actions);root.Controls.Add(status);
  status.TextChanged+=(o,e)=>tips.SetToolTip(status,status.Text);
  tips.SetToolTip(caps,"Platí pro textové poznámky a vybraná pole razítka. Před zápisem ověř značky a velikost písmen.");
  InitTitle(Page("Razítko"));InitFavorites(Page("Oblíbené"));InitQueue(Page("Výběr"));
  var gen=Page("Generátor");InitRecipes(gen);
  pages.SelectedTab=gen;SwitchDocumentMode();
 }
 void ManualReload(){
  if(Dirty()&&MessageBox.Show(this,"Zahodit změny ve výběru a razítku a načíst aktivní list?","AV Tools",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  Reload();
 }
 void Audit(){
  Guard();
  var report=AuditDocument(doc);
  using(var win=new Form{Text="AV Tools   /   Kontrola listu",StartPosition=FormStartPosition.CenterParent,Size=new Size(Px(530),Px(540)),Font=Font,ShowInTaskbar=false,BackColor=Color.White,Padding=new Padding(Px(10))}){
   var g=Grid(win,34,-100,37);
   g.Controls.Add(Section(contextLabel.Text));
   g.Controls.Add(new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,Text=canon(report).Replace("\n","\r\n"),BackColor=Color.White,BorderStyle=BorderStyle.None,ForeColor=ink});
   g.Controls.Add(Across(Btn("Kopírovat",()=>Clipboard.SetText(report)),Btn("Zavřít",win.Close,true)));win.ShowDialog(this);
  }
 }
 TableLayoutPanel titleForm;
 readonly Dictionary<string,int> titleRows=new Dictionary<string,int>();
 Control TitleInput(string k){
   Control f;
   if(k=="Druh"||k==ToleranceKey){
    var combo=new ComboBox{DropDownStyle=ComboBoxStyle.DropDown,DropDownWidth=Px(250)};
    combo.Items.AddRange(k=="Druh"?new[]{"Výrobní výkres","Výkres součásti","Výkres sestavy","Svařenec","Montážní výkres","Výkres polotovaru","Výkres odlitku","Schéma","Kusovník"}:
     new[]{"ISO 2768:2026 / f","ISO 2768:2026 / m","ISO 2768:2026 / c","ISO 2768:2026 / v","ISO 2768-1:1989 / f","ISO 2768-1:1989 / m","ISO 2768-1:1989 / c","ISO 2768-1:1989 / v"});
    f=combo;
   }
   else f=new TextBox();
   return f;
 }
 void InitTitle(Panel tab){
  titleForm=new TableLayoutPanel{AutoSize=true,Dock=DockStyle.Top,ColumnCount=1,RowCount=0};
  titleForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));tab.Controls.Add(titleForm);
  Action<string,Control,int> row=(k,c,n)=>{
   int idx=titleForm.RowCount++;
   titleForm.RowStyles.Add(new RowStyle(SizeType.Absolute,Px(n)));titleForm.Controls.Add(c,0,idx);
   if(k!=null)titleRows[k]=idx;
  };
  row(null,Strip(new Control[]{Section("Údaje z výkresu"),TitleGuide()},-100,31),32);row(null,autoLabel,54);autoLabel.AutoEllipsis=true;autoLabel.TextChanged+=(s,e)=>tips.SetToolTip(autoLabel,autoLabel.Text);
  var order=new[]{"@Identifikace","Název","Číslo","Revize","Druh","@Výroba a zakázka","Polotovar",ToleranceKey,"Projekt","Číslo sestavy","Ks na sestavu","Číslo kusovníku","Jazyk","Hrubá hmotnost","Technologie","Povrch","@Zpracování a schválení","Vyhotovil","Schválil","Datum schválení"};
  foreach(var k in order){
   if(k.StartsWith("@")){row(null,Section(k.Substring(1)),32);continue;}
   string label=k=="Číslo"?"Číslo výkresu":k=="Druh"?"Druh dokumentu":k=="Číslo sestavy"?"Nadřazená sestava":k=="Projekt"?"Projekt / zakázka":k;
   Control f=TitleInput(k);
   f.AccessibleName=label;f.Enabled=false;fields[k]=f;
   var caption=Caption(label,false);tips.SetToolTip(caption,FieldHelp.Summary(label));
   row(k,Strip(new Control[]{caption,f},-40,-60),34);
   UpdateTitleTooltip(k,f);
   if(k==ToleranceKey){
    var helper=Btn("Vybrat toleranci v generátoru",()=>{
     pages.SelectedIndex=3;topic.SelectedItem="Obecné";variant.SelectedItem="Rozměrové tolerance ISO 2768:2026";
    });
    row("@Tolerance",helper,34);
    var guide=Caption("Úplný rozsah patří do razítka. Výjimky zadej nad razítko.",false);
    guide.Dock=DockStyle.Fill;guide.ForeColor=secondary;guide.AutoEllipsis=false;
    row("@ToleranceHelp",guide,36);
   }
  }
  row(null,caps,30);
  UpdateTitleFields();
 }
 void UpdateTitleTooltip(string key,Control field){
  string help=key==ToleranceKey?"Zápis platný pro celý výkres, např. ISO 2768:2026 / m. Pro zvláštní rozsah použij předpis v generátoru.":key=="Ks na sestavu"?"Počet kusů této položky v jedné nadřazené sestavě. Není to počet kusů výrobní dávky.":key=="Číslo sestavy"?"Číslo nadřazené sestavy, ke které díl patří.":"";
  tips.SetToolTip(field,help);
 }
 void UpdateTitleFields(){
  if(titleForm==null)return;
  titleForm.SuspendLayout();
  foreach(var pair in titleRows){
   bool show=pair.Key.StartsWith("@Tolerance")?modernTitle:TitleKeys.Contains(pair.Key);
   var row=titleForm.GetControlFromPosition(0,pair.Value);
   row.Visible=show;
   int height=pair.Key=="@ToleranceHelp"?36:34;
   titleForm.RowStyles[pair.Value].Height=show?Px(height):0;
  }
  titleForm.ResumeLayout(true);
 }
 static readonly Dictionary<string,string> CatalogLinks=new Dictionary<string,string>{
  {"Geometrie",GtolName},{"Základny",DatumName},{"Neurčená hrana",EdgeName},{"Značky",WeldName},
  {"MAG",WeldName},{"TIG",WeldName},{"Ra 3,2",NativeName},{"Drsnost Ra",NativeName},{"Drsnost Rz",NativeName}
 };
 static readonly Dictionary<string,int> ToolLinks=new Dictionary<string,int>{
  {"Sražení",366},{"Závity",115},{"Slepé díry",121},{"Otvory",121},{"Směr stop",112}
 };
 Form Dialog(string text,int height){
  return new Form{Text="AV Tools   /   "+text,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(Px(410),Px(height)),Font=Font,ShowInTaskbar=false,BackColor=Color.White,Padding=new Padding(Px(12)),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
 }
}
