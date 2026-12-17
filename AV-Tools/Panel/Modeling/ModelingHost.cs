using System;
using System.Windows.Forms;
using SolidWorks.Interop.sldworks;
namespace AvTools {
 internal sealed class ModelingHost : UserControl {
  SldWorks app;
  S4Ai.Pane pane;
  public ModelingHost(SldWorks sw) {
   Dock=DockStyle.Fill;
   app=sw;
   try {
    pane=new S4Ai.Pane(sw);
    Controls.Add(pane);
    if(app!=null) app.ActiveModelDocChangeNotify+=DocumentChanged;
   } catch(Exception ex) {
    Controls.Add(new Label{Dock=DockStyle.Fill,Text="Modelování se nepodařilo načíst. "+ex.Message});
   }
  }
  int DocumentChanged(){
   try {
    S4Ai.JobHost.StopAll();
    if(pane!=null&&!pane.IsDisposed)pane.OnActiveDocChanged();
   }catch(Exception e){System.Diagnostics.Trace.WriteLine(e);}
   return 0;
  }
  protected override void Dispose(bool disposing){
   if(disposing){
    try{if(app!=null)app.ActiveModelDocChangeNotify-=DocumentChanged;}catch{}
    app=null;
    try{if(pane!=null)pane.Shutdown();}catch{}
    pane=null;
   }
   base.Dispose(disposing);
  }
 }
}
