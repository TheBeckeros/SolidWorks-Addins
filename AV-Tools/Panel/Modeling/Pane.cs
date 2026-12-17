// Panel ulohy (Task Pane) doplnku: zalozky Barvy, Stetec, Navod, Prvky, Nastroje.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SolidWorks.Interop.sldworks;

namespace S4Ai
{
    public class Pane : UserControl
    {
        readonly SldWorks sw;
        readonly TabControl tabs;
        readonly ImageList tabIcons;
        readonly TabPage tabVis;
        VisibilityTab vis;
        public readonly BrushJob Brush = new BrushJob(BrushOpts.Load());
        public readonly RelationJob Relations = new RelationJob(RelOpts.Load());


        public Pane(SldWorks sw)
        {
            this.sw = sw;
            using (var g = CreateGraphics()) Theme.S = g.DpiX / 96f;
            Font = new Font("Segoe UI", 9f);
            AutoScaleMode = AutoScaleMode.None;
            BackColor = SystemColors.Window;

            tabIcons = new ImageList { ImageSize = new Size(Theme.Px(16), Theme.Px(16)), ColorDepth = ColorDepth.Depth32Bit };
            foreach (var key in new[] { "palette", "brush", "sketch", "tree", "tools" })
                tabIcons.Images.Add(key, MiniIcon.Create(key, Theme.Px(16)));
            tabs = new TabControl { Dock = DockStyle.Fill, Multiline = true, Padding = new Point(Theme.Px(5), Theme.Px(3)), ImageList=tabIcons };

            tabs.TabPages.Add(Page("Barvy", "palette", new ColorsTab(sw)));
            tabs.TabPages.Add(Page("Štětec", "brush", new BrushTab(sw, Brush)));
            tabs.TabPages.Add(Page("Návod", "sketch", new SketchGuide()));
            vis = new VisibilityTab(sw);
            tabVis = new TabPage("Prvky") { BackColor = SystemColors.Window, Padding = new Padding(Theme.Px(4)), ImageKey = "tree" };
            tabVis.Controls.Add(vis);
            tabs.TabPages.Add(tabVis);
            tabs.TabPages.Add(Page("Nástroje", "tools", new ToolsTab(sw)));
            for (int i = 0; i < tabs.TabPages.Count; ++i) tabs.TabPages[i].ImageIndex = i;
            tabs.SelectedIndexChanged += (s, e) => { if (tabs.SelectedTab == tabVis) vis.Reload(); };
            Controls.Add(tabs);
            Dock = DockStyle.Fill;
        }

        protected override void Dispose(bool disposing) { if (disposing) { tabIcons.Dispose(); } base.Dispose(disposing); }

        static TabPage Page(string title, string icon, Column content)
        {
            var page = new TabPage(title) { BackColor = SystemColors.Window, AutoScroll = true, Padding = new Padding(Theme.Px(4)), ImageKey = icon };
            // bez Dock: ukotveny obsah se pri objeveni svisleho posuvniku nezuzi a vpravo by se orizl
            page.Controls.Add(content);
            page.Layout += (s, e) =>
            {
                var pos = page.AutoScrollPosition;
                // misto pro posuvnik je vyhrazene vzdy: sirka se pri jeho objeveni nemeni (jinak v SW zustane oriznuty obsah)
                int w = Math.Max(1, page.Width - page.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth);
                if (content.Width != w || content.Left != page.Padding.Left + pos.X || content.Top != page.Padding.Top + pos.Y)
                    content.SetBounds(page.Padding.Left + pos.X, page.Padding.Top + pos.Y, w, content.Height);
            };
            return page;
        }

        public void ShowTab(string title)
        {
            foreach (TabPage p in tabs.TabPages) if (p.Text == title) tabs.SelectedTab = p;
        }

        /// <summary>Volano z udalosti SolidWorks (zmena aktivniho dokumentu).</summary>
        public void OnActiveDocChanged()
        {
            if (IsHandleCreated && tabs.SelectedTab == tabVis) BeginInvoke(new Action(() => vis.Reload()));
        }

        public void Shutdown()
        {

            RelFloat.CloseIfOpen();
            Brush.Stop();
            Relations.Stop();
        }

        /// <summary>Spusti funkci a vypise vysledek do popisku (chyba cervene).</summary>
        public static void Run(WrapLabel result, Func<string> fn)
        {
            Cursor.Current = Cursors.WaitCursor;
            try { UiMake.Show(result, fn(), false); }
            catch (UserError ex) { UiMake.Show(result, ex.Message, true); }
            catch (Exception ex) { UiMake.Show(result, ex.GetType().Name + ": " + ex.Message, true); }
            finally { Cursor.Current = Cursors.Default; }
        }
    }

