using System;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swpublished;

[assembly: ComVisible(false)]
[assembly: AssemblyVersion("1.2.2.0")]
[assembly: AssemblyFileVersion("3.2.0.0")]

namespace AvTools
{
    [ComVisible(true)]
    [Guid("A48D4142-5B91-446F-9C6E-B032F0DBBE69")]
    [ProgId("AvTools.SolidWorksAddin")]
    [ClassInterface(ClassInterfaceType.AutoDispatch)]
    public sealed partial class SolidWorksAddin : ISwAddin
    {
        private const int CommandGroupId = 1842054;
        private const int ShowPanelCommandId = 1;
        private const int DrawingDocumentType = 3;
        private const int MenuAndToolbar = 3;
        private const int TextBelowIcon = 2;
        private const string Name = "AV Tools";
        private SldWorks application;
        private TaskpaneView taskPane;
        private AVPanel panel;
        private NavigationController navigation;
        private CommandManager commands;
        private CommandTab drawingTab;
        private DrawingDoc drawing;
        private Timer timer;
        private bool contextChanged;
        private bool documentChanged;
        private readonly Queue<ModelDoc2> newDrawings = new Queue<ModelDoc2>();

        public bool ConnectToSW(object solidWorks, int cookie)
        {
            try
            {
                application = (SldWorks)solidWorks;
                if (!application.SetAddinCallbackInfo2(0, this, cookie))
                    throw new InvalidOperationException("SOLIDWORKS odmítl registraci příkazů AV Tools.");

                string assets = FindAssets();
                string icon = Path.Combine(assets, "AV.bmp");
                panel = new AVPanel(application, assets);
                taskPane = application.CreateTaskpaneView2(icon, Name + " 3.2.0");
                if (taskPane == null || !taskPane.DisplayWindowFromHandlex64(panel.Handle.ToInt64()))
                    throw new InvalidOperationException("Pravý panel AV Tools se nepodařilo připojit.");

                try
                {
                    navigation = new NavigationController(application, () => panel != null && panel.PlacementActive);
                    panel.AttachNavigation(navigation);
                }
                catch (Exception exception)
                {
                    Log("Navigace AV Tools", exception);
                    Cleanup(() => { if (navigation != null) navigation.Dispose(); });
                    navigation = null;
                }
                panel.Visible = true;
                // Defer reading the model until SOLIDWORKS finishes its activation event.
                timer = new Timer { Interval = 500 };
                timer.Tick += RefreshPanel;
                application.ActiveModelDocChangeNotify += OnActiveDocumentChanged;
                application.FileNewNotify2 += OnFileNew;
                documentChanged = contextChanged = true;
                timer.Start();
                try
                {
                    CreateCommands(cookie, icon);
                }
                catch (Exception exception)
                {
                    Log("Příkazy AV Tools", exception);
                }

                CreateRelationCommands();
                return true;
            }
            catch (Exception exception)
            {
                Log("Načtení AV Tools", exception);
                DisconnectFromSW();
                return false;
            }
        }

        public bool DisconnectFromSW()
        {
            if (timer != null)
            {
                timer.Stop();
                timer.Dispose();
                timer = null;
            }
            Cleanup(() => { if (application != null) { application.ActiveModelDocChangeNotify -= OnActiveDocumentChanged; application.FileNewNotify2 -= OnFileNew; } });
            newDrawings.Clear();
            Cleanup(() => { if (navigation != null) navigation.Dispose(); });
            navigation = null;
            Cleanup(() => BindDrawing(null));
            RemoveRelationCommands();
            Cleanup(() => { if (drawingTab != null) commands.RemoveCommandTab(drawingTab); });
            Cleanup(() => { if (commands != null) commands.RemoveCommandGroup2(CommandGroupId, true); });
            Cleanup(() => { if (taskPane != null) taskPane.DeleteView(); });
            Cleanup(() => { if (panel != null) panel.Dispose(); });
            drawingTab = null;
            commands = null;
            taskPane = null;
            panel = null;
            application = null;
            return true;
        }

        // A COM client can call the add-in from a worker thread. Never change
        // WinForms controls or call back into the SW window from that thread.
        private bool PostToPanel(Action action)
        {
            var target = panel;
            if (target == null || target.IsDisposed || !target.IsHandleCreated) return true;
            if (!target.InvokeRequired) return false;
            target.BeginInvoke(new Action(() => {
                if (panel == target && !target.IsDisposed) Cleanup(action);
            }));
            return true;
        }

        public void ShowPanel()
        {
            if (PostToPanel(ShowPanel)) return;
            Cleanup(() =>
            {
                if (taskPane == null) return;
                taskPane.ShowView();
                panel.Fit();
            });
        }

        public string ActivePanelMode() { return panel.CurrentMode; }
        public void ShowModeling() { if(PostToPanel(ShowModeling)) return; ShowPanel(); panel.ShowMode(false); }
        public void ShowDrawing() { if(PostToPanel(ShowDrawing)) return; ShowPanel(); panel.ShowMode(true); }
        public int RelationTabCount() { return relationTabs.Count; }

        public string NavigationStatus()
        {
            return navigation == null ? "unavailable" : navigation.Status();
        }

