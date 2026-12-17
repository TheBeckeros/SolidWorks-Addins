using System;
using System.Linq;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using S4Ai;
class ModelingLive {
 [STAThread] public static int Main(){
  var sw=(SldWorks)Marshal.GetActiveObject("SldWorks.Application");
  var d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);
  string title=d.GetTitle();
  try{
   var modeler=(Modeler)sw.GetModeler();
   var box=modeler.CreateBodyFromBox3(new double[]{0,0,0,0,0,1,.1,.05,.02});
   var f=((PartDoc)d).ICreateFeatureFromBody4(box,false,0);
   if(f==null||SwUtil.ActiveDoc(sw).GetTitle()!=title)return 2;
   d.ClearSelection2(true);
   var items=Visibility.Read(d);
   Console.WriteLine("Planes "+items.Count(x=>x.Group=="planes"));
   var area=ToolFeatures.PaintArea(sw,new PaintOpts{Empty="whole",SaveProp=false});
   Console.WriteLine(area);
   if(SwUtil.ActiveDoc(sw).GetTitle()!=title)return 3;
   var msg=ColorFeatures.ColorBodies(sw,PaletteOpts.Load(),new BodyOpts());
   Console.WriteLine(msg);
   if(!msg.Contains("obarveno 1")||!area.Replace(" ","").Contains("16000")||items.Count(x=>x.Group=="planes")<3)return 4;
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
  finally{sw.CloseDoc(title);}
 }
}