    // ================================================================== Barvy

    public class ColorsTab : Column
    {
        readonly SldWorks sw;
        readonly PaletteOpts pal = PaletteOpts.Load();
        readonly ComboBox palCombo;
        readonly GradientBar bar;
        readonly SwatchStrip preview, anchorsStrip;
        readonly WrapLabel previewInfo;
        readonly Column editor;
        readonly Button editBtn, delBtn;
        readonly SliderRow sCount, sSpread, sSat;
        readonly TextBox nameBox;
        List<string> keys = new List<string>();
        bool filling;

        public ColorsTab(SldWorks sw)
        {
            this.sw = sw;
            // ---- paleta ----
            var sec = Add(new Section("Paleta"));
            palCombo = sec.Body.Add(new PanelComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, Theme.Px(4), 0, Theme.Px(2)) });
            palCombo.Height = palCombo.PreferredHeight;
            palCombo.SelectedIndexChanged += (s, e) => PickPalette();
            bar = sec.Body.Add(new GradientBar());
            previewInfo = sec.Body.Add(UiMake.Faint(""));
            preview = sec.Body.Add(new SwatchStrip { Cell = Theme.Px(16), Gap = Theme.Px(3) });
            editBtn = sec.Body.Add(UiMake.Button("Upravit škálu", ToggleEditor, false, "edit"));

            editor = sec.Body.Add(new Column { Visible = false, Padding = new Padding(0, Theme.Px(4), 0, 0) });
            editor.Add(UiMake.Faint("Kotevní barvy (přechod zleva doprava). Klik = změnit, pravé tlačítko = odebrat."));
            anchorsStrip = editor.Add(new SwatchStrip { Cell = Theme.Px(24) });
            anchorsStrip.Clicked += EditAnchor;
            anchorsStrip.RightClicked += i => { if (pal.Scale.Anchors.Count > 2) { pal.Scale.Anchors.RemoveAt(i); Changed(); } };
            editor.Add(UiMake.Button("+ Přidat barvu doprostřed", () =>
            {
                var a = pal.Scale.Anchors;
                if (a.Count >= ColorScale.MaxAnchors) return;
                int k = Math.Max(1, a.Count / 2);
                a.Insert(k, Colors.Mid(a[k - 1], a[k]));
                Changed();
            }));
            sCount = editor.Add(new SliderRow("Počet odstínů", 3, 16, pal.Scale.Count, ""));
            sCount.Changed += v => { pal.Scale.Count = v; Changed(); };
            sSpread = editor.Add(new SliderRow("Rozptyl světlosti", 0, 30, pal.Scale.Spread, " %", true));
            sSpread.Changed += v => { pal.Scale.Spread = v; Changed(); };
            sSat = editor.Add(new SliderRow("Sytost", 30, 130, pal.Scale.Sat, " %"));
            sSat.Changed += v => { pal.Scale.Sat = v; Changed(); };
            editor.Add(UiMake.Faint("Název vlastní palety:"));
            nameBox = editor.Add(new TextBox { MaxLength = 30, Margin = new Padding(0, Theme.Px(1), 0, Theme.Px(2)) });
            nameBox.Height = nameBox.PreferredHeight;
            editor.Add(UiMake.Button("Uložit jako vlastní", SaveCustom, false, "save"));
            delBtn = editor.Add(UiMake.Button("Smazat vlastní paletu", DeleteCustom, false, "delete"));

            // ---- barvy dilu z palety (sestava) ----
            var rc = ColorOpts.Load();
            var s2 = Add(new Section("Barvy dílů z palety"));
            s2.Body.Add(UiMake.Faint("Výběr součástí omezí rozsah barvení."));
            s2.Body.Add(UiMake.Caption("Zapsat barvu"));
            Check sameParts = null, bySub = null;
            s2.Body.Add(UiMake.Combo(new[] { new[] { "asm", "Do sestavy (součást)" }, new[] { "part", "Do dílu (platí všude)" } }, rc.Level, v =>
            {
                rc.Level = v; rc.Save();
                sameParts.Box.Visible = bySub.Box.Visible = v == "asm";
                s2.Body.PerformLayout();
            }));
            Opt(s2.Body, "Jen díly, které ještě nemají barvu", rc.OnlyUncolored, v => { rc.OnlyUncolored = v; rc.Save(); });
            sameParts = Opt(s2.Body, "Stejné díly stejnou barvou", rc.SameParts, v => { rc.SameParts = v; rc.Save(); });
            Opt(s2.Body, "Pole a zrcadlení stejnou barvou jako vzor", rc.Patterns, v => { rc.Patterns = v; rc.Save(); });
            bySub = Opt(s2.Body, "Každá podsestava jednou barvou", rc.BySubasm, v => { rc.BySubasm = v; rc.Save(); });
            Opt(s2.Body, "Ignorovat součásti Toolboxu", rc.SkipToolbox, v => { rc.SkipToolbox = v; rc.Save(); });
            Opt(s2.Body, "Přeskočit skryté součásti", rc.SkipHidden, v => { rc.SkipHidden = v; rc.Save(); });
            sameParts.Box.Visible = bySub.Box.Visible = rc.Level == "asm";
            var res2 = new WrapLabel();
            s2.Body.Add(UiMake.Button("Obarvit sestavu", () => Pane.Run(res2, () => ColorFeatures.RandomColors(sw, pal, rc)), true, "assembly"));
            s2.Body.Add(res2);

