using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

public partial class AVPanel {
 readonly Deck modes=new Deck {Dock=DockStyle.Fill, Margin=Padding.Empty};
 readonly Button[] modeButtons=new Button[3];
 int lastMode;
 internal string CurrentMode { get {return modes.SelectedTab==null?"":modes.SelectedTab.AccessibleName;} }
 internal void ShowMode(bool drawing){SelectMode(drawing?1:0);}
 internal S4Ai.Pane ModelPane {get;private set;}
 internal void SwitchDocumentMode(){
  if(sw==null)return;
  var active=sw.IActiveDoc2;
  if(active!=null)SelectMode(((SolidWorks.Interop.sldworks.IModelDoc2)active).GetType()==3?1:0);
 }
 void SelectMode(int index){
  if(index!=1 && PlacementActive)CancelMarkPlacement();
  if(index!=2)lastMode=index;
  modes.SelectedIndex=index;
  for(int n=0;n<3;n++){
   Button b=modeButtons[n];
   b.BackColor=n==index?Color.White:Color.FromArgb(230,230,230);
   b.ForeColor=n==index?Color.Black:Color.FromArgb(56,56,56);
   b.Invalidate();
  }
  if(index==2)SyncNavigation();
 }
 Panel Mode(string name){
  var host=new Panel{AccessibleName=name,BackColor=Color.White,Dock=DockStyle.Fill,Visible=false,Margin=Padding.Empty};
  modes.TabPages.Add(host);modes.Controls.Add(host);return host;
 }
 Bitmap ModeIcon(int id,int pixels){
  var image=new Bitmap(pixels,pixels);
  using(var g=Graphics.FromImage(image))
  using(var edge=new Pen(Color.FromArgb(54,63,69),1.25f))
  using(var blue=new Pen(Color.FromArgb(0,116,181),1.6f)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(pixels/24f,pixels/24f);
   if(id==0){
    Point[] a={new Point(2,7),new Point(12,2),new Point(22,7),new Point(12,12)};
    Point[] b={a[0],a[3],new Point(12,22),new Point(2,17)};
    Point[] c={a[3],a[2],new Point(22,17),b[2]};
    g.FillPolygon(Brushes.Khaki,a);g.FillPolygon(Brushes.Gold,b);g.FillPolygon(Brushes.Goldenrod,c);
    foreach(var f in new[]{a,b,c})g.DrawPolygon(edge,f);
   }else if(id==1){
    g.FillRectangle(Brushes.White,1,4,22,16);g.DrawRectangle(edge,1,4,22,16);
    g.DrawRectangle(blue,4,7,8,7);g.DrawEllipse(edge,6,9,4,3);
    g.FillRectangle(Brushes.Gold,13,16,9,3);g.DrawRectangle(edge,13,15,10,5);g.DrawLine(edge,17,15,17,20);
   }else if(id==2){
    g.TranslateTransform(12,12);
    using(var tooth=new Pen(Color.DimGray,3.8f)){
     for(int j=0;j<8;j++){g.DrawLine(tooth,0,-7,0,-11);g.RotateTransform(45);}
    }
    g.FillEllipse(Brushes.LightGray,-8,-8,16,16);g.DrawEllipse(edge,-8,-8,16,16);g.DrawEllipse(blue,-4,-4,8,8);
   }else if(id==3){
    g.FillRectangle(Brushes.White,4,2,16,20);g.DrawRectangle(edge,4,2,16,20);
    for(int y=6;y<19;y+=4)g.DrawLine(blue,7,y,16,y);
    g.FillRectangle(Brushes.Gold,14,2,4,9);
   }else if(id==4){
    g.FillEllipse(Brushes.White,2,2,15,15);g.DrawEllipse(edge,2,2,15,15);
    g.DrawLines(Pens.Green,new[]{new Point(5,9),new Point(9,13),new Point(14,6)});
    using(var handle=new Pen(Color.SteelBlue,4))g.DrawLine(handle,15,15,22,22);
   }else{
    g.FillRectangle(Brushes.White,4,2,16,20);g.DrawRectangle(edge,4,2,16,20);
    g.FillRectangle(Brushes.Firebrick,1,10,22,10);
    using(var f=new Font("Arial",9f,FontStyle.Bold,GraphicsUnit.Pixel))g.DrawString("PDF",f,Brushes.White,1,10);
   }
  }
  return image;
 }
 void PutIcon(Button b,int id,int size){
  var pic=ModeIcon(id,Px(size));b.Image=pic;b.TextImageRelation=TextImageRelation.ImageBeforeText;
  b.Disposed+=(s,e)=>pic.Dispose();
 }
 Panel MainShell(){
  var layout=Grid(this,36,-100);
  var titles=new[]{"Modelování","Výkres","Nastavení"};
  for(int n=0;n<3;n++){
   int i=n;var b=Btn(n==2?"":titles[n],()=>SelectMode(i==2&&modes.SelectedIndex==2?lastMode:i));
   b.AccessibleName=titles[n];tips.SetToolTip(b,titles[n]);b.Margin=new Padding(0,0,1,0);
   b.Font=new Font(Font,FontStyle.Bold);b.FlatAppearance.BorderSize=0;
   PutIcon(b,n,19);modeButtons[n]=b;
   b.Paint+=(s,e)=>{if(modes.SelectedIndex==i)using(var a=new SolidBrush(accent))e.Graphics.FillRectangle(a,0,b.Height-Px(2),b.Width,Px(2));};
  }
  var stop=Btn("STOP",()=>{
   try{S4Ai.JobHost.StopAll();}
   finally{CancelMarkPlacement();}
  });
  stop.Name="StopAll";stop.AccessibleName="Zastavit všechny aktivní nástroje AV Tools";
  tips.SetToolTip(stop,"Zastavit všechny aktivní nástroje AV Tools (štětec, vazby, umisťování značek…)"); 
  stop.Margin=Padding.Empty;stop.Font=new Font(Font,FontStyle.Bold);
  stop.ForeColor=Color.White;stop.BackColor=Color.Firebrick;
  stop.FlatAppearance.BorderSize=0;stop.FlatAppearance.MouseOverBackColor=Color.DarkRed;
  stop.FlatAppearance.MouseDownBackColor=Color.Maroon;
  var head=Strip(new Control[]{modeButtons[0],modeButtons[1],modeButtons[2],stop},-55,-45,36,55);head.BackColor=Color.Silver;
  head.SizeChanged+=(s,e)=>{for(int j=0;j<2;j++)modeButtons[j].Text=head.Width<Px(298)?"":titles[j];};
  layout.Controls.Add(head);
  layout.Controls.Add(modes);
  var model=Mode(titles[0]);var drawing=Mode(titles[1]);var settings=Mode(titles[2]);
  try{
   var host=new AvTools.ModelingHost(sw){Dock=DockStyle.Fill};
   model.Controls.Add(host);ModelPane=host.Controls.OfType<S4Ai.Pane>().FirstOrDefault();
  }catch(Exception e){model.Controls.Add(new Label{Text="Modelování není dostupné. "+e.Message,Dock=DockStyle.Fill});}
  settings.AutoScroll=true;settings.Padding=new Padding(Px(5));
  InitNavigation(settings);
  drawing.Padding=new Padding(Px(4),0,Px(4),0);
  SelectMode(0);
  return drawing;
 }
 Button DrawingAction(string title,int id,Action callback){
  var button=Btn(title,callback);button.AccessibleName=title;tips.SetToolTip(button,title);
  button.Margin=new Padding(1,2,1,2);PutIcon(button,id,17);
  button.SizeChanged+=(s,e)=>button.Text=button.Width<Px(id==4?79:76)?"":title;
  return button;
 }
}
