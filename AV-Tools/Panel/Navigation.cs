using System;
using System.IO;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SolidWorks.Interop.sldworks;

namespace AvTools
{
    internal sealed class NavigationSettings
    {
        private static readonly string Folder = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "AV-SW");
        private static readonly string SettingsFile = Path.Combine(Folder, "navigation.ini");
        public readonly bool Enabled;
        public readonly int Sensitivity;
        public readonly int ClickTolerance;

        public NavigationSettings(bool enabled, int sensitivity, int clickTolerance)
        {
            if (sensitivity < 25 || sensitivity > 300)
                throw new ArgumentOutOfRangeException("sensitivity", "Citlivost musí být 25–300 %.");
            if (clickTolerance < 1 || clickTolerance > 20)
                throw new ArgumentOutOfRangeException("clickTolerance", "Tolerance kliku musí být 1–20 px.");
            Enabled = enabled;
            Sensitivity = sensitivity;
            ClickTolerance = clickTolerance;
        }

        public static NavigationSettings Default()
        {
            return new NavigationSettings(true, 100, 2);
        }

        public static NavigationSettings Load()
        {
            bool enabled = !File.Exists(Path.Combine(Folder, "pan-off.txt"));
            int sensitivity = 100;
            int tolerance = 2;
            if (File.Exists(SettingsFile))
            {
                foreach (string line in File.ReadAllLines(SettingsFile))
                {
                    var pair = line.Split(new[] { '=' }, 2);
                    if (pair.Length != 2) continue;
                    bool state;
                    int number;
                    switch (pair[0])
                    {
                        case "Enabled":
                            if (bool.TryParse(pair[1], out state)) enabled = state;
                            break;
                        case "Sensitivity":
                            if (int.TryParse(pair[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out number) && number >= 25 && number <= 300) sensitivity = number;
                            break;
                        case "ClickTolerance":
                            if (int.TryParse(pair[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out number) && number >= 1 && number <= 20) tolerance = number;
                            break;
                    }
                }
            }
            return new NavigationSettings(enabled, sensitivity, tolerance);
        }

        public void Save()
        {
            Directory.CreateDirectory(Folder);
            string temp = Path.Combine(Folder, "navigation-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllLines(temp, new[] {
                    "Enabled=" + Enabled.ToString(),
                    "Sensitivity=" + Sensitivity.ToString(CultureInfo.InvariantCulture),
                    "ClickTolerance=" + ClickTolerance.ToString(CultureInfo.InvariantCulture)
                });
                if (File.Exists(SettingsFile)) File.Replace(temp, SettingsFile, SettingsFile + ".bak");
                else File.Move(temp, SettingsFile);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }

    // Owned by the native add-in and executed on the SOLIDWORKS GUI thread.
    internal sealed class NavigationController : IDisposable
    {
        private const uint MouseMove = 0x200, RightDown = 0x204, RightUp = 0x205,
            RightDoubleClick = 0x206, CaptureChanged = 0x215, ContextMenu = 0x7b;
        private static readonly UIntPtr SubclassId = new UIntPtr(0x41564e41);
        private readonly SldWorks app;
        private readonly Func<bool> placementActive;
        private readonly Timer timer, tracker;
        private readonly WindowCallback handler;
        private ModelView view;
        private IntPtr hwnd;
        private bool down, drag, physical, blockMenu, moving, disposed;
        private int x, y, releasedAt;
        private double factor;
        private long count, clicks, ignored, suppressed;
        private string reason = "init";
        private string blocked = "";
        public NavigationSettings Settings { get; private set; }

        private delegate IntPtr WindowCallback(IntPtr window, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data);

        [DllImport("comctl32.dll")] private static extern bool SetWindowSubclass(IntPtr window, WindowCallback callback, UIntPtr id, UIntPtr data);
        [DllImport("comctl32.dll")] private static extern bool RemoveWindowSubclass(IntPtr window, WindowCallback callback, UIntPtr id);
        [DllImport("comctl32.dll")] private static extern IntPtr DefSubclassProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern IntPtr SetCapture(IntPtr window);
        [DllImport("user32.dll")] private static extern IntPtr GetCapture();
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern short GetKeyState(int key);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr window);
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out System.Drawing.Point pt);
        [DllImport("user32.dll")] private static extern bool ScreenToClient(IntPtr window, ref System.Drawing.Point pt);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr window, uint mode);

        public NavigationController(SldWorks application, Func<bool> isPlacementActive)
        {
            app = application;
            placementActive = isPlacementActive;
            Settings = NavigationSettings.Load();
            handler = WindowProc;
            tracker = new Timer { Interval = 15 };
            tracker.Tick += (o, e) => Track();
            timer = new Timer { Interval = 300 };
            timer.Tick += (o, e) => Refresh();
            timer.Start();
            Refresh();
        }

        public string Description
        {
            get {
                if (!Settings.Enabled) return "Posun pravým tlačítkem je vypnutý.";
                if (blocked != "") return blocked;
                if (hwnd == IntPtr.Zero) return "Čeká na aktivní grafickou plochu.";
                return "Aktivní v grafické ploše.";
            }
        }

        public string Status()
        {
            return hwnd.ToInt64() + "/" + count + "/" + clicks + "/" + Settings.Enabled + "/v5/" + reason + "/" + ignored + "/" + suppressed + "/" + blocked;
        }

        public void Configure(NavigationSettings settings)
        {
            settings.Save();
            Cancel();
            Settings = settings;
            Refresh();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            timer.Stop();
            Detach();
            timer.Dispose();
            tracker.Dispose();
        }

        private bool LegacyPanLoaded()
        {
            foreach (string progId in new[] { "AvTools.Pan", "AvTools.Pan2", "AvTools.Pan3", "AvTools.Pan4" })
            {
                try { if (app.GetAddInObject(progId) != null) return true; }
                catch (COMException) { }
            }
            return false;
        }

        private void Refresh()
        {
            try
            {
                if (disposed) return;
                blocked = "";
                if (!Settings.Enabled) { Detach(); return; }
                if (placementActive())
                {
                    blocked = "Pozastaveno při umisťování značky.";
                    Detach();
                    return;
                }
                if (!down && LegacyPanLoaded())
                {
                    blocked = "Vypni původní samostatný doplněk AV Pan.";
                    Detach();
                    return;
                }
                if (down)
                {
                    if (!physical || GetAsyncKeyState(2) < 0) return;
                    AwaitRelease();
                    return;
                }
                ModelDoc2 document = app.IActiveDoc2;
                ModelView nextView = document == null ? null : (ModelView)document.ActiveView;
                IntPtr nextWindow = nextView == null ? IntPtr.Zero : new IntPtr(nextView.GetViewHWndx64());
                if (nextWindow == hwnd) return;
                Detach();
                if (nextWindow == IntPtr.Zero) return;
                if (SetWindowSubclass(nextWindow, handler, SubclassId, UIntPtr.Zero))
                {
                    view = nextView;
                    hwnd = nextWindow;
                }
                else blocked = "Grafickou plochu se nepodařilo připojit.";
            }
            catch (Exception exception)
            {
                blocked = "Chyba navigace: " + exception.Message;
                Detach();
            }
        }

        // SOLIDWORKS may release mouse capture when TranslateBy redraws the view.
        private void Track()
        {
            if (!down || !physical || !drag) return;
            try
            {
                if (GetAsyncKeyState(2) >= 0) { AwaitRelease(); return; }
                if (GetAncestor(hwnd, 2) != GetForegroundWindow()) { Cancel(); return; }
                System.Drawing.Point point;
                if (GetCursorPos(out point) && ScreenToClient(hwnd, ref point))
                    MoveView(point.X, point.Y);
            }
            catch (Exception exception) { reason = exception.GetType().Name; Cancel(); }
        }

        private void AwaitRelease()
        {
            // Permit a queued button-up to arrive after async key state has changed.
            int now = System.Environment.TickCount;
            if (releasedAt == 0) releasedAt = now;
            else if (unchecked(now - releasedAt) > 150) Cancel();
        }

        private void MoveView(int a, int b)
        {
            if (moving) return;
            int dx = a - x, dy = b - y;
            if (dx == 0 && dy == 0) return;
            moving = true;
            try
            {
                x = a;
                y = b;
                view.TranslateBy(dx * factor, -dy * factor);
                count++;
            }
            finally { moving = false; }
        }

        private void Cancel()
        {
            tracker.Stop();
            down = drag = false;
            if (hwnd != IntPtr.Zero && GetCapture() == hwnd) ReleaseCapture();
        }

        private void Detach()
        {
            if (hwnd == IntPtr.Zero) return;
            if (down) Cancel();
            if (IsWindow(hwnd)) RemoveWindowSubclass(hwnd, handler, SubclassId);
            hwnd = IntPtr.Zero;
            blockMenu = false;
            view = null;
        }

        private IntPtr WindowProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr data)
        {
            try
            {
                if (message == 0x82) Detach();
                else if (Settings.Enabled && window == hwnd && blockMenu &&
                    ((message == RightUp && !down) || (message == ContextMenu && lParam.ToInt64() != -1)))
                {
                    suppressed++;
                    return IntPtr.Zero;
                }
                else if (down && drag && message == CaptureChanged && lParam == IntPtr.Zero) reason = "captureReleased";
                else if (down && (message == CaptureChanged || message == 0x1f || message == 8))
                {
                    reason = "lost" + message;
                    Cancel();
                }
                else if (down && message == 0x100 && wParam.ToInt32() == 27)
                {
                    Cancel();
                    return IntPtr.Zero;
                }
                else if (Settings.Enabled && window == hwnd && (message == RightDown || message == RightDoubleClick || message == RightUp || message == MouseMove))
                {
                    int a = unchecked((short)lParam.ToInt64());
                    int b = unchecked((short)(lParam.ToInt64() >> 16));
                    if (message == RightDown || message == RightDoubleClick)
                    {
                        if (down) Cancel();
                        blockMenu = false;
                        // Shift, Ctrl, Alt and other mouse chords remain native gestures.
                        if (placementActive() || (wParam.ToInt64() & 0x7d) != 0 || GetKeyState(18) < 0 || GetCapture() != IntPtr.Zero)
                            return DefSubclassProc(window, message, wParam, lParam);
                        double z = ((double[])view.Transform.ArrayData)[12];
                        factor = view.Scale2 / Math.Abs(z) * Settings.Sensitivity / 100.0;
                        if (factor > 0 && factor < 1e6)
                        {
                            reason = "start";
                            physical = GetAsyncKeyState(2) < 0;
                            x = a;
                            y = b;
                            SetCapture(window);
                            down = GetCapture() == window;
                            if (down)
                            {
                                releasedAt = 0;
                                blockMenu = true;
                                return IntPtr.Zero;
                            }
                        }
                    }
                    else if (down)
                    {
                        // A redraw can generate buttonless moves. Only right-up ends a drag.
                        if (message == MouseMove && (wParam.ToInt64() & 2) == 0)
                        {
                            ignored++;
                            return IntPtr.Zero;
                        }
                        long dx = (long)a - x;
                        long dy = (long)b - y;
                        int limit = Settings.ClickTolerance;
                        if (!drag && dx * dx + dy * dy >= limit * limit) drag = true;
                        if (drag)
                        {
                            if (physical && message != RightUp) tracker.Start();
                            MoveView(a, b);
                        }
                        if (message == RightUp)
                        {
                            reason = "up";
                            bool click = !drag;
                            int cx = x, cy = y;
                            Cancel();
                            if (click)
                            {
                                blockMenu = false;
                                clicks++;
                                var point = new IntPtr((cy << 16) | (cx & 65535));
                                DefSubclassProc(window, RightDown, new IntPtr(2), point);
                                return DefSubclassProc(window, RightUp, IntPtr.Zero, point);
                            }
                        }
                        return IntPtr.Zero;
                    }
                }
            }
            catch (Exception exception)
            {
                reason = exception.GetType().Name;
                bool wasCaptured = down || blockMenu;
                Cancel();
                // Once we own a press, never replay a partial gesture after an error.
                if (wasCaptured && (message == RightDown || message == RightUp || message == MouseMove))
                    return IntPtr.Zero;
            }
            return DefSubclassProc(window, message, wParam, lParam);
        }
    }
}