            // ---- obarvit telesa dilu ----
            var cb = BodyOpts.Load();
            var s3 = Add(new Section("Obarvit tělesa dílu"));
            s3.Body.Add(UiMake.Faint("Výběr těles nebo ploch omezí rozsah barvení."));
            s3.Body.Add(UiMake.Caption("Barvit"));
            s3.Body.Add(UiMake.Combo(new[] { new[] { "solid", "Objemová tělesa" }, new[] { "surface", "Plochy (plošná tělesa)" } }, cb.BodyType, v => { cb.BodyType = v; cb.Save(); }));
            Opt(s3.Body, "Jen tělesa, která ještě nemají barvu", cb.OnlyUncolored, v => { cb.OnlyUncolored = v; cb.Save(); });
            Opt(s3.Body, "Stejná tělesa (pole, zrcadlení, kopie) stejnou barvou", cb.SameBodies, v => { cb.SameBodies = v; cb.Save(); });
            Opt(s3.Body, "Přeskočit skrytá tělesa", cb.SkipHidden, v => { cb.SkipHidden = v; cb.Save(); });
            var res3 = new WrapLabel();
            s3.Body.Add(UiMake.Button("Obarvit tělesa", () => Pane.Run(res3, () => ColorFeatures.ColorBodies(sw, pal, cb)), true, "body"));
            s3.Body.Add(res3);

