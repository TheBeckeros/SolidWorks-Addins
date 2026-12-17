using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;

public partial class AVPanel {
 static readonly Color paper=Color.FromArgb(244,244,244), lineColor=Color.FromArgb(196,205,214);
 readonly Recipe[] forms=Recipe.All();
 readonly Dictionary<Recipe,string[]> texts=new Dictionary<Recipe,string[]>();
 IEnumerable<Recipe> AllEntries { get{return forms.Concat(texts.Keys);} }
 void ShowGuide(){
  if(current!=null)HelpWindow.Open(this,current.Category);
 }
 readonly Dictionary<string,string[]> memory=new Dictionary<string,string[]>();
 readonly string savedFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AV Tools","generator-v1.txt");
 Recipe current;
 List<Control> inputs=new List<Control>();
 TableLayoutPanel body;
 ComboBox topic,variant;

 TextBox output;
 Button restoreDefault;
 Button copy,save;
 bool validRecipe;
 void StageRecipe(){
  Require(validRecipe&&current.Validate(Values())==null,"Zkontroluj hodnoty.");
  if(current.Name==NativeName){SetSurface(Values());AfterStage(2);return;}
  string prev=phrase.Text;
  try{phrase.Text=Formatted();AfterStage(Add()?0:2);}finally{phrase.Text=prev;}
 }
 void AfterStage(int target){
  if(AvPreferences.JumpToSelection)pages.SelectedIndex=target;
  else Message(target==0?"✓ Připraveno v razítku.":"✓ Přidáno do výběru.");
 }
 Sketch diagram;
 bool loading;
 int Px(int x){return (int)Math.Round(x*dpi);}
 Control Row(Control c,int height){
 int n=body.RowCount++;
 body.RowStyles.Add(new RowStyle(SizeType.Absolute,Px(height)));
 c.Dock=DockStyle.Fill;body.Controls.Add(c,0,n);return c;
 }
 Label Caption(string text,bool bold){
 var c=new Label{Text=text,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false,Margin=new Padding(4,0,3,0)};
 if(bold)c.Font=new Font(Font,FontStyle.Bold);
 return c;
 }
 TableLayoutPanel Across(params Control[] list){
 var t=new TableLayoutPanel{Dock=DockStyle.Fill,Margin=Padding.Empty,ColumnCount=list.Length,RowCount=1};
 t.RowStyles.Add(new RowStyle(SizeType.Percent,100));
 foreach(var c in list){t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/list.Length));c.Dock=DockStyle.Fill;t.Controls.Add(c);}
 return t;
 }
 readonly ToolTip tips=new ToolTip{AutoPopDelay=12000};
 readonly List<Button> tools=new List<Button>();
 Control ToolStripRow(){
 var buttons=new List<Control>();
 foreach(var r in AllEntries.GroupBy(x=>x.Category).Select(x=>x.First())){
 var b=Btn("",()=>topic.SelectedItem=r.Category);
 b.AccessibleName=r.Category;b.Margin=new Padding(1,2,1,2);
 tips.SetToolTip(b,r.Category);
 b.Paint+=(o,e)=>{
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 bool selected=topic.Text==r.Category;
 if(selected)g.Clear(Color.FromArgb(207,231,251));
 float z=Math.Min(b.Width/28f,b.Height/30f);
 g.TranslateTransform((b.Width-24*z)/2,(b.Height-24*z)/2);g.ScaleTransform(z,z);
 using(var pen=new Pen(ink,1.5f))using(var blue=new Pen(accent,2))using(var orange=new Pen(Color.Chocolate,1.8f)){
 if(r.Category=="Obecné"){
 g.DrawRectangle(pen,2,5,20,14);g.DrawLine(blue,8,5,8,19);g.DrawLine(pen,11,12,19,12);
 }else switch(r.Icon){
 case "heat":g.DrawRectangle(pen,3,15,18,5);for(int i=6;i<22;i+=6)g.DrawBezier(orange,i,12,i-5,8,i+4,7,i,2);break;
 case "weld":g.DrawLine(pen,2,19,22,19);g.DrawLine(pen,10,3,10,19);g.FillPolygon(Brushes.SteelBlue,new[]{new Point(11,7),new Point(21,18),new Point(11,18)});break;
 case "cut":g.DrawLines(pen,new[]{new Point(7,2),new Point(10,9),new Point(14,9),new Point(17,2)});g.DrawLine(orange,12,10,12,18);g.DrawLine(blue,2,17,9,17);g.DrawLine(blue,15,17,22,17);break;
 case "surface":case "edge":g.DrawLines(pen,new[]{new Point(2,20),new Point(2,12),new Point(22,12)});g.DrawLines(blue,new[]{new Point(5,6),new Point(9,12),new Point(15,2),new Point(22,2)});break;
 case "gps":g.DrawEllipse(blue,5,5,14,14);g.DrawLine(pen,1,12,23,12);g.DrawLine(pen,12,1,12,23);break;
 case "coat":g.DrawRectangle(pen,3,3,15,6);g.DrawLines(blue,new[]{new Point(18,6),new Point(21,6),new Point(21,12),new Point(11,12),new Point(11,22)});break;
 case "text":g.DrawRectangle(pen,4,2,16,20);for(int y=7;y<=17;y+=5)g.DrawLine(blue,8,y,16,y);break;
 case "thread":g.DrawRectangle(pen,4,3,16,5);g.DrawRectangle(blue,8,8,8,13);for(int j=10;j<22;j+=3)g.DrawLine(pen,6,j,18,j-2);break;
 default:g.DrawRectangle(pen,2,15,20,5);g.DrawLines(blue,new[]{new Point(6,15),new Point(8,5),new Point(16,5),new Point(18,15)});break;
 }
 if(selected)g.DrawLine(blue,2,24,22,24);
 }
 };
 buttons.Add(b);tools.Add(b);
 }
 return Across(buttons.ToArray());
 }
 // Native combo boxes skip their display text when printing an off-screen panel.
 sealed class PrintedCombo:ComboBox{
 protected override void WndProc(ref System.Windows.Forms.Message m){
 base.WndProc(ref m);
 if((m.Msg==0x317||m.Msg==0x318)&&m.WParam!=IntPtr.Zero&&SelectedIndex>=0){
 using(var g=Graphics.FromHdc(m.WParam)){
 var area=new Rectangle(3,2,Math.Max(1,Width-SystemInformation.VerticalScrollBarWidth-6),Height-4);
 g.FillRectangle(SystemBrushes.Window,area);
 TextRenderer.DrawText(g,Text,Font,area,ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
 }
 }
 }
 }
 ComboBox Drop(){
  return new PrintedCombo{DropDownStyle=ComboBoxStyle.DropDownList,IntegralHeight=false,DropDownHeight=Px(240),DropDownWidth=Px(370)};
 }
 const string NativeName="Drsnost na listu";
 protected override bool ProcessCmdKey(ref System.Windows.Forms.Message msg,Keys key){
  if(key==Keys.F1&&modes.SelectedIndex==1&&!PlacementActive&&(pages.SelectedIndex==3||pages.SelectedIndex==0)){
   if(pages.SelectedIndex==3)ShowGuide();else HelpWindow.Open(this,"Razítko");return true;
  }
  if(key==(Keys.Control|Keys.F)&&modes.SelectedIndex==1&&pages.SelectedIndex==3&&!PlacementActive){Safe(SearchGenerator);return true;}
  return base.ProcessCmdKey(ref msg,key);
 }
 void InitRecipes(Panel tab){
 tab.AutoScroll=false;
 var shell=Grid(tab,31,-100,31,61);
 var search=Command("search","Hledat v generátoru i katalogu (Ctrl+F)",SearchGenerator);
 var scroll=new Panel{AutoScroll=true,Dock=DockStyle.Fill,Margin=Padding.Empty};
 var title=Caption("Náhled",true);
 copy=Command("copy","Kopírovat text",()=>{Clipboard.SetText(output.Text);Message("Zkopírováno.");});
 save=Command("save","Nastavit jako výchozí",SaveRecipe);
 restoreDefault=Command("undo","Obnovit parametry tohoto předpisu",RestoreCurrentDefault);
 var guide=GuideButton(ShowGuide,"Nápověda ke kategorii (F1)");

 var captionSlot=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
 stageSurface.Dock=DockStyle.Fill;stageSurface.Margin=Padding.Empty;
 captionSlot.Controls.Add(stageSurface);captionSlot.Controls.Add(title);title.Dock=DockStyle.Fill;
 var footer=Strip(new Control[]{captionSlot,copy,save,restoreDefault,nativeMenu},-100,30,30,30,42);
 output=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.None,Dock=DockStyle.Fill,AccessibleName="Náhled poznámky",Margin=new Padding(4,2,2,1)};
 body=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=1,RowCount=0,Margin=Padding.Empty};
 body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));scroll.Controls.Add(body);
 topic=Drop();variant=Drop();
 foreach(var row in catalog){
  var template=new Recipe{Category=row[0],Name="Text · "+row[1],Hint=row[3],Icon="text",Pattern="{0}",Fields=new[]{"Text na výkres|text|"}};
  texts.Add(template,row);
 }
 topic.Items.AddRange(AllEntries.Select(r=>r.Category).Distinct().ToArray());
 shell.Controls.Add(Strip(new Control[]{ToolStripRow(),search},-100,33));
 shell.Controls.Add(scroll);shell.Controls.Add(footer);shell.Controls.Add(output);
 topic.AccessibleName="Kategorie";variant.AccessibleName="Předpis";
 Row(Strip(new Control[]{topic,guide},-100,31),31);Row(variant,30);
 topic.SelectedIndexChanged+=(o,e)=>{
 foreach(var tool in tools)tool.Invalidate();variant.Items.Clear();
 variant.Items.AddRange(AllEntries.Where(r=>r.Category==topic.Text).Select(r=>r.Name).ToArray());
 if(variant.Items.Count>0)variant.SelectedIndex=0;
 };
 variant.SelectedIndexChanged+=(o,e)=>{if(variant.SelectedIndex>=0)ShowRecipe(AllEntries.First(r=>r.Category==topic.Text&&r.Name==variant.Text));};
 caps.CheckedChanged+=(o,e)=>RefreshPreview();

 topic.SelectedItem="Hrany a drsnost";
 if(File.Exists(savedFile))Safe(RestoreRecipe);
 }
 Recipe startupDefault;
 string[] startupValues;
 void RestoreCurrentDefault(){
  var values=AvPreferences.RecipeDefaults(current)??(current==startupDefault?startupValues:null);
  Require(values!=null,"Tento předpis nemá uložené výchozí hodnoty.");
  ApplyValues(values);
 }
 void RestoreRecipe(){
 var a=File.ReadAllLines(savedFile);
 if(a.Length==6&&a[1]==NativeName){
  a[5]=a[5]=="Ano"?LegacyFinish:SingleFinish;
  a=a.Concat(new[]{""}).ToArray();
 }
 if(a.Length==7&&a[1]==NativeName)a=a.Concat(new[]{new string('0',1+ExceptionsFor(a.Skip(3).ToArray()).Length)}).ToArray();
 if(a.Length==5&&a[1]==LocalName)a=a.Concat(new[]{"0"}).ToArray();
 var r=AllEntries.FirstOrDefault(x=>a.Length==x.Fields.Length+3&&x.Category==a[0]&&x.Name==a[1]&&x.Pattern.Replace("\r","").Replace("\n"," ")==a[2]);
 Require(r!=null,"Změnil se formát uloženého předpisu.");
 startupDefault=r;startupValues=a.Skip(3).ToArray();
 topic.SelectedItem=r.Category;variant.SelectedItem=r.Name;
 restoreDefault.Enabled=true;ApplyValues(startupValues);
 }
 void ApplyValues(string[] values){
 for(int i=0;i<inputs.Count;i++){
  var box=inputs[i] as ComboBox;
  if(box!=null&&box.DropDownStyle==ComboBoxStyle.DropDownList)box.SelectedIndex=box.Items.IndexOf(values[i]);
  else inputs[i].Text=values[i];
 }
 RefreshPreview();
 }
 static string InputValue(Control c){
  var box=c as ComboBox;
  if(box!=null&&box.DropDownStyle==ComboBoxStyle.DropDownList&&box.SelectedIndex>=0)return box.SelectedItem.ToString();
  return c.Text.Trim();
 }
 string[] Values(){return inputs.Select(InputValue).ToArray();}
 void SaveRecipe(){
 Require(current.Validate(Values())==null,"Doplň všechny parametry.");
 Directory.CreateDirectory(Path.GetDirectoryName(savedFile));
 File.WriteAllLines(savedFile,new[]{current.Category,current.Name,current.Pattern.Replace("\r","").Replace("\n"," ")}.Concat(Values()));
 AvPreferences.SaveRecipeDefaults(current,Values());restoreDefault.Enabled=true;
 Message("Výchozí předpis uložen pro příští otevření panelu.");
 }
 void ShowRecipe(Recipe r){
 loading=true;body.SuspendLayout();
 if(current!=null)memory[current.Category+"|"+current.Name]=Values();
 current=r;
 while(body.Controls.Count>2)body.Controls[2].Dispose();
 while(body.RowStyles.Count>2)body.RowStyles.RemoveAt(2);
 body.RowCount=2;inputs.Clear();
 string[] old;memory.TryGetValue(r.Category+"|"+r.Name,out old);if(old==null)old=AvPreferences.RecipeDefaults(r);
 diagram=new Sketch{Kind=r.Icon,RecipeName=r.Name,BackColor=paper,AccessibleName=r.Name,Margin=new Padding(3,3,3,6)};
 if(r.Icon!="text")Row(diagram,70);
 else{
  diagram.Dispose();
  var row=texts[r];
  Row(Section(row[1]),29);
  var editor=new TextBox{Multiline=true,AcceptsReturn=false,ScrollBars=ScrollBars.Vertical,AccessibleName="Text na výkres",
    Text=old==null?row[2]:old[0]};
  editor.TextChanged+=(s,e)=>RefreshPreview();
  inputs.Add(editor);Row(editor,86);
  var fill=Btn("Doplnit údaje",()=>FillCatalogText(editor));
  fill.Enabled=editor.Text.Contains("[");editor.TextChanged+=(s,e)=>fill.Enabled=editor.Text.Contains("[");
  if(ToolLinks.ContainsKey(row[1])||CatalogLinks.ContainsKey(row[1]))
    Row(Across(fill,Btn("Nativní nástroj",()=>OpenCatalogNative(row[1]))),34);
  else if(row[2].Contains("["))Row(fill,34);
  var tip=Caption(row[3],false);tip.ForeColor=secondary;tip.TextAlign=ContentAlignment.TopLeft;tips.SetToolTip(tip,row[3]);Row(tip,80);
 }

 for(int i=0;r.Icon!="text"&&i<r.Fields.Length;i++){
 var a=(r.Fields[i]+"||").Split('|');
 Control field;
 if(a[0]=="Úběr")field=new TextBox();
 else if(a[2]!=""){var d=Drop();d.Items.AddRange(a[2].Split(';'));field=d;}
 else field=SuggestInput(a[0],a[1]);
 field.AccessibleName=a[0];field.Text=old!=null?old[i]:Seed(r,i);
 field.TextChanged+=(o,e)=>RefreshPreview();
 if(field is ComboBox){
  var cb=(ComboBox)field;cb.SelectedIndexChanged+=(o,e)=>RefreshPreview();
  cb.SelectionChangeCommitted+=(o,e)=>{if(IsHandleCreated)BeginInvoke(new Action(()=>{if(!IsDisposed&&current==r)RefreshPreview();}));};
 }
 inputs.Add(field);
 if(a[0]=="Úběr"){BuildProcessRows(field,old==null?"1":old[i]);continue;}
 if(r.Name==NativeName&&i==3){BuildFinishOptions(field);continue;}
 var label=Caption((r.Name==WeldName&&i==2?"Rozměr  ·  koutový a3 nebo z5":a[0])+(r.Name==WeldName&&i==2?"":a[1]=="volitelně"?"  ·  volitelné":a[1]==""||a[1]=="text"?"":"  ["+a[1]+"]"),false);
 var quickHelp=FieldHelp.Summary(a[0],r.Name);
 tips.SetToolTip(label,label.Text+"\n"+quickHelp);tips.SetToolTip(field,quickHelp);
 Row(label,22);Row(field,29);
 if(r.Icon=="surface"&&i==(Direct(r)?1:2)){
 var quick=new List<Control>();
 foreach(var value in new[]{"0,4","0,8","1,6","3,2","6,3","12,5"}){
 var item=Btn(value,()=>field.Text=value);item.Font=new Font(Font.FontFamily,11*dpi,FontStyle.Regular,GraphicsUnit.Pixel);tips.SetToolTip(item,value+" µm");item.Margin=new Padding(1,1,1,2);quick.Add(item);}
 Row(Across(quick.ToArray()),29);
 }
 }
 tips.SetToolTip(restoreDefault,"Obnovit uložené parametry tohoto předpisu");
 restoreDefault.Enabled=AvPreferences.RecipeDefaults(r)!=null||r==startupDefault;
 if(r.Name==WeldName){
   Action sizes=()=>{
    var combo=(ComboBox)inputs[2];var value=combo.Text;
    combo.Items.Clear();
    combo.Items.AddRange((inputs[0].Text=="Koutový"?"a2;a3;a4;a5;a6;z3;z4;z5;z6":"2;3;4;5;6;8;10;12;16;20").Split(';'));
    combo.Text=value;
   };
   inputs[0].TextChanged+=(o,e)=>sizes();sizes();
 }
 loading=false;body.ResumeLayout(true);RefreshPreview();
 if(body.Parent is ScrollableControl)((ScrollableControl)body.Parent).AutoScrollPosition=Point.Empty;
 if(IsHandleCreated)BeginInvoke(new Action(()=>{if(!IsDisposed&&body!=null&&!body.IsDisposed){body.PerformLayout();body.Invalidate(true);body.Update();}}));
 }
 string Formatted(){var args=Values();
 if(current.Name=="Metoda svařování")args[0]=args[0].Split(' ')[0];
 return string.Format(current.Pattern,args.Cast<object>().ToArray());}
 void RefreshPreview(){
 if(processSync||loading||current==null)return;
 if(current.Name==NativeName||current.Name==LocalName)SyncProcesses();
 var v=Values();string error=current.Validate(v);
 if(v.Any(x=>System.Text.RegularExpressions.Regex.IsMatch(x,@"[<>\[\]$]")))error=current.Icon=="text"&&v[0].Contains("[")?"Doplň údaje v hranatých závorkách.":"Pro poznámku použij prostý text bez řídicích značek.";
 bool ok=error==null;validRecipe=copy.Enabled=save.Enabled=ok;UpdatePrimary();
 output.ForeColor=ok?ink:Color.FromArgb(139,76,15);
 output.BackColor=ok?Color.FromArgb(231,242,253):Color.FromArgb(255,247,226);
 if(pages.SelectedIndex==3&&Direct(current)){
  string guide=current.Name==NativeName?"Souhrnná drsnost se zapíše bez změny razítka.":
      current.Name==LibraryName&&v[2]=="Volně na listu"?"Popis nebude propojený s kótou.":
      current.Name==EdgeName&&v[0]!="Vybraná hrana"?"Obecná značka platí pro neurčené hrany.":
      current.Name==GtolName&&v[7]=="Volný rámeček"?"Rámeček bude bez připojení k prvku.":"Před vložením vyber jeden prvek v pohledu.";
  Message(ok?guide:"Doplň údaje podle náhledu.");
 }else if(pages.SelectedIndex==3)Message(ok?(modernTitle&&CompactTolerance(Formatted())!=null?"Tento předpis vyplní pole všeobecných tolerancí v razítku.":"Předpis můžeš přidat do výběru."):"Doplň údaje podle náhledu.");
 string compact=ok&&modernTitle&&!Direct(current)?CompactTolerance(Formatted()):null;
 output.Text=compact??(ok?(Direct(current)?SymbolCaption(current,v):caps.Checked?Upper(Formatted()):Formatted()):error);
 diagram.Args=v;diagram.TypeIndex=Option(current,0,v[0]);
 diagram.Native=current.Name==NativeName||current.Name==LocalName;diagram.Mark=diagram.Native?v[0]+" "+v[1]:"";diagram.Paren=current.Name==NativeName&&v[2]==LegacyFinish;
 if(current.Name==NativeName)RefreshFinishOptions(v);

if(!diagram.IsDisposed)diagram.Invalidate();
 }
 sealed partial class Sketch:Control{
 public string Kind,Mark,RecipeName; public string[] Args;public int TypeIndex;public bool Native,Paren;
 public Sketch(){DoubleBuffered=true;}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 float s=Math.Min(Width/260f,Height/84f);
 g.TranslateTransform((Width-260*s)/2,(Height-84*s)/2);g.ScaleTransform(s,s);
 using(var p=new Pen(Color.FromArgb(61,79,98),1.6f))
 using(var b=new Pen(Color.FromArgb(0,110,189),2.2f))
 using(var hot=new Pen(Color.FromArgb(214,107,34),3))
 using(var fill=new SolidBrush(Color.FromArgb(211,224,235)))
 using(var hatch=new HatchBrush(HatchStyle.ForwardDiagonal,Color.FromArgb(141,167,190),Color.FromArgb(225,234,242))){
 if(Args!=null&&DrawMark(g,p,b))return;
 switch(Kind){
 case "heat":case "coat":
 g.FillRectangle(hatch,35,34,190,33);g.DrawRectangle(p,35,34,190,33);
 g.DrawLine(Kind=="heat"?hot:b,35,31,225,31);
 for(int x=65;x<221;x+=32){if(Kind=="heat")g.DrawBezier(hot,x,24,x-12,16,x+9,13,x,5);else g.DrawLine(b,x,23,x+7,9);}
 break;
 case "weld":
 g.FillRectangle(hatch,32,55,196,17);g.DrawRectangle(p,32,55,196,17);
 g.FillRectangle(hatch,121,10,18,45);g.DrawRectangle(p,121,10,18,45);
 foreach(int sign in new[]{-1,1}){int x=130+sign*9;var tri=new[]{new Point(x,55),new Point(x,32),new Point(x+sign*23,55)};g.FillPolygon(Brushes.SteelBlue,tri);g.DrawPolygon(b,tri);}
 break;
 case "surface":
 if(Native){
 using(var f=new Font("Arial",15,GraphicsUnit.Pixel))
 using(var par=new Font("Arial",44,GraphicsUnit.Pixel)){
 g.DrawLines(p,new[]{new Point(63,40),new Point(79,67),new Point(109,15),new Point(198,15)});
 g.DrawLine(p,59,34,72,34);
 g.DrawString(Mark,f,Brushes.Black,110,18);
 if(Paren){g.DrawString("(",par,Brushes.Black,34,12);g.DrawString(")",par,Brushes.Black,199,12);}
 }break;}

 var pts=Enumerable.Range(0,61).Select(i=>new PointF(10+4*i,(float)(55+Math.Sin(i*2.7)*6+Math.Sin(i*0.81)*4))).ToArray();
 g.DrawLines(b,pts);g.DrawLine(p,10,55,250,55);g.DrawLines(p,new[]{new Point(95,31),new Point(109,55),new Point(132,15),new Point(197,15)});break;
 case "cut":case "edge":
 var poly=new[]{new Point(50,65),new Point(50,17),new Point(Kind=="cut"?171:150,17),new Point(Kind=="cut"?183:180,Kind=="cut"?65:47),new Point(180,65)};
 g.FillPolygon(hatch,poly);g.DrawPolygon(p,poly);g.DrawLine(b,poly[2],poly[3]);p.DashStyle=DashStyle.Dash;g.DrawLine(p,150,17,180,17);g.DrawLine(p,180,17,180,65);break;
 case "thread":
 for(int k=0;k<2;k++){int x=40+110*k;g.FillRectangle(hatch,x,12,70,60);g.DrawRectangle(p,x,12,70,60);int z=k==0?110:150;g.DrawLine(b,z+(1-2*k)*5,12,z+(1-2*k)*5,72);}
 p.DashStyle=DashStyle.DashDot;g.DrawLine(p,130,4,130,80);break;
 case "cast":
 var shape=new[]{new Point(40,70),new Point(48,48),new Point(87,48),new Point(98,13),new Point(162,13),new Point(173,48),new Point(212,48),new Point(220,70)};
 g.FillPolygon(hatch,shape);g.DrawPolygon(p,shape);g.DrawLine(b,25,48,235,48);break;
 default:
 g.FillRectangle(fill,49,17,162,50);g.DrawRectangle(p,49,17,162,50);
 foreach(int x in new[]{83,177}){g.FillEllipse(Brushes.White,x-14,28,28,28);g.DrawEllipse(p,x-14,28,28,28);g.DrawLine(b,x,7,x,77);}
 g.DrawLine(b,28,42,232,42);break;
 }
 }
 }
 }
}