        public void ConfigureNavigation(bool enabled, int sensitivity, int clickTolerance)
        {
            if (PostToPanel(() => ConfigureNavigation(enabled,sensitivity,clickTolerance))) return;
            if (navigation == null) throw new InvalidOperationException("Navigace AV Tools není dostupná.");
            navigation.Configure(new NavigationSettings(enabled, sensitivity, clickTolerance));
            panel.SyncNavigation();
        }

        public void ResetNavigation()
        {
            ConfigureNavigation(true, 100, 2);
        }

        public void ShowNavigation()
        {
            if (PostToPanel(ShowNavigation)) return;
            ShowPanel();
            panel.ShowNavigation();
        }

        private static string FindAssets()
        {
            string directory = Path.GetDirectoryName(typeof(SolidWorksAddin).Assembly.Location);
            foreach (string candidate in new[] { directory, Path.Combine(directory, "Panel"), Path.Combine(directory, "..", "Panel") })
                if (File.Exists(Path.Combine(candidate, "AV.bmp")) && File.Exists(Path.Combine(candidate, "Predpisy.txt")))
                    return Path.GetFullPath(candidate);
            throw new DirectoryNotFoundException("Chybí AV.bmp nebo knihovna Predpisy.txt v balíčku AV Tools.");
        }

        private int OnFileNew(object created, int documentType, string templateName)
        {
            if (documentType == DrawingDocumentType && created is ModelDoc2)
                Cleanup(() => { if (panel != null && panel.AutoProfileEnabled) newDrawings.Enqueue((ModelDoc2)created); });
            return 0;
        }

        private int OnActiveDocumentChanged()
        {
            documentChanged = contextChanged = true;
            return 0;
        }

        private int OnActiveSheetChanged(string sheetName)
        {
            contextChanged = true;
            return 0;
        }

        private void BindDrawing(DrawingDoc next)
        {
            if (ReferenceEquals(drawing, next)) return;
            var previous = drawing;
            drawing = null;
            if (previous != null) Cleanup(() => previous.ActivateSheetPostNotify -= OnActiveSheetChanged);
            if (next != null) next.ActivateSheetPostNotify += OnActiveSheetChanged;
            drawing = next;
        }

        private void RefreshPanel(object sender, EventArgs args)
        {
            Cleanup(() =>
            {
                while (newDrawings.Count != 0)
                {
                    var created = newDrawings.Dequeue();
                    Cleanup(() => panel.ApplyProfileToNewDrawing(created));
                }
                if (documentChanged)
                {
                    documentChanged = false;
                    relationJob = null;
                    panel.SwitchDocumentMode();
                }
                if (contextChanged)
                {
                    contextChanged = false;
                    var document = application.IActiveDoc2;
                    BindDrawing(document != null && ((IModelDoc2)document).GetType() == DrawingDocumentType
                        ? (DrawingDoc)document : null);
                    panel.ContextChanged();
                }
                RefreshRelationState();
                if (panel.Visible) panel.Fit();
                panel.RefreshNavigationStatus();
            });
        }

        private void CreateCommands(int cookie, string icon)
        {
            commands = application.GetCommandManager(cookie);
            int errors = 0;
            var group = commands.CreateCommandGroup2(CommandGroupId, Name,
                "Razítko a výrobní předpisy", "Otevřít AV Tools", -1, false, ref errors);
            if (group == null)
                throw new InvalidOperationException("SOLIDWORKS nevytvořil příkazy AV Tools (" + errors + ").");

            group.SmallIconList = icon;
            group.LargeIconList = icon;
            group.SmallMainIcon = icon;
            group.LargeMainIcon = icon;
            int index = group.AddCommandItem2("Otevřít AV Tools", -1, "Razítko a výrobní předpisy",
                "Otevřít AV Tools", 0, "ShowPanel", "", ShowPanelCommandId, MenuAndToolbar);
            group.HasToolbar = true;
            group.HasMenu = true;
            if (index < 0 || !group.Activate())
                throw new InvalidOperationException("SOLIDWORKS neaktivoval příkaz Otevřít AV Tools.");

            drawingTab = commands.GetCommandTab(DrawingDocumentType, Name);
            if (drawingTab != null) return;
            drawingTab = commands.AddCommandTab(DrawingDocumentType, Name);
            var box = drawingTab.AddCommandTabBox();
            if (!box.AddCommands(new[] { group.get_CommandID(index) }, new[] { TextBelowIcon }))
                throw new InvalidOperationException("SOLIDWORKS nepřidal příkaz do záložky AV Tools.");
        }

        private static void Cleanup(Action action)
        {
            try { action(); }
            catch (Exception exception) { Log("AV Tools", exception); }
        }

        private static void Log(string operation, Exception exception)
        {
            string entry = operation + System.Environment.NewLine + exception;
            Trace.WriteLine(entry);
            try
            {
                string directory = Path.GetDirectoryName(typeof(SolidWorksAddin).Assembly.Location);
                File.AppendAllText(Path.Combine(directory, "AV-Tools.log"), DateTime.Now.ToString("s") + " " + entry + System.Environment.NewLine);
            }
            catch (IOException) {}
            catch (UnauthorizedAccessException) {}
        }
    }
}
