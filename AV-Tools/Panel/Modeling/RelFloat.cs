// Plovouci okno vazeb ve skici: jeden radek ikon vazeb, rezim, Spustit/Vypnout a zprava.
// Okno patri hlavnimu oknu SolidWorks, takze zustava nad nim a neschovava se jako panel uloh
// (u panelu prvni klik do modelu jen zavre vysunuty panel). Stav sdili se zalozkou Skica.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SolidWorks.Interop.sldworks;

namespace S4Ai
{
    public class RelFloat : Form
    {
        static RelFloat open;

        readonly SldWorks sw;
        readonly RelationJob job;
        readonly List<TileButton> relBtns = new List<TileButton>();
        readonly ComboBox mode;
        readonly Button run;
        readonly WrapLabel msg;
        readonly ToolTip tip = new ToolTip();
        readonly int rowWidth, rowHeight;
        bool filling;

        class HostWindow : IWin32Window { public IntPtr Handle { get; set; } }

        /// <summary>Otevre okno (nebo prepne na uz otevrene) nad hlavnim oknem SolidWorks.</summary>
        public static void ShowFor(SldWorks sw, RelationJob job)
        {
            if (open != null && !open.IsDisposed) { open.Activate(); return; }
            open = new RelFloat(sw, job);
            IntPtr h = IntPtr.Zero;
            try { var fr = sw.Frame() as Frame; if (fr != null) h = new IntPtr(fr.GetHWndx64()); } catch { }
            if (h != IntPtr.Zero) open.Show(new HostWindow { Handle = h }); else open.Show();
        }

        public static void CloseIfOpen()
        {
            if (open != null && !open.IsDisposed) open.Close();
            open = null;
        }

        RelFloat(SldWorks sw, RelationJob job)
        {
            this.sw = sw;
            this.job = job;
            Text = "AV Tools · Vazby ve skici";
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            ShowInTaskbar = false;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.Manual;
            Font = new Font("Segoe UI", 9f);
            BackColor = SystemColors.Window;

            int pad = Theme.Px(8), gap = Theme.Px(3), tile = Theme.Px(30);
            int x = pad;
            foreach (var k in Rel.Keys)
            {
                var t = new TileButton(k, false) { Size = new Size(tile, tile), Location = new Point(x, pad), Margin = Padding.Empty };
                tip.SetToolTip(t, Rel.Names[k] + " · " + Rel.Tips[k]);
                t.Click += (s, e) =>
                {
                    job.Opts.Relation = t.Key;
                    if (t.Key == "horizontal" || t.Key == "vertical") job.Opts.Pairing = "single"; // jako v originalu
                    job.Opts.Save();
                    job.OptsUpdated();
                };
                relBtns.Add(t);
                Controls.Add(t);
                x += tile + gap;
            }
            x += Theme.Px(6);
            mode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = Theme.Px(104), Location = new Point(x, pad) };
            foreach (var k in Rel.Modes) mode.Items.Add(SketchTab.ShortMode[k]);
            mode.Top = pad + (tile - mode.Height) / 2;
            mode.SelectedIndexChanged += (s, e) =>
            {
                if (filling || mode.SelectedIndex < 0) return;
                string k = Rel.Modes[mode.SelectedIndex];
                if (k == "single" && !Rel.SingleOk.Contains(job.Opts.Relation)) { Fill(); return; }
                job.Opts.Pairing = k;
                job.Opts.Save();
                job.OptsUpdated();
            };
            Controls.Add(mode);
            x += mode.Width + gap * 2;
            run = new Button
            {
                Size = new Size(Theme.Px(84), tile), Location = new Point(x, pad), FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false, Cursor = Cursors.Hand
            };
            run.Click += (s, e) => { if (job.Running) job.Stop(); else JobHost.Start(job, sw); };
            Controls.Add(run);
            x += run.Width;
            rowWidth = x - pad;
            rowHeight = tile;

            msg = new WrapLabel { Location = new Point(pad, pad + tile + Theme.Px(6)), Width = rowWidth };
            Controls.Add(msg);

            job.Changed += ShowStatus;
            job.OptsChanged += Fill;
            FormClosed += (s, e) => { job.Changed -= ShowStatus; job.OptsChanged -= Fill; if (open == this) open = null; };

            // posledni pozice, jinak vpravo nahore v hlavnim okne SW
            var p = Settings.Get("rel.float.pos", "").Split(',');
            int px, py;
            Location = p.Length == 2 && int.TryParse(p[0], out px) && int.TryParse(p[1], out py) && OnScreen(new Point(px, py))
                ? new Point(px, py)
                : new Point(Screen.PrimaryScreen.WorkingArea.Right - Theme.Px(720), Screen.PrimaryScreen.WorkingArea.Top + Theme.Px(150));
            Move += (s, e) => { if (WindowState == FormWindowState.Normal) Settings.Set("rel.float.pos", Left + "," + Top); };

            Fill();
            ShowStatus();
        }

        static bool OnScreen(Point p)
        {
            foreach (var s in Screen.AllScreens) if (s.WorkingArea.Contains(p.X + 40, p.Y + 10)) return true;
            return false;
        }

        void Fill()
        {
            filling = true;
            var o = job.Opts;
            foreach (var t in relBtns) t.Selected = t.Key == o.Relation;
            string m = o.Pairing == "single" && !Rel.SingleOk.Contains(o.Relation) ? "pairs" : o.Pairing;
            mode.SelectedIndex = Math.Max(0, Array.IndexOf(Rel.Modes, m));
            tip.SetToolTip(mode, Rel.ModeTips[m]);
            filling = false;
        }

        void ShowStatus()
        {
            run.Text = job.Running ? "Vypnout" : "Spustit";
            UiMake.SetIcon(run, job.Running ? "stop" : "run");
            UiMake.Style(run, !job.Running);
            string text = job.Message ?? "";
            if (job.Running && job.Hint != null && job.Hint != "") text = job.Hint + (text != "" ? " · " + text : "");
            if (job.Running || job.Count > 0) text = "Přidáno vazeb: " + job.Count + ". " + text;
            UiMake.Show(msg, text, job.IsError);
            msg.Height = msg.HeightFor(rowWidth);
            int pad = Theme.Px(8);
            ClientSize = new Size(rowWidth + 2 * pad, msg.Bottom + pad);
        }
    }
}