            FillCombo();
            ShowScale();
        }

        public class Check { public WrapCheck Box; }

        static Check Opt(Column parent, string text, bool value, Action<bool> changed)
        {
            var c = new WrapCheck(text, value);
            c.CheckedChanged += (s, e) => changed(c.Checked);
            parent.Add(c);
            return new Check { Box = c };
        }

        void FillCombo()
        {
            filling = true;
            palCombo.Items.Clear();
            keys = new List<string>();
            foreach (var p in Colors.Palettes) { palCombo.Items.Add(p.Value.Item1); keys.Add(p.Key); }
            foreach (var n in Settings.CustomPalettes().Keys) { palCombo.Items.Add("★ " + n); keys.Add("custom:" + n); }
            int i = keys.IndexOf(pal.Key);
            palCombo.SelectedIndex = i < 0 ? 0 : i;
            filling = false;
        }

        void PickPalette()
        {
            if (filling || palCombo.SelectedIndex < 0) return;
            pal.Key = keys[palCombo.SelectedIndex];
            ColorScale custom;
            pal.Scale = pal.Key.StartsWith("custom:") && Settings.CustomPalettes().TryGetValue(pal.Key.Substring(7), out custom)
                ? custom : ColorScale.FromPreset(Colors.PaletteColors(pal.Key));
            Changed();
        }

        void Changed()
        {
            pal.Save();
            ShowScale();
        }

        void ShowScale()
        {
            bar.Anchors = pal.Scale.Anchors.ToList();
            var cols = pal.Scale.Generate();
            preview.ColorsList = cols;
            previewInfo.Text = cols.Count + " odstínů, které se použijí:";
            anchorsStrip.ColorsList = pal.Scale.Anchors.ToList();
            sCount.Value = pal.Scale.Count;
            sSpread.Value = pal.Scale.Spread;
            sSat.Value = pal.Scale.Sat;
            bool custom = pal.Key.StartsWith("custom:");
            delBtn.Visible = custom;
            if (custom && nameBox.Text == "") nameBox.Text = pal.Key.Substring(7);
            PerformLayout();
        }

        void ToggleEditor()
        {
            editor.Visible = !editor.Visible;
            editBtn.Text = editor.Visible ? "Skrýt úpravy škály" : "Upravit škálu";
            PerformLayout();
        }

        void EditAnchor(int i)
        {
            using (var dlg = new ColorDialog { Color = Theme.FromHex(pal.Scale.Anchors[i]), FullOpen = true })
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    pal.Scale.Anchors[i] = Theme.ToHex(dlg.Color);
                    Changed();
                }
        }

        void SaveCustom()
        {
            string n = nameBox.Text.Trim();
            if (n.Length > 30) n = n.Substring(0, 30);
            if (n == "") { nameBox.Focus(); return; }
            Settings.SaveCustomPalette(n, pal.Scale.Clone());
            pal.Key = "custom:" + n;
            FillCombo();
            Changed();
        }

        void DeleteCustom()
        {
            if (!pal.Key.StartsWith("custom:")) return;
            Settings.DeleteCustomPalette(pal.Key.Substring(7));
            pal.Key = "zeme";
            pal.Scale = ColorScale.FromPreset(Colors.PaletteColors("zeme"));
            nameBox.Text = "";
            FillCombo();
            Changed();
        }
    }

    // ================================================================== Stetec

    public class BrushTab : Column
    {
        readonly SldWorks sw;
        readonly BrushJob job;
        readonly Panel current;
        readonly WrapLabel currentHex, status;
        readonly SwatchStrip saved, quick;
        readonly Button toggle;
        readonly ComboBox faceLevel;
        readonly WrapLabel faceLevelCaption;

        public BrushTab(SldWorks sw, BrushJob job)
        {
            this.sw = sw;
            this.job = job;
            var o = job.Opts;
            var sec = Add(new Section("Chytrý štětec"));
            var b = sec.Body;
            b.Add(UiMake.Faint("Po spuštění klikni na prvek v grafické ploše. Barva se aplikuje okamžitě."));
            b.Add(UiMake.Caption("Barvit"));
            b.Add(UiMake.Combo(new[] { new[] { "face", "Plochy" }, new[] { "part", "Díl (všude, kde je použitý)" }, new[] { "component", "Díl jen v této sestavě" } },
                o.Target, v => { o.Target = v; o.Save(); faceLevel.Visible = faceLevelCaption.Visible = v == "face"; b.PerformLayout(); }));
            faceLevelCaption = b.Add(UiMake.Caption("Barva plochy v sestavě"));
            faceLevel = b.Add(UiMake.Combo(new[] { new[] { "part", "Do dílu (plocha má barvu všude)" }, new[] { "asm", "Do sestavy (jen v téhle sestavě)" } },
                o.FaceLevel, v => { o.FaceLevel = v; o.Save(); }));
            faceLevel.Visible = faceLevelCaption.Visible = o.Target == "face";

            b.Add(UiMake.Caption("Barva"));
            var row = b.Add(new WrapFlow());
            current = new Panel { Size = new Size(Theme.Px(44), Theme.Px(28)), BorderStyle = BorderStyle.FixedSingle, Cursor = Cursors.Hand, Margin = new Padding(0, 0, Theme.Px(6), Theme.Px(4)) };
            current.Click += (s, e) => PickColor();
            row.Controls.Add(current);
            row.Controls.Add(UiMake.SmallButton("Vybrat…", PickColor, "palette"));
            row.Controls.Add(UiMake.SmallButton("Uložit barvu", () =>
            {
                var list = Settings.SavedColors();
                list.RemoveAll(c => string.Equals(c, o.Color, StringComparison.OrdinalIgnoreCase));
                list.Insert(0, o.Color);
                Settings.SetSavedColors(list);
                ShowColors();
            }));
            currentHex = b.Add(UiMake.Faint(""));
            b.Add(UiMake.Faint("Uložené barvy (klik = použít, pravé tlačítko = smazat):"));
            saved = b.Add(new SwatchStrip());
            saved.Clicked += i => SetColor(saved.ColorsList[i]);
            saved.RightClicked += i =>
            {
                var list = Settings.SavedColors();
                if (i < list.Count) list.RemoveAt(i);
                Settings.SetSavedColors(list);
                ShowColors();
            };
            b.Add(UiMake.Faint("Rychlý výběr z palet:"));
            quick = b.Add(new SwatchStrip { Cell = Theme.Px(16), Gap = Theme.Px(3) });
            quick.ColorsList = Colors.Palettes.SelectMany(p => p.Value.Item2).ToList();
            quick.Clicked += i => SetColor(quick.ColorsList[i]);

            toggle = b.Add(UiMake.Button("Spustit štětec", Toggle, true, "run"));
            status = b.Add(new WrapLabel());
            job.Changed += ShowStatus;
            ShowColors();
            ShowStatus();
        }

        void PickColor()
        {
            using (var dlg = new ColorDialog { Color = Theme.FromHex(job.Opts.Color), FullOpen = true })
                if (dlg.ShowDialog(this) == DialogResult.OK) SetColor(Theme.ToHex(dlg.Color));
        }

        void SetColor(string hex)
        {
            job.Opts.Color = hex.ToUpperInvariant();
            job.Opts.Save();
            ShowColors();
        }

        void ShowColors()
        {
            current.BackColor = Theme.FromHex(job.Opts.Color);
            currentHex.Text = job.Opts.Color;
            saved.ColorsList = Settings.SavedColors();
            saved.Selected = quick.Selected = job.Opts.Color;
            saved.Invalidate(); quick.Invalidate();
        }

        void Toggle()
        {
            if (job.Running) job.Stop();
            else JobHost.Start(job, sw);
        }

        void ShowStatus()
        {
            toggle.Text = job.Running ? "Vypnout štětec" : "Spustit štětec";
            UiMake.Style(toggle, !job.Running);
            UiMake.SetIcon(toggle, job.Running ? "stop" : "run");
            string msg = job.Message ?? "";
            if (job.Running || job.Count > 0) msg = (job.Running ? "Běží. " : "") + "Obarveno celkem " + job.Count + "×. " + msg;
            UiMake.Show(status, msg, job.IsError);
        }
    }

    // ================================================================== Skica: vazby klikanim

    sealed class SketchGuide : Column
    {
        public SketchGuide()
        {
            var body = Add(new Section("Malé ikony vazeb na kartě Skica")).Body;
            body.Add(UiMake.Caption("1. Otevři kartu Skica"));
            body.Add(UiMake.Faint("V dílu nebo sestavě klikni nahoře v CommandManageru pravým tlačítkem na záložku Skica a vyber Přizpůsobit."));
            body.Add(UiMake.Caption("2. Najdi příkazy AV Tools"));
            body.Add(UiMake.Faint("Na kartě Příkazy vyber v seznamu kategorií AV Vazby skici."));
            body.Add(UiMake.Caption("3. Přetáhni ikony"));
            body.Add(UiMake.Faint("Přetáhni požadované vazby mezi tlačítka na kartě Skica. Pro celou paletu stačí přetáhnout Rychlé vazby AV."));
            body.Add(UiMake.Caption("4. Zmenši tlačítka"));
            body.Add(UiMake.Faint("Nech dialog otevřený. Na přidané tlačítko klikni pravým a vypni zobrazení textu. Zopakuj u dalších ikon a potvrď OK."));
        }
    }

    public class SketchTab : Column
    {
        readonly SldWorks sw;
        readonly RelationJob job;
        readonly List<TileButton> relBtns = new List<TileButton>(), modeBtns = new List<TileButton>();
        readonly WrapLabel relDesc, modeDesc, status;
        readonly Button toggle;
        readonly StageView stage;
        readonly ToolTip tip = new ToolTip();

        public static readonly Dictionary<string, string> ShortMode = new Dictionary<string, string>
        {
            { "single", "Samostatně" }, { "pairs", "Po dvojicích" }, { "chain", "Řetězec" }, { "anchor", "K prvnímu" },
        };

        public SketchTab(SldWorks sw, RelationJob job)
        {
            this.sw = sw;
            this.job = job;
            var o = job.Opts;
            var sec = Add(new Section("Vazby ve skici klikáním"));
            var b = sec.Body;
            b.Add(UiMake.Caption("Vazba"));
            var relFlow = b.Add(new ModeFlow());
            foreach (var k in Rel.Keys)
            {
                var t = new TileButton(k, false);
                tip.SetToolTip(t, Rel.Names[k] + " · " + Rel.Tips[k]);
                t.Click += (s, e) => { o.Relation = t.Key; o.Save(); job.OptsUpdated(); };
                relBtns.Add(t);
                relFlow.Controls.Add(t);
            }
            relDesc = b.Add(new WrapLabel());
            b.Add(UiMake.Caption("Režim"));
            var modeFlow = b.Add(new ModeFlow());
            foreach (var k in Rel.Modes)
            {
                var t = new TileButton(k, true, ShortMode[k]);
                tip.SetToolTip(t, Rel.ModeTips[k]);
                t.Click += (s, e) => { if (!t.Enabled) return; o.Pairing = t.Key; o.Save(); job.OptsUpdated(); };
                modeBtns.Add(t);
                modeFlow.Controls.Add(t);
            }
            modeDesc = b.Add(UiMake.Faint(""));
            b.Add(UiMake.Faint("V aktivní skice spusť režim a vybírej entity bez Ctrl."));
            toggle = b.Add(UiMake.Button("Spustit", Toggle, true, "run"));
            stage = b.Add(new StageView());
            status = b.Add(new WrapLabel());
            var pop = b.Add(UiMake.Button("Plovoucí okno", () => RelFloat.ShowFor(sw, job), false, "window"));
            tip.SetToolTip(pop, "Malé okno s vazbami, které zůstane nad SolidWorks (panel úloh se při kliknutí do modelu schovává).");
            job.Changed += ShowStatus;
            job.OptsChanged += Refresh2;
            Refresh2();
            ShowStatus();
        }

        void Refresh2()
        {
            var o = job.Opts;
            foreach (var t in relBtns) t.Selected = t.Key == o.Relation;
            bool singleOk = Rel.SingleOk.Contains(o.Relation);
            string mode = o.Pairing == "single" && !singleOk ? "pairs" : o.Pairing; // stejne jako RelationPairer
            foreach (var t in modeBtns)
            {
                t.Enabled = t.Key != "single" || singleOk;
                t.Selected = t.Key == mode;
                tip.SetToolTip(t, t.Enabled ? Rel.ModeTips[t.Key] : "Samostatně jde jen u vazeb vodorovně, svisle a pevně. Tahle vazba potřebuje dvě entity.");
            }
            relDesc.Text = Rel.Tips[o.Relation];
            modeDesc.Text = Rel.ModeTips[mode];
            PerformLayout();
        }

        void Toggle()
        {
            if (job.Running) job.Stop();
            else JobHost.Start(job, sw);
        }

        void ShowStatus()
        {
            toggle.Text = job.Running ? "Vypnout" : "Spustit";
            UiMake.Style(toggle, !job.Running);
            UiMake.SetIcon(toggle, job.Running ? "stop" : "run");
            stage.SetStage(job.Running ? job.Slots : null, job.Hint, job.Running);
            string msg = job.Message ?? "";
            if (job.Running || job.Count > 0) msg = "Přidáno vazeb: " + job.Count + ". " + msg;
            UiMake.Show(status, msg, job.IsError);
        }
    }

    // ================================================================== Prvky: viditelnost ve stromu

    public class VisibilityTab : Panel
    {
        readonly SldWorks sw;
        readonly WrapLabel title, msg;
        readonly TextBox search;
        readonly TreeView tree;
        readonly Column bottom;
        readonly NumericUpDown volume;
        List<VisItem> items = new List<VisItem>();
        ModelDoc2 doc;
        bool building;

        public VisibilityTab(SldWorks sw)
        {
            this.sw = sw;
            Dock = DockStyle.Fill;

            var top = new Column { Dock = DockStyle.Top };
            title = top.Add(new WrapLabel("Prvky") { Font = new Font("Segoe UI Semibold", 10f) });
            top.Add(UiMake.Faint("Zaškrtnuté prvky jsou zobrazené."));
            var row = top.Add(new WrapFlow());
            row.Controls.Add(UiMake.SmallButton("Načíst znovu", Reload, "reload"));
            row.Controls.Add(UiMake.SmallButton("Skrýt pomocné", () => Apply(items.Where(i => Visibility.Helper.Contains(i.Group)).Select(i => i.Key).ToList(), false), "hide"));
            row.Controls.Add(UiMake.SmallButton("Zobrazit vše", () => Apply(items.Select(i => i.Key).ToList(), true), "show"));
            search = top.Add(new TextBox { Margin = new Padding(0, Theme.Px(2), 0, Theme.Px(4)) });
            search.Height = search.PreferredHeight;
            SetCue(search, "Hledat prvek…");
            search.TextChanged += (s, e) => Build();
            msg = top.Add(new WrapLabel());

            bottom = new Column { Dock = DockStyle.Bottom, Visible = false, Padding = new Padding(0, Theme.Px(3), 0, 0) };
            bottom.Add(UiMake.Caption("Skrýt součásti s objemem pod (cm³)"));
            volume = bottom.Add(new NumericUpDown { Minimum = 0.001m, Maximum = 1000000m, DecimalPlaces = 3, Value = 1m });
            volume.Height = volume.PreferredHeight;
            bottom.Add(UiMake.Button("Skrýt malé součásti", () => Do(() =>
            {
                int n = Visibility.HideSmall(doc, (double)volume.Value);
                return n > 0 ? "Skryto " + n + " součástí." : "Žádná viditelná součást není menší.";
            }), false, "hide"));

            tree = new TreeView { Dock = DockStyle.Fill, CheckBoxes = true, HideSelection = false, ShowLines = false, FullRowSelect = true, ItemHeight = Theme.Px(22) };
            tree.AfterCheck += OnCheck;
            var menu = new ContextMenuStrip();
            menu.Items.Add("Jen tento (ostatní ve skupině skrýt)", null, (s, e) => OnlyThis());
            menu.Items.Add("Skrýt celou skupinu", null, (s, e) => GroupSet(false));
            menu.Items.Add("Zobrazit celou skupinu", null, (s, e) => GroupSet(true));
            tree.ContextMenuStrip = menu;
            tree.NodeMouseClick += (s, e) => { if (e.Button == MouseButtons.Right) tree.SelectedNode = e.Node; };

            Controls.Add(tree);
            Controls.Add(bottom);
            Controls.Add(top);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, string lp);

        static void SetCue(TextBox t, string cue)
        {
            t.HandleCreated += (s, e) => SendMessage(t.Handle, 0x1501, (IntPtr)1, cue); // EM_SETCUEBANNER
        }

        public void Reload()
        {
            try
            {
                if (sw == null) throw new UserError("Otevři součást nebo sestavu.");
                doc = SwUtil.ActiveDoc(sw, SwUtil.DocPart, SwUtil.DocAsm);
                items = Visibility.Read(doc);
                title.Text = doc.GetTitle();
                bottom.Visible = doc.GetType() == SwUtil.DocAsm;
                UiMake.Show(msg, "", false);
            }
            catch (Exception ex)
            {
                doc = null;
                items = new List<VisItem>();
                title.Text = "Prvky";
                bottom.Visible = false;
                UiMake.Show(msg, ex is UserError ? ex.Message : ex.GetType().Name + ": " + ex.Message, true);
            }
            Build();
        }

        void Build()
        {
            building = true;
            var expanded = new HashSet<string>(tree.Nodes.Cast<TreeNode>().Where(n => n.IsExpanded).Select(n => (string)n.Tag));
            bool first = tree.Nodes.Count == 0;
            tree.BeginUpdate();
            tree.Nodes.Clear();
            string q = search.Text.Trim();
            foreach (var g in Visibility.Groups)
            {
                var all = items.Where(i => i.Group == g[0]).ToList();
                if (all.Count == 0) continue;
                var shown = q == "" ? all : all.Where(i => (i.Name + " " + i.Owner).IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();
                if (shown.Count == 0) continue;
                int vis = all.Count(i => i.Visible);
                var gn = new TreeNode(g[1] + "   " + vis + " z " + all.Count + " viditelných") { Tag = "g|" + g[0], Checked = vis == all.Count, NodeFont = new Font(tree.Font, FontStyle.Bold) };
                foreach (var it in shown)
                    gn.Nodes.Add(new TreeNode(it.Owner == "" ? it.Name : it.Name + "  (" + it.Owner + ")") { Tag = it.Key, Checked = it.Visible });
                tree.Nodes.Add(gn);
                if (first || q != "" || expanded.Contains("g|" + g[0])) gn.Expand();
            }
            tree.EndUpdate();
            building = false;
        }

        void OnCheck(object sender, TreeViewEventArgs e)
        {
            if (building || e.Action == TreeViewAction.Unknown) return;
            string tag = (string)e.Node.Tag;
            if (tag.StartsWith("g|"))
                Apply(e.Node.Nodes.Cast<TreeNode>().Select(n => (string)n.Tag).ToList(), e.Node.Checked);
            else
                Apply(new List<string> { tag }, e.Node.Checked);
        }

        void OnlyThis()
        {
            var n = tree.SelectedNode;
            if (n == null || ((string)n.Tag).StartsWith("g|")) return;
            var it = items.FirstOrDefault(i => i.Key == (string)n.Tag);
            if (it == null) return;
            Do(() =>
            {
                int a = Visibility.Set(doc, items.Where(i => i.Group == it.Group && i.Key != it.Key).Select(i => i.Key).ToList(), false, items);
                int b = Visibility.Set(doc, new List<string> { it.Key }, true);
                return "Ve skupině zůstal viditelný jen " + it.Name + " (změněno " + (a + b) + ").";
            });
        }

        void GroupSet(bool show)
        {
            var n = tree.SelectedNode;
            if (n == null) return;
            if (!((string)n.Tag).StartsWith("g|")) n = n.Parent;
            Apply(n.Nodes.Cast<TreeNode>().Select(x => (string)x.Tag).ToList(), show);
        }

        void Apply(List<string> keys, bool show)
        {
            Do(() =>
            {
                int n = Visibility.Set(doc, keys, show, items);
                return n > 0 ? (show ? "Zobrazeno " : "Skryto ") + n + " " + Fmt.Plural(n, "prvek", "prvky", "prvků") + "." : "Nic se nezměnilo.";
            });
        }

        void Do(Func<string> fn)
        {
            if (doc == null) { Reload(); if (doc == null) return; }
            string text;
            bool err = false;
            try { text = fn(); }
            catch (Exception ex) { text = ex is UserError ? ex.Message : ex.GetType().Name + ": " + ex.Message; err = true; }
            try { items = Visibility.Read(doc); } catch { }
            Build();
            UiMake.Show(msg, text, err);
        }
    }

    // ================================================================== Nastroje

    public class ToolsTab : Column
    {
        public ToolsTab(SldWorks sw)
        {
            // ---- plocha pro lakovani ----
            var o = PaintOpts.Load();
            var sec = Add(new Section("Plocha pro lakování"));
            var b = sec.Body;
            b.Add(UiMake.Caption("Bez výběru"));
            b.Add(UiMake.Combo(new[] { new[] { "msg", "Upozornit, ať vyberu plochy" }, new[] { "whole", "Spočítat celý díl" } }, o.Empty, v => { o.Empty = v; o.Save(); }));
            b.Add(UiMake.Caption("Nepočítat díry pod průměr (mm, 0 = vše)"));
            b.Add(UiMake.Number(o.HolesMm, 0, 10000, 1, v => { o.HolesMm = v; o.Save(); }));
            TextBox prop = null;
            WrapLabel propCap = null;
            var save = b.Add(new WrapCheck("Uložit do vlastnosti dokumentu", o.SaveProp));
            propCap = b.Add(UiMake.Caption("Název vlastnosti"));
            prop = b.Add(new TextBox { Text = o.PropName, MaxLength = 60, Margin = new Padding(0, Theme.Px(1), 0, Theme.Px(4)) });
            prop.Height = prop.PreferredHeight;
            prop.TextChanged += (s, e) => { if (prop.Text.Trim() != "") { o.PropName = prop.Text.Trim(); o.Save(); } };
            save.CheckedChanged += (s, e) => { o.SaveProp = save.Checked; o.Save(); prop.Visible = propCap.Visible = save.Checked; b.PerformLayout(); };
            prop.Visible = propCap.Visible = o.SaveProp;

            var est = b.Add(new WrapCheck("Odhadnout spotřebu barvy", o.Estimate));
            var estBox = b.Add(new Column { Visible = o.Estimate });
            estBox.Add(UiMake.Caption("Výtěžnost (m² na litr)"));
            estBox.Add(UiMake.Number(o.Coverage, 0.1, 1000, 1, v => { o.Coverage = v; o.Save(); }));
            estBox.Add(UiMake.Caption("Počet vrstev"));
            estBox.Add(UiMake.Number(o.Layers, 1, 20, 0, v => { o.Layers = v; o.Save(); }));
            estBox.Add(UiMake.Caption("Rezerva na odpad (%)"));
            estBox.Add(UiMake.Number(o.Reserve, 0, 300, 0, v => { o.Reserve = v; o.Save(); }));
            estBox.Add(UiMake.Caption("Velikost nádoby (l)"));
            estBox.Add(UiMake.Number(o.Can, 0.05, 1000, 2, v => { o.Can = v; o.Save(); }));
            est.CheckedChanged += (s, e) => { o.Estimate = est.Checked; o.Save(); estBox.Visible = est.Checked; b.PerformLayout(); };
            var res = new WrapLabel();
            b.Add(UiMake.Button("Spočítat plochu", () => Pane.Run(res, () => ToolFeatures.PaintArea(sw, o)), true, "tools"));
            b.Add(res);

            // ---- zavrit vse krome aktivniho ----
            var s2 = Add(new Section("Zavřít vše kromě aktivního"));
            s2.Body.Add(UiMake.Faint("Při neuložených změnách se zobrazí dotaz na uložení."));
            bool closeRefs = Settings.GetBool("co.close_refs", false);
            var cr = s2.Body.Add(new WrapCheck("Zavřít i díly, které používá aktivní sestava", closeRefs));
            cr.CheckedChanged += (s, e) => Settings.SetBool("co.close_refs", cr.Checked);
            var res2 = new WrapLabel();
            s2.Body.Add(UiMake.Button("Zavřít ostatní okna", () => {
                if (MessageBox.Show(this, "Zavřít ostatní okna podle nastavených voleb?", "AV Tools", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                    Pane.Run(res2, () => ToolFeatures.CloseOthers(sw, cr.Checked));
            }, true, "close"));
            s2.Body.Add(res2);
        }
    }
}
