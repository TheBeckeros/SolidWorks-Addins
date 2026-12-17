// Stavebni kameny panelu: sloupec s automatickou vyskou, zalamovane popisky, vzorniky barev, ikony vazeb a rezimu.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace S4Ai
{
    public static class Theme
    {
        public static readonly Color Accent = Color.FromArgb(0, 112, 190);         // SOLIDWORKS-style selection blue
        public static readonly Color AccentSoft = Color.FromArgb(219, 236, 250);
        public static readonly Color Faint = Color.FromArgb(110, 110, 110);
        public static readonly Color Error = Color.FromArgb(190, 40, 30);
        public static readonly Color Line = Color.FromArgb(195, 199, 205);
        public static readonly Color Header = Color.FromArgb(233, 236, 240);
        public static readonly Color Ink = SystemColors.ControlText;
        public static readonly Color Paper = SystemColors.Window;
        public static readonly Color Glyph = Color.FromArgb(43, 105, 149);
        public static readonly Color Gold = Color.FromArgb(236, 183, 54);
        public static float S = 1f;                                                // meritko DPI

        public static int Px(float v) { return (int)Math.Round(v * S); }

        public static Color FromHex(string h)
        {
            var c = Colors.HexToRgb(h);
            return Color.FromArgb(c[0], c[1], c[2]);
        }

        public static string ToHex(Color c) { return Colors.RgbToHex(c.R, c.G, c.B); }
    }

    /// <summary>Ovladac, ktery umi rict svou vysku pro danou sirku.</summary>
    public interface IFlexHeight
    {
        int HeightFor(int width);
    }

    /// <summary>Svisly sloupec: deti pod sebou na celou sirku, vlastni vyska = soucet.</summary>
    public class Column : Panel, IFlexHeight
    {
        public Column() { Margin = new Padding(0); }
        bool layingOut;

        public int HeightFor(int width)
        {
            int y = Padding.Vertical, w = Math.Max(1, width - Padding.Horizontal);
            foreach (Control c in Controls)
            {
                if (!c.Visible) continue;
                y += c.Margin.Vertical + ChildHeight(c, w - c.Margin.Horizontal);
            }
            return y;
        }

        static int ChildHeight(Control c, int w)
        {
            var f = c as IFlexHeight;
            if (f != null) return f.HeightFor(w);
            var flow = c as FlowLayoutPanel;
            if (flow != null) return flow.GetPreferredSize(new Size(Math.Max(1, w), 0)).Height;
            return c.Height;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            if (layingOut) return;
            layingOut = true;
            try
            {
                int y = Padding.Top, w = Math.Max(1, ClientSize.Width - Padding.Horizontal);
                foreach (Control c in Controls)
                {
                    if (!c.Visible) continue;
                    y += c.Margin.Top;
                    int cw = Math.Max(10, w - c.Margin.Horizontal);
                    int h = ChildHeight(c, cw);
                    var bounds = new Rectangle(Padding.Left + c.Margin.Left, y, cw, h);
                    if (c.Bounds != bounds) c.Bounds = bounds;
                    y += h + c.Margin.Bottom;
                }
                int total = y + Padding.Bottom;
                if (Dock != DockStyle.Fill && Height != total) Height = total;
                base.OnLayout(e);
            }
            finally { layingOut = false; }
        }

        public T Add<T>(T c) where T : Control
        {
            Controls.Add(c);
            return c;
        }
    }

    /// <summary>Oddil: nadpis a obsah, nahore tenka cara.</summary>
    public class Section : Column
    {
        public readonly Column Body;

        public Section(string title)
        {
            Padding = new Padding(0, 0, 0, Theme.Px(6));
            var head = new WrapLabel(title) {
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                BackColor = Theme.Header, ForeColor = Theme.Ink,
                Padding = new Padding(Theme.Px(6), Theme.Px(3), Theme.Px(4), Theme.Px(3)),
                Margin = new Padding(0, Theme.Px(2), 0, Theme.Px(3))
            };
            Controls.Add(head);
            Body = new Column { Padding = new Padding(Theme.Px(3), 0, Theme.Px(3), 0) };
            Controls.Add(Body);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, 0, 0, Width, 0);
        }
    }

    /// <summary>Popisek, ktery zalamuje text a ma vysku podle sirky.</summary>
    public class WrapLabel : Label, IFlexHeight
    {
        public WrapLabel(string text = "")
        {
            AutoSize = false;
            Text = text;
            Margin = new Padding(0, Theme.Px(2), 0, Theme.Px(2));
            UseMnemonic = false;
        }

        public int HeightFor(int width)
        {
            if (string.IsNullOrEmpty(Text)) return 0;
            var sz = TextRenderer.MeasureText(Text, Font, new Size(Math.Max(10, width - Padding.Horizontal), int.MaxValue), TextFormatFlags.WordBreak);
            return sz.Height + Padding.Vertical + Theme.Px(1);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            if (Parent != null) Parent.PerformLayout();
        }
    }

    /// <summary>Zaskrtavatko se zalamovanym textem.</summary>
    public class WrapCheck : CheckBox, IFlexHeight
    {
        public WrapCheck(string text, bool value)
        {
            AutoSize = false;
            Text = text;
            Checked = value;
            TextAlign = ContentAlignment.TopLeft;
            CheckAlign = ContentAlignment.TopLeft;
            Margin = new Padding(0, Theme.Px(1), 0, Theme.Px(1));
        }

        public int HeightFor(int width)
        {
            var sz = TextRenderer.MeasureText(Text, Font, new Size(Math.Max(10, width - Theme.Px(22)), int.MaxValue), TextFormatFlags.WordBreak);
            return Math.Max(Theme.Px(19), sz.Height + Theme.Px(3));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            var state = Checked
                ? (Enabled ? System.Windows.Forms.VisualStyles.CheckBoxState.CheckedNormal : System.Windows.Forms.VisualStyles.CheckBoxState.CheckedDisabled)
                : (Enabled ? System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedNormal : System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedDisabled);
            CheckBoxRenderer.DrawCheckBox(e.Graphics, new Point(1, Theme.Px(2)), state);
            var textBounds = new Rectangle(Theme.Px(20), Theme.Px(1), Math.Max(1, Width - Theme.Px(20)), Math.Max(1, Height - Theme.Px(1)));
            TextRenderer.DrawText(e.Graphics, Text, Font, textBounds, Enabled ? ForeColor : SystemColors.GrayText,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            if (Focused) ControlPaint.DrawFocusRectangle(e.Graphics, textBounds);
        }
    }

    /// <summary>Radek tlacitek nebo ikon, ktery se zalamuje.</summary>
    public class WrapFlow : FlowLayoutPanel
    {
        public WrapFlow()
        {
            WrapContents = true;
            FlowDirection = FlowDirection.LeftToRight;
            Margin = new Padding(0, Theme.Px(2), 0, Theme.Px(2));
            Padding = new Padding(0);
        }
    }

    public sealed class ModeFlow : WrapFlow
    {
        bool adjusting;

        void FitTiles(int available)
        {
            if (adjusting || available < 1) return;
            adjusting = true;
            try
            {
                bool relationGlyphs = Controls.Count > 4;
                int columns = relationGlyphs
                    ? available >= Theme.Px(360) ? 12 : available >= Theme.Px(180) ? 6 : available >= Theme.Px(120) ? 4 : 3
                    : available >= Theme.Px(320) ? 4 : available >= Theme.Px(154) ? 2 : 1;
                int width = Math.Min(Theme.Px(relationGlyphs ? 36 : 114), available / columns - Theme.Px(3));
                foreach (Control child in Controls)
                    if (child.Width != width) child.Width = Math.Max(1, width);
            }
            finally { adjusting = false; }
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            FitTiles(proposedSize.Width);
            return base.GetPreferredSize(proposedSize);
        }

        protected override void OnLayout(LayoutEventArgs args)
        {
            if (adjusting) return;
            FitTiles(ClientSize.Width);
            base.OnLayout(args);
        }
    }

    public sealed class PanelComboBox : ComboBox
    {
        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            if ((message.Msg == 0x317 || message.Msg == 0x318) && message.WParam != IntPtr.Zero && SelectedIndex >= 0)
            {
                // Native combo text is skipped by Windows in offscreen previews.
                using (var graphics = Graphics.FromHdc(message.WParam))
                {
                    var area = new Rectangle(3, 2, Math.Max(1, Width - SystemInformation.VerticalScrollBarWidth - 6), Math.Max(1, Height - 4));
                    graphics.FillRectangle(SystemBrushes.Window, area);
                    TextRenderer.DrawText(graphics, Text, Font, area, ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }
    }

    public static class UiMake
    {
        public static ComboBox Combo(string[][] choices, string value, Action<string> changed)
        {
            var cb = new PanelComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, Theme.Px(1), 0, Theme.Px(4)) };
            foreach (var c in choices) cb.Items.Add(c[1]);
            int idx = Array.FindIndex(choices, c => c[0] == value);
            cb.SelectedIndex = idx < 0 ? 0 : idx;
            cb.Height = cb.PreferredHeight;
            cb.SelectedIndexChanged += (s, e) => changed(choices[cb.SelectedIndex][0]);
            return cb;
        }

        public static Button Button(string text, Action click, bool primary = false, string icon = null)
        {
            var b = new Button
            {
                Text = text, Height = Theme.Px(28), Margin = new Padding(0, Theme.Px(4), 0, Theme.Px(2)),
                FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false, Cursor = Cursors.Hand
            };
            Style(b, primary);
            if (icon != null) SetIcon(b, icon);
            b.Click += (s, e) => click();
            return b;
        }

        public static void Style(Button b, bool primary)
        {
            b.BackColor = primary ? Theme.AccentSoft : Theme.Header;
            b.ForeColor = Theme.Ink;
            b.FlatAppearance.BorderColor = primary ? Theme.Accent : Theme.Line;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(208, 227, 243);
            b.FlatAppearance.MouseDownBackColor = Theme.AccentSoft;
            b.Font = new Font("Segoe UI", 9f, primary ? FontStyle.Bold : FontStyle.Regular);
        }

        public static Button SmallButton(string text, Action click, string icon = null)
        {
            var b = new Button
            {
                Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = new Padding(0, 0, Theme.Px(4), Theme.Px(4)),
                FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false, BackColor = SystemColors.Control, Cursor = Cursors.Hand,
                Padding = new Padding(Theme.Px(4), 0, Theme.Px(4), 0)
            };
            Style(b, false);
            if (icon != null) SetIcon(b, icon);
            b.Click += (s, e) => click();
            return b;
        }

        public static void SetIcon(Button button, string key)
        {
            if (Equals(button.Tag, key) && button.Image != null) return;
            if (button.Image != null) button.Image.Dispose();
            else button.Disposed += (s, e) => { if (button.Image != null) button.Image.Dispose(); };
            button.Tag = key;
            button.Image = MiniIcon.Create(key, Theme.Px(16));
            button.ImageAlign = ContentAlignment.MiddleLeft;
            button.TextImageRelation = TextImageRelation.ImageBeforeText;
            button.TextAlign = ContentAlignment.MiddleCenter;
        }

        public static NumericUpDown Number(double value, double min, double max, int decimals, Action<double> changed)
        {
            var n = new NumericUpDown
            {
                Minimum = (decimal)min, Maximum = (decimal)max, DecimalPlaces = decimals,
                Increment = decimals > 0 ? 0.1m : 1m, Margin = new Padding(0, Theme.Px(1), 0, Theme.Px(4))
            };
            n.Value = (decimal)Math.Max(min, Math.Min(max, value));
            n.Height = n.PreferredHeight;
            n.ValueChanged += (s, e) => changed((double)n.Value);
            return n;
        }

        public static WrapLabel Faint(string text)
        {
            return new WrapLabel(text) { ForeColor = Theme.Faint };
        }

        public static WrapLabel Caption(string text)
        {
            return new WrapLabel(text) { ForeColor = Theme.Ink, Margin = new Padding(0, Theme.Px(4), 0, Theme.Px(1)) };
        }

        /// <summary>Vypis vysledku: cerne = hotovo, cervene = chyba.</summary>
        public static void Show(WrapLabel l, string msg, bool error)
        {
            l.ForeColor = error ? Theme.Error : SystemColors.ControlText;
            l.Text = msg;
        }
    }

    /// <summary>Rada barevnych ctverecku, ktera se zalamuje. Klik a prave tlacitko hlasi index.</summary>
    public class SwatchStrip : Control, IFlexHeight
    {
        List<string> colors = new List<string>();
        public int Cell = Theme.Px(20), Gap = Theme.Px(4);
        public string Selected;
        public event Action<int> Clicked, RightClicked;
        readonly ToolTip tip = new ToolTip();
        int hover = -1;

        public SwatchStrip()
        {
            DoubleBuffered = true;
            Margin = new Padding(0, Theme.Px(2), 0, Theme.Px(4));
        }

        public List<string> ColorsList
        {
            get { return colors; }
            set { colors = value ?? new List<string>(); if (Parent != null) Parent.PerformLayout(); Invalidate(); }
        }

        int PerRow(int width) { return Math.Max(1, (width + Gap) / (Cell + Gap)); }

        public int HeightFor(int width)
        {
            if (colors.Count == 0) return Theme.Px(4);
            int rows = (colors.Count + PerRow(width) - 1) / PerRow(width);
            return rows * (Cell + Gap);
        }

        Rectangle CellRect(int i)
        {
            int pr = PerRow(Width);
            return new Rectangle((i % pr) * (Cell + Gap), (i / pr) * (Cell + Gap), Cell, Cell);
        }

        int HitTest(Point p)
        {
            for (int i = 0; i < colors.Count; i++) if (CellRect(i).Contains(p)) return i;
            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i = 0; i < colors.Count; i++)
            {
                var r = CellRect(i);
                using (var br = new SolidBrush(Theme.FromHex(colors[i]))) g.FillRectangle(br, r);
                bool sel = Selected != null && string.Equals(Selected, colors[i], StringComparison.OrdinalIgnoreCase);
                using (var p = new Pen(sel ? Theme.Accent : (i == hover ? Color.Gray : Color.FromArgb(60, 0, 0, 0)), sel ? 2.5f : 1f))
                    g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = HitTest(e.Location);
            if (h != hover)
            {
                hover = h;
                Cursor = h >= 0 && (Clicked != null || RightClicked != null) ? Cursors.Hand : Cursors.Default;
                tip.SetToolTip(this, h >= 0 ? colors[h] : null);
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            int h = HitTest(e.Location);
            if (h < 0) return;
            if (e.Button == MouseButtons.Left && Clicked != null) Clicked(h);
            if (e.Button == MouseButtons.Right && RightClicked != null) RightClicked(h);
        }
    }

    /// <summary>Plynuly prechod pres kotevni barvy.</summary>
    public class GradientBar : Control
    {
        List<string> anchors = new List<string>();

        public GradientBar()
        {
            DoubleBuffered = true;
            Height = Theme.Px(12);
            Margin = new Padding(0, Theme.Px(2), 0, Theme.Px(2));
        }

        public List<string> Anchors { set { anchors = value; Invalidate(); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (anchors.Count < 2 || Width < 2) return;
            var r = new Rectangle(0, 0, Width, Height);
            using (var br = new LinearGradientBrush(r, Color.Black, Color.White, 0f))
            {
                var blend = new ColorBlend(anchors.Count)
                {
                    Colors = anchors.Select(Theme.FromHex).ToArray(),
                    Positions = Enumerable.Range(0, anchors.Count).Select(i => (float)i / (anchors.Count - 1)).ToArray()
                };
                br.InterpolationColors = blend;
                e.Graphics.FillRectangle(br, r);
            }
        }
    }

    /// <summary>Posuvnik s popiskem a hodnotou.</summary>
    public class SliderRow : Column
    {
        readonly TrackBar bar;
        readonly WrapLabel lbl;
        readonly string label, unit;
        readonly bool pm;
        public event Action<int> Changed;

        public SliderRow(string label, int min, int max, int value, string unit, bool plusMinus = false)
        {
            this.label = label; this.unit = unit; pm = plusMinus;
            lbl = Add(new WrapLabel());
            bar = Add(new TrackBar { Minimum = min, Maximum = max, Value = Math.Max(min, Math.Min(max, value)), TickStyle = TickStyle.None, Height = Theme.Px(28), AutoSize = false });
            bar.ValueChanged += (s, e) => { ShowValue(); if (Changed != null) Changed(bar.Value); };
            ShowValue();
        }

        public int Value { get { return bar.Value; } set { bar.Value = Math.Max(bar.Minimum, Math.Min(bar.Maximum, value)); ShowValue(); } }

        void ShowValue() { lbl.Text = label + ": " + (pm ? "±" : "") + bar.Value + unit; }
    }

    // ================================================================== ikony vazeb a rezimu

    public static class RelIcons
    {
        // Ikony z UI SOLIDWROKS4Ai (24x24, carou). frame = ramecek, dots = plne body, mk = tlumena carkovana znacka.
        class Def { public bool Frame; public string Ic, Mk; public float[][] Dots; public float[][] Circles; }

        static readonly Dictionary<string, Def> Defs = new Dictionary<string, Def>
        {
            { "horizontal", new Def { Frame = true, Ic = "M7 12h10" } },
            { "vertical", new Def { Frame = true, Ic = "M12 7v10" } },
            { "coincident", new Def { Ic = "M3 19L21 5", Dots = new[] { new[] { 12f, 12f } } } },
            { "midpoint", new Def { Ic = "M3 14h18M3 11v6M21 11v6M12 5v4", Dots = new[] { new[] { 12f, 14f } } } },
            { "parallel", new Def { Ic = "M4 18L14 4M10 20L20 6" } },
            { "perpendicular", new Def { Ic = "M4 20h16M10 20V4M10 15h5v5" } },
            { "collinear", new Def { Ic = "M2 18l7-4M13 11.7l9-5.2" } },
            { "tangent", new Def { Ic = "M3 14h18", Circles = new[] { new[] { 12f, 9f, 5f } }, Dots = new[] { new[] { 12f, 14f } } } },
            { "equal", new Def { Ic = "M5 9h14M5 15h14" } },
            { "concentric", new Def { Circles = new[] { new[] { 12f, 12f, 3f }, new[] { 12f, 12f, 8f } } } },
            { "symmetric", new Def { Mk = "M12 2v4M12 8.5v1.5M12 12.5v4M12 19v3", Ic = "M4 17l4-9M20 17l-4-9",
                Dots = new[] { new[] { 4f, 17f }, new[] { 8f, 8f }, new[] { 20f, 17f }, new[] { 16f, 8f } } } },
            { "fixed", new Def { Ic = "M12 5v9M5 14h14M7 14l-2 4M11 14l-2 4M15 14l-2 4M19 14l-2 4", Dots = new[] { new[] { 12f, 5f } } } },
        };

        /// <summary>Jednoduchy prevod SVG cesty (M, L, H, V, l, h, v) na usecky.</summary>
        static List<PointF[]> Parse(string d)
        {
            var outp = new List<PointF[]>();
            if (string.IsNullOrEmpty(d)) return outp;
            var toks = new List<string>();
            var num = "";
            foreach (char ch in d)
            {
                if (char.IsLetter(ch)) { if (num != "") { toks.Add(num); num = ""; } toks.Add(ch.ToString()); }
                else if (ch == ' ' || ch == ',') { if (num != "") { toks.Add(num); num = ""; } }
                else if (ch == '-' && num != "") { toks.Add(num); num = "-"; }
                else num += ch;
            }
            if (num != "") toks.Add(num);
            var cur = new List<PointF>();
            float x = 0, y = 0;
            char cmd = 'M';
            int i = 0;
            Func<float> next = () => float.Parse(toks[i++], CultureInfo.InvariantCulture);
            while (i < toks.Count)
            {
                if (char.IsLetter(toks[i][0])) cmd = toks[i++][0];
                switch (cmd)
                {
                    case 'M':
                        if (cur.Count > 1) outp.Add(cur.ToArray());
                        x = next(); y = next(); cur = new List<PointF> { new PointF(x, y) }; cmd = 'L'; break;
                    case 'L': x = next(); y = next(); cur.Add(new PointF(x, y)); break;
                    case 'l': x += next(); y += next(); cur.Add(new PointF(x, y)); break;
                    case 'H': x = next(); cur.Add(new PointF(x, y)); break;
                    case 'h': x += next(); cur.Add(new PointF(x, y)); break;
                    case 'V': y = next(); cur.Add(new PointF(x, y)); break;
                    case 'v': y += next(); cur.Add(new PointF(x, y)); break;
                    default: i++; break;
                }
            }
            if (cur.Count > 1) outp.Add(cur.ToArray());
            return outp;
        }

        public static void Draw(Graphics g, string key, RectangleF box, Color color)
        {
            Def d;
            if (!Defs.TryGetValue(key, out d)) return;
            var st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(box.X, box.Y);
            g.ScaleTransform(box.Width / 24f, box.Height / 24f);
            using (var p = new Pen(color, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var faint = new Pen(Color.FromArgb(150, color), 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var br = new SolidBrush(color.ToArgb() == Theme.Glyph.ToArgb() ? Theme.Gold : color))
            {
                if (d.Frame) g.DrawRectangle(p, 3, 3, 18, 18);
                foreach (var line in Parse(d.Ic)) g.DrawLines(p, line);
                foreach (var line in Parse(d.Mk)) g.DrawLines(faint, line);
                if (d.Circles != null) foreach (var c in d.Circles) g.DrawEllipse(p, c[0] - c[2], c[1] - c[2], 2 * c[2], 2 * c[2]);
                if (d.Dots != null) foreach (var c in d.Dots) g.FillEllipse(br, c[0] - 2.1f, c[1] - 2.1f, 4.2f, 4.2f);
            }
            g.Restore(st);
        }

        public static GraphicsPath Rounded(RectangleF r, float rad)
        {
            var gp = new GraphicsPath();
            float d = rad * 2;
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }

        /// <summary>Schema rezimu: krouzky A, B, C, D a cary mezi nimi.</summary>
        public static void DrawMode(Graphics g, string mode, RectangleF box, Color color, Font font)
        {
            var st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            float w = mode == "anchor" ? 72 : 94, h = 46;
            float k = Math.Min(box.Width / w, box.Height / h);
            g.TranslateTransform(box.X + (box.Width - w * k) / 2 + 1 * k, box.Y + (box.Height - h * k) / 2 + 7 * k);
            g.ScaleTransform(k, k);
            var nodes = new List<Tuple<float, float, string>>();
            var links = new List<float[]>();
            if (mode == "single") { nodes.Add(Tuple.Create(10f, 16f, "A")); nodes.Add(Tuple.Create(46f, 16f, "B")); nodes.Add(Tuple.Create(82f, 16f, "C")); }
            else if (mode == "pairs")
            {
                links.Add(new[] { 9f, 16, 33, 16 }); links.Add(new[] { 59f, 16, 83, 16 });
                float[] xs = { 9, 33, 59, 83 };
                for (int i = 0; i < 4; i++) nodes.Add(Tuple.Create(xs[i], 16f, "ABCD"[i].ToString()));
            }
            else if (mode == "chain")
            {
                links.Add(new[] { 9f, 16, 83, 16 });
                float[] xs = { 9, 33, 59, 83 };
                for (int i = 0; i < 4; i++) nodes.Add(Tuple.Create(xs[i], 16f, "ABCD"[i].ToString()));
            }
            else
            {
                float[] ys = { 1, 16, 31 };
                foreach (var y in ys) links.Add(new[] { 10f, 16, 60, y });
                nodes.Add(Tuple.Create(10f, 16f, "A"));
                for (int i = 0; i < 3; i++) nodes.Add(Tuple.Create(60f, ys[i], "BCD"[i].ToString()));
            }
            using (var p = new Pen(Color.FromArgb(160, color), 1.6f))
            using (var fill = new SolidBrush(color.ToArgb() == Theme.Glyph.ToArgb() ? Theme.Gold : Color.FromArgb(190, 193, 196)))
            using (var ring = new Pen(color, 1.3f))
            using (var f = new Font(font.FontFamily, 6.5f / k * k, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                foreach (var l in links) g.DrawLine(p, l[0], l[1], l[2], l[3]);
                foreach (var n in nodes)
                {
                    g.FillEllipse(fill, n.Item1 - 7, n.Item2 - 7, 14, 14);
                    g.DrawEllipse(ring, n.Item1 - 7, n.Item2 - 7, 14, 14);
                    g.DrawString(n.Item3, f, Brushes.Black, new RectangleF(n.Item1 - 7, n.Item2 - 7, 14, 14), sf);
                }
            }
            g.Restore(st);
        }
    }

    /// <summary>Tlacitko-dlazdice (ikona vazby nebo schema rezimu), umi byt vybrane a zakazane.</summary>
    public class TileButton : Control
    {
        public readonly string Key;
        readonly bool modeTile;
        bool selected, hover;
        public string Caption;

        public TileButton(string key, bool mode, string caption = null)
        {
            Key = key; modeTile = mode; Caption = caption;
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            Size = mode ? new Size(Theme.Px(74), Theme.Px(48)) : new Size(Theme.Px(30), Theme.Px(30));
            TabStop = true;
            AccessibleName = mode ? caption : Rel.Names[key];
            AccessibleRole = AccessibleRole.PushButton;
            SetStyle(ControlStyles.Selectable, true);
            Margin = new Padding(0, 0, Theme.Px(3), Theme.Px(3));
        }

        public bool Selected { get { return selected; } set { selected = value; Invalidate(); } }

        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Cursor = Enabled ? Cursors.Hand : Cursors.No; Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); }

        protected override void OnEnter(EventArgs e) { base.OnEnter(e); Invalidate(); }
        protected override void OnLeave(EventArgs e) { base.OnLeave(e); Invalidate(); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (Enabled && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space))
            { OnClick(EventArgs.Empty); e.Handled = true; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color back = selected ? Theme.AccentSoft : hover && Enabled ? Color.FromArgb(226, 238, 249) : Theme.Header;
            Color border = selected || Focused ? Theme.Accent : Theme.Line;
            using (var br = new SolidBrush(back))
            using (var p = new Pen(border, selected ? 1.6f : 1f))
            {
                g.FillRectangle(br, r);
                g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
            }
            Color ink = !Enabled ? SystemColors.GrayText : Theme.Glyph;
            if (!modeTile)
            {
                float side = Math.Min(Width, Height) * 0.64f;
                RelIcons.Draw(g, Key, new RectangleF((Width-side)/2, (Height-side)/2, side, side), ink);
                return;
            }
            RelIcons.DrawMode(g, Key, new RectangleF(Theme.Px(4), Theme.Px(2), Width - Theme.Px(8), Height * 0.62f), ink, Font);
            TextRenderer.DrawText(g, Caption, Font, new Rectangle(0, (int)(Height * 0.62f), Width, (int)(Height * 0.36f)), Enabled ? Theme.Ink : SystemColors.GrayText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>Ukazatel vyberu u vazeb: sloty A, B (u symetrie osa) a napoveda.</summary>
    public class StageView : Control, IFlexHeight
    {
        List<Slot> slots = new List<Slot>();
        string hint = "";
        readonly Timer pulse = new Timer { Interval = 450 };
        bool phase;

        public StageView()
        {
            DoubleBuffered = true;
            Margin = new Padding(0, Theme.Px(6), 0, Theme.Px(2));
            pulse.Tick += (s, e) => { phase = !phase; Invalidate(); };
        }

        public void SetStage(List<Slot> s, string h, bool running)
        {
            slots = s ?? new List<Slot>();
            hint = h ?? "";
            if (running) pulse.Start(); else pulse.Stop();
            if (Parent != null) Parent.PerformLayout();
            Invalidate();
        }

        public int HeightFor(int width)
        {
            if (slots.Count == 0) return 0;
            var sz = TextRenderer.MeasureText(hint, Font, new Size(Math.Max(10, width), int.MaxValue), TextFormatFlags.WordBreak);
            return Theme.Px(32) + sz.Height + Theme.Px(4);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (slots.Count == 0) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int n = slots.Count, gap = Theme.Px(6);
            float w = (Width - gap * (n - 1)) / (float)n, h = Theme.Px(26);
            int waiting = slots.FindIndex(s => s.What == null);
            for (int i = 0; i < n; i++)
            {
                var s = slots[i];
                var r = new RectangleF(i * (w + gap) + 0.5f, 0.5f, w - 1, h);
                bool wait = i == waiting && pulse.Enabled;
                Color border = s.What != null ? Theme.Accent : wait && phase ? Theme.Accent : Color.FromArgb(200, 200, 200);
                using (var gp = RelIcons.Rounded(r, Theme.Px(5)))
                using (var br = new SolidBrush(s.What != null ? Theme.AccentSoft : Color.FromArgb(250, 250, 250)))
                using (var p = new Pen(border, s.What != null || (wait && phase) ? 1.6f : 1f) { DashStyle = s.What == null ? DashStyle.Dash : DashStyle.Solid })
                {
                    g.FillPath(br, gp);
                    g.DrawPath(p, gp);
                }
                string text = s.Label + ": " + (s.What ?? "…") + (s.Anchor ? " (drží)" : "");
                TextRenderer.DrawText(g, text, Font, Rectangle.Round(r), s.What != null ? SystemColors.ControlText : Theme.Faint,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            TextRenderer.DrawText(g, hint, Font, new Rectangle(0, (int)h + Theme.Px(5), Width, Height - (int)h - Theme.Px(5)), Theme.Faint, TextFormatFlags.WordBreak);
        }
    }
}
