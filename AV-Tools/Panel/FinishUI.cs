using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

public partial class AVPanel {
 static readonly string[] processHelp={
  "Libovolný způsob výroby. Dodrž požadovanou drsnost.",
  "Úběr je povinný. Povrch musí vzniknout odebráním materiálu.",
  "Úběr je zakázaný. Povrch ponech bez odebrání materiálu."};
 // ISO 21920-1, Fig. 4 and Annex A. Coordinates use an arbitrary display scale.
 // The height ratios follow H1/H2=14/30 and H3/H2=7/30; both legs
 // meet the surface at 60 degrees to the horizontal. The no-removal circle
 // is inscribed between the two legs and the short-leg level.
 internal const float ProcessMarkHeight=28f;
 internal const float ProcessMarkShortHeight=ProcessMarkHeight*14f/30f;
 internal const float ProcessMarkBarOffset=ProcessMarkHeight*7f/30f;
 internal const float ProcessMarkMinimumShelf=ProcessMarkHeight*12f/30f;
 const float InverseSqrt3=0.577350269f;
 internal const float ProcessMarkTipX=ProcessMarkShortHeight*InverseSqrt3;
 internal const float ProcessMarkArmX=ProcessMarkTipX+ProcessMarkHeight*InverseSqrt3;
 internal const float ProcessMarkWidth=ProcessMarkArmX+ProcessMarkMinimumShelf;
 internal static void DrawProcessMark(Graphics g,Pen pen,float x,float y,float scale,int kind,float shelf=ProcessMarkMinimumShelf){
  var state=g.Save();
  g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  float shortY=ProcessMarkHeight-ProcessMarkShortHeight;
  g.DrawLines(pen,new[]{new PointF(0,shortY),new PointF(ProcessMarkTipX,ProcessMarkHeight),
    new PointF(ProcessMarkArmX,0),new PointF(ProcessMarkArmX+Math.Max(ProcessMarkMinimumShelf,shelf),0)});
  float barY=shortY-ProcessMarkBarOffset;
  float barLength=ProcessMarkTipX*1.35f;
  g.DrawLine(pen,0,barY,barLength,barY);
  if(kind==1)g.DrawLine(pen,0,shortY,2*ProcessMarkTipX,shortY);
  if(kind==2){
   float radius=ProcessMarkShortHeight/3f;
   g.DrawEllipse(pen,ProcessMarkTipX-radius,ProcessMarkHeight-3*radius,2*radius,2*radius);
  }
  g.Restore(state);
 }
 TableLayoutPanel processRows;
 string[] processLabels;
 Label processInfo;
 Control processField;
 bool processSync;
 void BuildProcessRows(Control field,string initial){
  processLabels=null;processField=field;field.Text=initial;
  var headings=new[]{"Úběr","Volný","Povinný","Zákaz"}.Select((t,i)=>{
   var title=Caption(t,i==0);title.BackColor=Color.FromArgb(230,237,244);
   title.TextAlign=i==0?ContentAlignment.MiddleLeft:ContentAlignment.MiddleCenter;
   title.Margin=Padding.Empty;if(i>0)tips.SetToolTip(title,processHelp[i-1]);return title;
  }).ToArray();
  Row(Strip(headings,-30,-24,-24,-22),27);
  processRows=new TableLayoutPanel{Margin=Padding.Empty,ColumnCount=1,RowCount=0};
  processRows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  Row(processRows,36);
  processInfo=Caption("",false);processInfo.ForeColor=secondary;Row(processInfo,25);
  field.Visible=false;processInfo.Controls.Add(field);
 }
 void SyncProcesses(){
  if(processSync)return;
  processSync=true;
  try{
   var v=Values();
   var labels=new[]{v[0]+" "+v[1]}.Concat(current.Name==NativeName?ExceptionsFor(v).Take(5):Enumerable.Empty<string>()).ToArray();
   if(processLabels==null||!labels.SequenceEqual(processLabels)){
    var previous=processLabels;
    string old=processField.Text;
    string types="";
    for(int i=0;i<labels.Length;i++){
     int j=previous==null||i==0?i:Array.IndexOf(previous,labels[i],1);
     if(j<0&&labels.Length==previous.Length&&!labels.Contains(previous[i]))j=i;
     types+=j>=0&&j<old.Length&&"012".Contains(old[j])?old[j]:'1';
    }
    processLabels=labels;
    processField.Text=types;
    processRows.SuspendLayout();
    while(processRows.Controls.Count>0)processRows.Controls[0].Dispose();
    processRows.RowStyles.Clear();processRows.RowCount=labels.Length;
    for(int i=0;i<labels.Length;i++){
     int index=i;
     var caption=Caption(labels[i].Trim(),false);caption.Dock=DockStyle.Fill;
     tips.SetToolTip(caption,(i==0?"Hlavní drsnost":"Výjimka "+i)+"  ·  "+labels[i]);
     var cells=new List<Control>{caption};
     for(int k=0;k<3;k++){
      int kind=k;
      var b=Btn("",()=>{
       var codes=processField.Text.ToCharArray();codes[index]=(char)('0'+kind);processField.Text=new string(codes);
       processInfo.Text=processLabels[index]+"  ·  "+new[]{"libovolný postup","úběr povinný","úběr zakázaný"}[kind];
      });
      b.Tag=index*3+kind;b.Margin=new Padding(1,2,1,2);
      b.AccessibleName=labels[i]+" "+processHelp[k];tips.SetToolTip(b,processHelp[k]);
      b.Paint+=(sender,args)=>{
       bool active=b.BackColor==accent;
       float size=Math.Min(b.Height*.72f/ProcessMarkHeight,b.Width*.65f/ProcessMarkWidth);
       using(var pen=new Pen(active?Color.White:ink,2.1f))DrawProcessMark(args.Graphics,pen,(b.Width-size*ProcessMarkWidth)/2,(b.Height-size*ProcessMarkHeight)/2,size,kind);
      };
      cells.Add(b);
     }
     processRows.RowStyles.Add(new RowStyle(SizeType.Absolute,Px(36)));
     processRows.Controls.Add(Strip(cells.ToArray(),-34,-22,-22,-22),0,i);
    }
    body.RowStyles[body.GetRow(processRows)].Height=Px(36*labels.Length);
    processRows.ResumeLayout();
    processInfo.Text="Podrž kurzor na značce pro vysvětlení.";
   }
   foreach(Control strip in processRows.Controls)foreach(var b in strip.Controls.OfType<Button>()){
    int id=(int)b.Tag;
    b.BackColor=processField.Text.Length>id/3&&processField.Text[id/3]-'0'==id%3?accent:paper;
   }
  }finally{processSync=false;}
 }
 Control finishOptions;
 Button[] finishButtons;
 void BuildFinishOptions(Control field){
  var box=new TableLayoutPanel{ColumnCount=1,RowCount=3,Margin=Padding.Empty};
  box.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  foreach(int height in new[]{23,30,30})box.RowStyles.Add(new RowStyle(SizeType.Absolute,Px(height)));
  var label=Caption("Výjimky  ·  odděl středníkem",false);label.Dock=DockStyle.Fill;box.Controls.Add(label);
  field.Dock=DockStyle.Fill;box.Controls.Add(field);
  finishButtons=new[]{"0,4","0,8","1,6","3,2","6,3","12,5"}.Select(value=>{
   var button=Btn(value,()=>{
    var v=Values();
    var key=FinishId(v[0]+" "+value);
    var items=v[3].Split(';').Select(t=>t.Trim()).Where(t=>t!="").ToList();
    if(items.RemoveAll(t=>FinishId(t.StartsWith("R")?t:v[0]+" "+t)==key)==0)items.Add(value);
    field.Text=String.Join("; ",items);
   });
   button.Margin=new Padding(1);return button;
  }).ToArray();
  box.Controls.Add(Across(finishButtons));
  finishOptions=Row(box,84);
 }
 void RefreshFinishOptions(string[] v){
  bool show=v[2]==ListFinish;
  body.RowStyles[body.GetRow(finishOptions)].Height=show?Px(84):0;
  finishOptions.Visible=show;
  if(!show)return;
  var ids=ExceptionsFor(v).Select(FinishId).ToArray();
  foreach(var button in finishButtons){
   string id=FinishId(v[0]+" "+button.Text);
   bool selected=ids.Contains(id);
   button.Enabled=selected||id!=FinishId(v[0]+" "+v[1]);
   button.BackColor=selected?accent:paper;button.ForeColor=selected?Color.White:ink;
  }
 }
 sealed partial class Sketch {
  static void DrawFinishRow(Graphics g,string[] v){
   var items=new[]{v[0]+" "+v[1]}.Concat(v[2]==EmptyFinish?new[]{""}:ExceptionsFor(v).Take(5)).ToArray();
   int bracket=v[2]==LegacyFinish?0:items.Length>1?1:-1;
   using(var font=new Font("Segoe UI",12,GraphicsUnit.Pixel))
   using(var pen=new Pen(Color.FromArgb(34,58,80),1.5f)){
    var widths=items.Select(s=>s==""?ProcessMarkWidth+4f:Math.Max(ProcessMarkWidth+4f,g.MeasureString(s,font).Width+ProcessMarkArmX+6f)).ToArray();
    float width=widths.Sum()+(bracket>=0?22:0);
    float scale=Math.Min(1.35f,248/width);
    g.TranslateTransform(130,42);g.ScaleTransform(scale,scale);g.TranslateTransform(-width/2,-42);
    float x=0;
    for(int i=0;i<items.Length;i++){
     if(i==bracket){g.DrawBezier(pen,x+5,23,x-2,33,x-2,51,x+5,61);x+=11;}
     string codes=v[v.Length-1];
     DrawProcessMark(g,pen,x,28,1,i<codes.Length?codes[i]-'0':0,widths[i]-ProcessMarkArmX-4);
     if(items[i]!=""){
      g.DrawString(items[i],font,Brushes.MidnightBlue,x+ProcessMarkArmX+2,31);
     }
     x+=widths[i];
    }
    if(bracket>=0)g.DrawBezier(pen,x,23,x+7,33,x+7,51,x,61);
   }
  }
  static void DrawProcess(Graphics g,string value){
   string code=value.Split(' ')[0];
   var titles=new[]{"111","121","131","135","136","138","141","21","311"};
   int k=Array.IndexOf(titles,code);if(k<0)return;
   string title=new[]{"MMA","Pod tavidlem","MIG","MAG","MAG","MAG","TIG","Bodový svar","Plamen"}[k];
   string detail=new[]{"Obalená elektroda","Drát pod vrstvou tavidla","Plný drát · inertní plyn","Plný drát · aktivní plyn","Tavidlová náplň","Kovová náplň","Wolfram a přídavný drát","Odporové svařování","Kyslík a acetylen"}[k];
   using(var bold=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var normal=new Font("Segoe UI",11,GraphicsUnit.Pixel))
   using(var line=new Pen(Color.FromArgb(48,72,93),1.3f))
   using(var wire=new Pen(Color.Chocolate,3)){
    g.DrawString(code+"   "+title,bold,Brushes.MidnightBlue,107,21);
    g.DrawString(detail,normal,Brushes.DarkSlateGray,107,44);
    if(k==7){
     g.FillRectangle(Brushes.Peru,39,9,16,24);g.FillRectangle(Brushes.Peru,39,49,16,24);
     g.FillRectangle(Brushes.LightSteelBlue,6,33,60,8);g.FillRectangle(Brushes.LightSteelBlue,28,41,60,8);
     g.DrawRectangle(line,6,33,60,8);g.DrawRectangle(line,28,41,60,8);g.FillEllipse(Brushes.Chocolate,38,37,18,8);return;
    }
    g.FillRectangle(Brushes.LightSteelBlue,5,60,84,11);g.DrawRectangle(line,5,60,84,11);
    g.FillEllipse(Brushes.SteelBlue,30,55,33,9);g.FillEllipse(Brushes.Orange,37,56,19,6);
    if(k==8){
     g.FillPolygon(Brushes.DeepSkyBlue,new[]{new Point(39,30),new Point(54,30),new Point(46,57)});
     g.FillRectangle(Brushes.SlateGray,39,10,15,20);g.DrawLine(wire,81,39,51,57);return;
    }
    if(k>=2){
     g.FillPolygon(Brushes.LightBlue,new[]{new Point(32,34),new Point(60,34),new Point(72,56),new Point(20,56)});
     foreach(int x in new[]{28,56}){g.FillRectangle(Brushes.LightSlateGray,x,9,8,28);g.DrawRectangle(line,x,9,8,28);}
     g.FillRectangle(Brushes.Peru,39,9,14,20);
    }else if(k==0)g.FillRectangle(Brushes.SlateGray,39,9,14,32);
    else for(int i=0;i<8;i++)g.FillEllipse(Brushes.Tan,13+i*8,49,11,10);
    g.DrawLine(k==6?line:wire,46,9,46,47);
    if(k==6)g.DrawLine(wire,81,39,51,57);
    if(k==4||k==5)g.DrawLine(Pens.White,46,9,46,45);
    g.FillEllipse(Brushes.DeepSkyBlue,41,46,10,11);g.FillEllipse(Brushes.White,43,48,6,9);
   }
  }
 }
}
