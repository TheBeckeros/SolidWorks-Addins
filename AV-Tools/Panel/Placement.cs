using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SolidWorks.Interop.sldworks;
using PlacementView = SolidWorks.Interop.sldworks.View;
using Timer = System.Windows.Forms.Timer;

public partial class AVPanel
{
    private PlacementSession placementSession;
    public bool PlacementActive { get { return placementSession != null; } }

    public void BeginMarkPlacement(ModelDoc2 d, Sheet h, Func<double,double,Annotation> create,
                                   Action<bool,string> completed)
    {
        if (PlacementActive) throw new InvalidOperationException("Nejdřív umístěte rozpracovanou značku nebo stiskněte Esc.");
        PlacementSession session = new PlacementSession(sw, d, h);
        placementSession = session;
        EventHandler disposed = null;
        disposed = (sender,args) => { if (placementSession == session) session.Cancel(); };
        Disposed += disposed;
        try
        {
            session.Start(create, (ok,error) => {
                if (placementSession == session) placementSession = null;
                Disposed -= disposed;
                if (!IsDisposed && completed != null) completed(ok,error);
            });
        }
        catch
        {
            placementSession = null;
            Disposed -= disposed;
            throw;
        }
    }

    public void CancelMarkPlacement()
    {
        if (placementSession != null) placementSession.Cancel();
    }

    // The model-view Transform maps a sheet point in metres to client pixels (Y down).
    // Recompute the inverse for every mouse movement, including after zoom/pan.
    // https://help.solidworks.com/2023/english/api/sldworksapi/SOLIDWORKS.Interop.sldworks~SOLIDWORKS.Interop.sldworks.IModelView~Transform.html
    // https://help.solidworks.com/2026/english/api/sldworksapi/SolidWorks.Interop.sldworks~SolidWorks.Interop.sldworks.IModelView~GetMouse.html
    internal static double[] PlacementSheetPoint(MathUtility math, ModelView view, double x, double y)
    {
        if (math == null || view == null) throw new InvalidOperationException("Chybí transformace výkresového pohledu.");
        MathTransform transform = view.Transform;
        if (transform == null) throw new InvalidOperationException("Nelze načíst transformaci výkresového pohledu.");
        MathPoint pixel = math.CreatePoint(new[] {x,y,0.0}) as MathPoint;
        if (pixel == null) throw new InvalidOperationException("Nelze převést polohu kurzoru na list.");
        var point = pixel.IMultiplyTransform(transform.IInverse());
        var result = point == null ? null : point.ArrayData as double[];
        if (result == null || result.Length < 2 || double.IsNaN(result[0]) || double.IsNaN(result[1]) ||
            double.IsInfinity(result[0]) || double.IsInfinity(result[1]))
            throw new InvalidOperationException("Transformace kurzoru vrátila neplatnou polohu.");
        return new[] {result[0],result[1]};
    }

