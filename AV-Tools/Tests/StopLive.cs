using System;
using System.Linq;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using S4Ai;
using System.Windows.Forms;
class StopLive {
 [STAThread] public static int Main(){
  var sw=(SldWorks)Marshal.GetActiveObject("SldWorks.Application");
  string template=sw.GetUserPreferenceStringValue(8);
  try{
   using(var host=new AvTools.ModelingHost(sw)){
    var pane=host.Controls.OfType<Pane>().Single();
    foreach(bool sketch in new[]{false,true}){
     var d=(ModelDoc2)sw.NewDocument(template,0,0,0);
     string title=d.GetTitle();
     try{
      if(SwUtil.ActiveDoc(sw).GetTitle()!=title)return 2;
      if(sketch){
       var plane=(Feature)Visibility.Read(d).First(i=>i.Group=="planes").Obj;
       if(!plane.Select2(false,0))return 3;
       d.SketchManager.InsertSketch(true);
      }
      Job job=sketch?(Job)pane.Relations:pane.Brush;
      JobHost.Start(job,sw);
      Console.WriteLine(job.Title+" running="+job.Running+" "+job.Message);
      if(!job.Running)return 4;
      var d2=(ModelDoc2)sw.NewDocument(template,0,0,0);
      var other=d2.GetTitle();
      try{
       Console.WriteLine("after doc change running="+job.Running);
       if(job.Running)return 5;
      }finally{sw.CloseDoc(other);}
     }finally{JobHost.StopAll();sw.CloseDoc(title);}
    }
   }
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
