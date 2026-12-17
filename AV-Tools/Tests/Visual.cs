using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
public partial class AVPanel {
 static IEnumerable<Control> Walk(Control parent){foreach(Control c in parent.Controls){yield return c; foreach(var child in Walk(c)) yield return child;}}
 [STAThread] public static int Main(string[] args){
 Application.EnableVisualStyles();
 int w=int.Parse(args[0]),h=int.Parse(args[1]);
 using(var p=new AVPanel(null,".",args.Length>3?float.Parse(args[3],System.Globalization.CultureInfo.InvariantCulture):1f)){
 p.Size=new Size(w,h);p.CreateControl();
 p.SelectMode(1);int n=0;
 using(var b=new Bitmap(w*4,h))
 using(var g=Graphics.FromImage(b)){
 foreach(var page in p.pages.TabPages.Take(4)){
 p.pages.SelectedTab=page;p.PerformLayout();Application.DoEvents();
 using(var v=new Bitmap(w,h)){p.DrawToBitmap(v,p.ClientRectangle);g.DrawImageUnscaled(v,w*n++,0);}
 }
 b.Save("../Tests/"+args[2]+".png");}
 p.SelectMode(0);
 var tabs=Walk(p.ModelPane).OfType<TabControl>().First();
 using(var b=new Bitmap(w*3,h*2))
 using(var g=Graphics.FromImage(b)){
 for(int i=0;i<6;i++){
 if(i==5)p.ShowNavigation();else tabs.SelectedIndex=i;
 p.PerformLayout();Application.DoEvents();
 using(var v=new Bitmap(w,h)){p.DrawToBitmap(v,p.ClientRectangle);g.DrawImageUnscaled(v,w*(i%3),h*(i/3));}
 }
 b.Save("../Tests/"+args[2]+"-m.png");}
 return 0;}
 }
}