    // A real native annotation acts as the live preview. Its attached entities are
    // created before pointer tracking so clicking the endpoint cannot change its leader.
    internal sealed class PlacementSession : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)] private struct CursorPoint { public int X,Y; }
        [StructLayout(LayoutKind.Sequential)] private struct ClientRect { public int Left,Top,Right,Bottom; }
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out CursorPoint point);
        [DllImport("user32.dll")] private static extern bool ScreenToClient(IntPtr window,ref CursorPoint point);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window,out ClientRect rect);
        [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(CursorPoint point);
        [DllImport("user32.dll")] private static extern bool IsChild(IntPtr parent,IntPtr child);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr window);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int virtualKey);
        [DllImport("user32.dll")] private static extern IntPtr GetWindowDpiAwarenessContext(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);

        private readonly ISldWorks app;
        private readonly ModelDoc2 document;
        private readonly Sheet sheet;
        private readonly string documentTitle, sheetName;
        private readonly ModelView view;
        private readonly MathUtility math;
        private readonly IntPtr viewport;
        private readonly uint swProcess;
        private readonly double width,height;
        private readonly object originalSelection;
        private readonly PlacementView originalSelectionView;
        private readonly int originalSelectionMark;
        private readonly double[] originalSelectionPoint;

        private Timer timer;
        private Annotation preview;
        private Mouse mouse;
        private DMouseEvents_Event mouseEvents;
        private Action<bool,string> completion;
        private bool disposed, leftDown, rightDown, escapeDown;
        private bool hasClick, hasCancel;
        private int clickX,clickY;
        private double lastX,lastY;
        private bool hasPreviewPosition;

        internal bool Active { get { return !disposed && preview != null; } }

        internal PlacementSession(ISldWorks app, ModelDoc2 d, Sheet h)
        {
            this.app=app; document=d; sheet=h;
            if (document == null || !(document is DrawingDoc) || sheet == null ||
                app == null || app.IActiveDoc2 != document ||
                ((DrawingDoc)document).IGetCurrentSheet() != sheet)
                throw new InvalidOperationException("Umístění vyžaduje aktivní výkresový list.");
            documentTitle=document.GetTitle(); sheetName=sheet.GetName();
            view=document.IActiveView;
            math=app.IGetMathUtility();
            viewport=view == null ? IntPtr.Zero : new IntPtr(view.GetViewHWndx64());
            if (viewport == IntPtr.Zero || !IsWindow(viewport) || math == null)
                throw new InvalidOperationException("Grafickou plochu SOLIDWORKSu se nepodařilo získat.");
            GetWindowThreadProcessId(viewport,out swProcess);
            double w=0,t=0;
            h.GetSize(ref w,ref t);
            width=w; height=t;
            if (width <= 0 || height <= 0)
                throw new InvalidOperationException("Výkresový list nemá známé rozměry.");

            var sel=d.ISelectionManager;
            if (sel.GetSelectedObjectCount2(-1)==1)
            {
                originalSelection=sel.GetSelectedObject6(1,-1);
                originalSelectionView=sel.GetSelectedObjectsDrawingView2(1,-1);
                originalSelectionMark=sel.GetSelectedObjectMark(1);
                originalSelectionPoint=sel.GetSelectionPoint2(1,-1) as double[];
            }
        }

        internal void Start(Func<double,double,Annotation> create,Action<bool,string> completed)
        {
            if(create==null)throw new ArgumentNullException("create");
            completion=completed;
            try
            {
                // Initial point is simply on the sheet; pointer tracking takes over on entry
                // into the graphics area. No automatic collision search restricts manual placement.
                lastX=width/2; lastY=height/2;
                preview=create(lastX,lastY);
                if(preview==null)throw new InvalidOperationException("Značku pro umístění se nepodařilo vytvořit.");
                document.ClearSelection2(true);
                document.GraphicsRedraw2();
                leftDown=Down(1);rightDown=Down(2);escapeDown=Down(27);
                SubscribeMouse();
                timer=new Timer{Interval=16};
                timer.Tick+=Tick;
                timer.Start();
            }
            catch
            {
                try { DeletePreview(); } finally { RestoreSelection(); Release(); }
                throw;
            }
        }

        private void SubscribeMouse()
        {
            try
            {
                // Optional native events provide exact click coordinates. Polling is retained
                // for embedded or externally hosted panels, even with no COM event sink.
                mouse=view.GetMouse();
                mouseEvents=mouse as DMouseEvents_Event;
                if(mouseEvents==null)return;
                mouseEvents.MouseLBtnDownNotify+=OnClick;
                mouseEvents.MouseRBtnDownNotify+=OnCancelClick;
            }
            catch (Exception)
            {
                UnsubscribeMouse();
            }
        }

        private void UnsubscribeMouse()
        {
            if(mouseEvents!=null)
            {
                try { mouseEvents.MouseLBtnDownNotify-=OnClick; } catch(Exception) {}
                try { mouseEvents.MouseRBtnDownNotify-=OnCancelClick; } catch(Exception) {}
            }
            mouseEvents=null;mouse=null;
        }

        private int OnClick(int x,int y,int keys)
        {
            if (Active && !leftDown) { hasClick=true;clickX=x;clickY=y; }
            return 0;
        }

        private int OnCancelClick(int x,int y,int keys)
        {
            if (Active && !rightDown) hasCancel=true;
            return 0;
        }

        private static bool Down(int key) { return (GetAsyncKeyState(key)&0x8000)!=0; }

        private bool IsOriginalContext()
        {
            return IsWindow(viewport) && app.IActiveDoc2 == document && document.GetTitle()==documentTitle &&
                ((DrawingDoc)document).IGetCurrentSheet()==sheet && sheet.GetName()==sheetName &&
                document.IActiveView!=null && document.IActiveView.GetViewHWndx64()==viewport.ToInt64();
        }

        private bool SolidWorksForeground()
        {
            uint process;
            GetWindowThreadProcessId(GetForegroundWindow(),out process);
            return process == swProcess;
        }

        private bool CursorInViewport(out CursorPoint point)
        {
            point=new CursorPoint();
            IntPtr awareness=IntPtr.Zero;
            try
            {
                // In the external panel WinForms process DPI awareness can differ from SOLIDWORKS.
                try { awareness=SetThreadDpiAwarenessContext(GetWindowDpiAwarenessContext(viewport)); }
                catch(EntryPointNotFoundException) {}
                if(!GetCursorPos(out point))return false;
                IntPtr under=WindowFromPoint(point);
                if(under!=viewport && !IsChild(viewport,under))return false;
                if(!ScreenToClient(viewport,ref point))return false;
                ClientRect rect;
                return GetClientRect(viewport,out rect) && point.X>=rect.Left && point.X<rect.Right &&
                    point.Y>=rect.Top && point.Y<rect.Bottom;
            }
            finally
            {
                if(awareness!=IntPtr.Zero)SetThreadDpiAwarenessContext(awareness);
            }
        }

        internal bool MoveToPixel(int px,int py)
        {
            if(!Active)return false;
            double[] xy=PlacementSheetPoint(math,view,px,py);
            // The user may point outside the page, e.g. while zooming. Keep the last
            // preview position in that case, and only accept a click inside the sheet.
            if(!(xy[0]>0 && xy[0]<width && xy[1]>0 && xy[1]<height))return false;
            if(hasPreviewPosition && Math.Abs(xy[0]-lastX)+Math.Abs(xy[1]-lastY)<0.00005)return true;
            if(!preview.SetPosition2(xy[0],xy[1],0))
                throw new InvalidOperationException("SOLIDWORKS odmítl polohu značky.");
            lastX=xy[0];lastY=xy[1];hasPreviewPosition=true;
            document.GraphicsRedraw2();
            return true;
        }

        private void Tick(object sender,EventArgs args)
        {
            if(!Active)return;
            try
            {
                if(!IsOriginalContext())
                {
                    Finish(false,"Během umísťování se změnil aktivní list.");
                    return;
                }
                bool left=Down(1),right=Down(2),escape=Down(27);
                bool foreground=SolidWorksForeground();
                if(hasCancel || (foreground && escape && !escapeDown))
                {
                    Finish(false,null);
                    return;
                }
                CursorPoint point=new CursorPoint();
                bool inside=foreground && CursorInViewport(out point);
                if(!inside)point=new CursorPoint();
                if(inside && right && !rightDown)
                {
                    Finish(false,null);
                    return;
                }
                bool pollClick=inside && left && !leftDown;
                leftDown=left;rightDown=right;escapeDown=escape;
                if(!foreground){hasClick=false;return;}
                if(hasClick)
                {
                    hasClick=false;
                    if(MoveToPixel(clickX,clickY)){Finish(true,null);return;}
                }
                if(inside)
                {
                    bool valid=MoveToPixel(point.X,point.Y);
                    if(pollClick && valid){Finish(true,null);return;}
                }
            }
            catch(Exception e)
            {
                Finish(false,e.Message);
            }
        }

        private void RestoreSelection()
        {
            if(!IsOriginalContext())return;
            document.ClearSelection2(true);
            if(originalSelection==null)return;
            // SelectData keeps the drawing-view context and original point/mark.
            try
            {
                var manager=document.ISelectionManager;
                SelectData data=manager.CreateSelectData();
                data.Mark=originalSelectionMark;
                if(originalSelectionView!=null)data.View=originalSelectionView;
                if(originalSelectionPoint!=null && originalSelectionPoint.Length>=3)
                {
                    data.X=originalSelectionPoint[0];data.Y=originalSelectionPoint[1];data.Z=originalSelectionPoint[2];
                }
                if(manager.AddSelectionListObject(originalSelection,data))return;
            }
            catch(COMException) {}
            if(originalSelectionView!=null)originalSelectionView.SelectEntity(originalSelection,false);
        }

        private void DeletePreview()
        {
            if(preview==null)return;
            ModelDoc2 previousDocument=app.IActiveDoc2;
            string previousSheet=null;
            var originalDrawing=(DrawingDoc)document;
            bool switchedDocument=previousDocument!=document;
            bool switchedSheet=false;
            try
            {
                if(switchedDocument)
                {
                    // A change of active document cancels the command. Activate the
                    // originating document only long enough to remove our preview.
                    object[] open=app.GetDocuments() as object[];
                    if(open==null || !Array.Exists(open,item => app.IsSame(item,document)==1))
                        throw new InvalidOperationException("Původní výkres byl zavřen. Pokud byl uložen během umísťování, zkontrolujte rozpracovanou značku.");
                    int error=0;
                    if(app.ActivateDoc3(document.GetTitle(),false,1,ref error)==null || app.IActiveDoc2!=document)
                        throw new InvalidOperationException("Původní výkres nelze dočasně aktivovat pro odstranění značky.");
                }
                Sheet current=originalDrawing.IGetCurrentSheet();
                if(current!=sheet)
                {
                    previousSheet=current.GetName();
                    if(!originalDrawing.ActivateSheet(sheet.GetName()))
                        throw new InvalidOperationException("Původní list nelze dočasně aktivovat pro odstranění značky.");
                    switchedSheet=true;
                }
                document.ClearSelection2(true);
                if(!preview.Select3(false,null) || !document.Extension.DeleteSelection2(0))
                    throw new InvalidOperationException("Rozpracovanou značku se nepodařilo odstranit.");
                preview=null;
                document.GraphicsRedraw2();
            }
            finally
            {
                if(switchedSheet)originalDrawing.ActivateSheet(previousSheet);
                if(switchedDocument && previousDocument!=null)
                {
                    int error=0;
                    app.ActivateDoc3(previousDocument.GetTitle(),false,1,ref error);
                }
            }
        }

        internal void Cancel() { Finish(false,null); }

        private void Finish(bool accepted,string error)
        {
            if(disposed)return;
            // Stop callbacks before interacting with the SOLIDWORKS selection list.
            if(timer!=null)timer.Stop();
            UnsubscribeMouse();
            if(!accepted)
            {
                try { DeletePreview(); }
                catch(Exception e) { error=string.IsNullOrEmpty(error)?e.Message:error+" "+e.Message; }
            }
            try { RestoreSelection(); }
            catch(Exception e) { if(string.IsNullOrEmpty(error))error=e.Message; }
            Action<bool,string> callback=completion;
            Release();
            if(callback!=null)callback(accepted,error);
        }

        public void Dispose() { if(!disposed)Cancel(); }

        private void Release()
        {
            if(disposed)return;
            disposed=true;
            if(timer!=null){timer.Stop();timer.Tick-=Tick;timer.Dispose();timer=null;}
            UnsubscribeMouse();
            preview=null;
            completion=null;
        }
    }
}
