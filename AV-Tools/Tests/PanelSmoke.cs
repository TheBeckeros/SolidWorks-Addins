using System;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
public partial class AVPanel {
 static IEnumerable<Control> Walk(Control parent){foreach(Control c in parent.Controls){yield return c; foreach(var child in Walk(c)) yield return child;}}
 [STAThread] public static int Main(){
 try{
 Application.EnableVisualStyles();
 using(var p=new AVPanel(null,".")){
 p.CreateControl();p.SelectMode(1);
 foreach(Panel page in p.pages.TabPages){
 p.pages.SelectedTab=page; p.PerformLayout();Application.DoEvents();
 Console.WriteLine(page.Text+" "+page.Controls.Count);
 }
 p.SelectMode(0);var pane=Walk(p).OfType<S4Ai.Pane>().Single();
 var tabs=Walk(pane).OfType<TabControl>().First();
 foreach(TabPage t in tabs.TabPages){Console.WriteLine(t.Text);tabs.SelectedTab=t;Application.DoEvents();}
 return tabs.TabCount==5&&p.pages.TabPages.Count==4&&p.modes.TabPages.Count==3?0:1;
 }}catch(Exception ex){Console.WriteLine(ex);return 2;}
 }
}



