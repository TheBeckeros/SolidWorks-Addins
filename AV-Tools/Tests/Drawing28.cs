using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SolidWorks.Interop.sldworks;
public partial class AVPanel {
 [STAThread] public static int Main(){
 Application.EnableVisualStyles();
 var app=(SldWorks)Marshal.GetActiveObject("SldWorks.Application");
 var d=app.NewDocument(Path.GetFullPath(@"../AV Konstrukce/AV A3 Standard.DRWDOT"),0,0,0) as ModelDoc2;
 Require(d!=null,"Založení vzorku");
 try{using(var p=new AVPanel(app,".")){
 p.CreateControl();p.Reload();Require(p.doc==d,p.status.Text);
 p.AddText("AV TEST 28",0);
 p.ShowNavigation();p.SelectMode(0);p.SelectMode(1);p.pages.SelectedIndex=2;Application.DoEvents();
 Require(p.queue.Count==1,"Zachování výběru");
 p.Apply();p.Apply();
 Require(Find(d).GetText().Trim()=="AV TEST 28","Blok");
 Console.WriteLine("OK "+d.GetTitle()+" "+p.status.Text);
 return 0;}}
 catch(Exception ex){Console.WriteLine(ex);return 1;}
 finally{app.CloseDoc(d.GetTitle());}
 }
}

