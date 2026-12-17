using System;
using System.IO;
using System.Threading;
using System.Runtime.InteropServices;
using SolidWorks.Interop.sldworks;
using System.Reflection;
public class NativeSmoke {
 static object plugin;
 static object Call(string name){return plugin.GetType().InvokeMember(name,BindingFlags.InvokeMethod,null,plugin,null);}
 [STAThread] public static int Main(){
  var sw=(SldWorks)Marshal.GetActiveObject("SldWorks.Application");
  plugin=sw.GetAddInObject("AvTools.SolidWorksAddin");
  if(plugin==null)return 1;
  var d=(ModelDoc2)sw.NewDocument(sw.GetUserPreferenceStringValue(8),0,0,0);
  string title=d.GetTitle();
  bool held=false;
  try {
   Thread.Sleep(1000);
   Console.WriteLine(title+" "+Call("ActivePanelMode")+" "+Call("RelationTabCount"));
   if(sw.IActiveDoc2.GetTitle()!=title)return 2;
   var f=d.IFirstFeature();
   while(f!=null&&f.GetTypeName2()!="RefPlane")f=f.IGetNextFeature();
   if(f==null||!f.Select2(false,0))return 3;
   d.SketchManager.InsertSketch(true);
   var line=d.SketchManager.CreateLine(.01,.02,0,.08,.04,0);
   d.ClearSelection2(true);
   Thread.Sleep(850);
   Console.WriteLine("Enabled "+Call("EnableRelHorizontal"));
   Call("RelHorizontal");Call("RelSingle");
   Thread.Sleep(550);
   Console.WriteLine(Call("NativeRelationStatus")+" "+Call("SketchDiagnostics"));
   if(!line.Select4(false,null))return 4;
   for(int i=0;i<8;i++){ Thread.Sleep(500);var mgr=d.ISelectionManager; Console.WriteLine(mgr.GetSelectedObjectCount2(-1)+" type="+mgr.GetSelectedObjectType3(1,-1)+" "+Call("NativeRelationStatus")); if(mgr.GetSelectedObjectCount2(-1)==0)break;}
   var l=(SketchLine)line;
   double dy=((SketchPoint)l.GetEndPoint2()).Y-((SketchPoint)l.GetStartPoint2()).Y;
   Console.WriteLine(Call("NativeRelationStatus")+" dy="+dy+" "+Call("SketchDiagnostics"));
   Call("RelStop");Call("RelCoincident");Call("RelPairs");Call("RelStop");
   Call("ShowModeling");
   if(Math.Abs(dy)>1e-8)return 5;
   File.WriteAllText("TemporaryPart.txt",title);
   held=true;return 0;
  }catch(Exception e){Console.WriteLine(e);return 6;}
  finally{if(!held){Call("RelStop");sw.CloseDoc(title);}}
 }
}


