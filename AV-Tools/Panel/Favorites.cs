using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

public partial class AVPanel
{
    TableLayoutPanel favoriteCards;
    Label favoriteSummary;

    string FavoriteSetsDirectory
    {
        get { return Path.Combine(Path.GetDirectoryName(savedFile), "FavoriteSets"); }
    }

    void InitFavorites(Panel tab)
    {
        var g = Grid(tab, 36, 31, -100, 54);
        var save = Btn("+ Uložit současný výběr", SaveFavoriteSet, true);
        g.Controls.Add(Strip(new Control[] {save, Command("reload", "Obnovit uložené sady", RefreshFavorites)}, -100, 32));
        favoriteSummary = Section("Uložené sady");
        g.Controls.Add(favoriteSummary);
        var scroller = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        favoriteCards = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Margin = Padding.Empty };
        favoriteCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        scroller.Controls.Add(favoriteCards);
        g.Controls.Add(scroller);
        var guide = Caption("Kliknutím načteš celou sadu včetně vypnutých položek. Nahrazuje současný výběr. Původní stav vrátíš šipkou Zpět.", false);
        guide.ForeColor = secondary;
        guide.AutoEllipsis = false;
        guide.Dock = DockStyle.Fill;
        g.Controls.Add(guide);
        RefreshFavorites();
    }

    void FavoriteRow(Control row, int height)
    {
        int index = favoriteCards.RowCount++;
        favoriteCards.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(height)));
        row.Dock = DockStyle.Fill;
        favoriteCards.Controls.Add(row, 0, index);
    }

    void RefreshFavorites()
    {
        if (favoriteCards == null) return;
        favoriteCards.SuspendLayout();
        try
        {
            while (favoriteCards.Controls.Count > 0) favoriteCards.Controls[0].Dispose();
            favoriteCards.RowStyles.Clear();
            favoriteCards.RowCount = 0;
            var files = Directory.Exists(FavoriteSetsDirectory)
                ? Directory.GetFiles(FavoriteSetsDirectory, "*.avset").OrderBy(Path.GetFileName, StringComparer.CurrentCultureIgnoreCase).ToArray()
                : new string[0];
            favoriteSummary.Text = "Uložené sady  ·  " + files.Length;
            if (files.Length == 0)
            {
                var empty = Caption("Zatím nemáš uloženou žádnou sadu. Přidej předpisy ve Generátoru a ulož si celý výběr.", false);
                empty.TextAlign = ContentAlignment.MiddleCenter;
                FavoriteRow(empty, 80);
            }
            foreach (var file in files)
            {
                string name = Path.GetFileNameWithoutExtension(file);
                var load = Btn(name, () => {
                    var set = DecodeSet(File.ReadAllLines(file));
                    Snapshot();
                    queue = set;
                    SyncQueue();
                    pages.SelectedIndex = 2;
                    Message("Načtena sada „" + name + "“.");
                });
                load.TextAlign = ContentAlignment.MiddleLeft;
                tips.SetToolTip(load, "Načíst sadu „" + name + "“ do výběru.");
                var delete = Command("delete", "Odstranit sadu „" + name + "“", () => {
                    if (MessageBox.Show(this, "Odebrat uloženou sadu „" + name + "“?", "AV Tools",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                    File.Delete(file);
                    RefreshFavorites();
                    Message("Uložená sada odebrána.");
                });
                FavoriteRow(Strip(new Control[] { load, delete }, -100, 32), 38);
            }
        }
        finally { favoriteCards.ResumeLayout(true); }
    }

    void SaveFavoriteSet()
    {
        Require(queue.Count > 0, "Nejdřív přidej předpisy do výběru.");
        using (var win = Dialog("Uložit oblíbenou sadu", 135))
        {
            var g = Grid(win, 30, 30, 38);
            var title = Caption("Název sady (" + queue.Count + " položek)", true);
            title.Dock = DockStyle.Fill;
            g.Controls.Add(title);
            var name = new TextBox { MaxLength = 90, Dock = DockStyle.Fill };
            g.Controls.Add(name);
            var ok = Btn("Uložit", () => {
                string value = name.Text.Trim();
                if (value.Length == 0 || value.EndsWith(".") || value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                    Regex.IsMatch(value, @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(?:\.|$)", RegexOptions.IgnoreCase))
                {
                    MessageBox.Show(win, "Zadej platný název sady."); return;
                }
                Directory.CreateDirectory(FavoriteSetsDirectory);
                string file = Path.Combine(FavoriteSetsDirectory, value + ".avset");
                if (File.Exists(file) && MessageBox.Show(win, "Přepsat existující sadu?", "AV Tools",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                string[] data = SerializeSet();
                DecodeSet(data);
                string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllLines(temp, data);
                    if (File.Exists(file)) File.Replace(temp, file, null);
                    else File.Move(temp, file);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
                RefreshFavorites();
                win.Close();
                Message("Sada „" + value + "“ je uložená.");
            }, true);
            g.Controls.Add(Across(Btn("Zrušit", win.Close), ok));
            win.AcceptButton = ok;
            win.ShowDialog(this);
        }
    }

    sealed class GeneratorSearchItem
    {
        public Recipe Recipe;
        public string[] CatalogRow;
        public bool Starred;
        public string Category { get { return Recipe != null ? Recipe.Category : CatalogRow[0]; } }
        public string Key { get { return Recipe != null ? "recipe / " + Category + " / " + Recipe.Name : Category + " / " + CatalogRow[1]; } }
        public string Label
        {
            get
            {
                return (Starred ? "★  " : "") + Category + "  ·  " +
                    (Recipe != null ? Recipe.Name : CatalogRow[1] + "  (text)");
            }
        }
        public string Searchable
        {
            get { return Recipe != null ? Recipe.Category + " " + Recipe.Name + " " + Recipe.Hint + " " + Recipe.Pattern +
                " " + String.Join(" ", Recipe.Fields) : String.Join(" ", CatalogRow); }
        }
        public string Description
        {
            get { return Recipe != null ? Recipe.Hint : CatalogRow[3]; }
        }
        public string CatalogText { get { return CatalogRow == null ? "" : CatalogRow[2]; } }
        public bool NativeLink { get { return CatalogRow != null && (CatalogLinks.ContainsKey(CatalogRow[1]) || ToolLinks.ContainsKey(CatalogRow[1])); } }
        public override string ToString() { return Label; }
    }

    static string SearchContent(string value)
    {
        return new string(value.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).ToLowerInvariant();
    }

    void SearchGenerator()
    {
        var entries = forms.Select(f => new GeneratorSearchItem { Recipe = f }).ToList();
        string starFile = Path.Combine(Path.GetDirectoryName(savedFile), "favorites.txt");
        var starsFromDisk = File.Exists(starFile) ? new HashSet<string>(File.ReadAllLines(starFile)) : new HashSet<string>();
        entries.AddRange(catalog.Select(r => new GeneratorSearchItem { CatalogRow = r }));
        foreach (var item in entries) item.Starred = starsFromDisk.Contains(item.Key);
        using (var win = Dialog("Vyhledat předpis", 540))
        {
            var g = Grid(win, 32, 32, 29, -100, 75, 58, 34, 38);
            var category = Drop();
            category.AccessibleName = "Oblast předpisů";
            category.Items.Add("Všechny oblasti");
            category.Items.AddRange(entries.Select(item => item.Category).Distinct().ToArray());
            category.SelectedIndex = 0;
            var starred = new CheckBox { Text = "Jen ★", AccessibleName = "Pouze oblíbené položky", TextAlign = ContentAlignment.MiddleCenter };
            g.Controls.Add(Strip(new Control[] { category, starred }, -100, 77));
            var query = new TextBox { AccessibleName = "Vyhledat předpis", Dock = DockStyle.Fill };
            g.Controls.Add(Strip(new Control[] { query, Command("close", "Vymazat hledání", query.Clear) }, -100, 29));
            var count = Caption("", true);
            count.Dock = DockStyle.Fill;
            var star = Btn("☆", () => {});
            star.AccessibleName = "Přidat nebo odebrat z oblíbených";
            tips.SetToolTip(star, star.AccessibleName);
            g.Controls.Add(Strip(new Control[] { count, star }, -100, 35));
            var results = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true, AccessibleName = "Výsledky hledání" };
            g.Controls.Add(results);
            var editor = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.White,
                AccessibleName = "Text poznámky" };
            g.Controls.Add(editor);
            var guide = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White, BorderStyle = BorderStyle.None, AccessibleName = "Jak předpis použít" };
            g.Controls.Add(guide);
            GeneratorSearchItem selected = null;
            GeneratorSearchItem launch = null;
            bool nativeLaunch = false;
            var fill = Btn("Doplnit údaje", () => CatalogAction(win, () => FillCatalogText(editor)));
            var nativeLink = Btn("Nativní nástroj SW", () => {
                nativeLaunch = true;
                launch = selected;
                win.DialogResult = DialogResult.OK;
            });
            g.Controls.Add(Across(fill, nativeLink));

            var immediate = Btn("Přidat ihned", () => CatalogAction(win, () => {
                InsertStandaloneNote(canon(editor.Text));
                win.DialogResult = DialogResult.OK;
            }));
            var ok = Btn("Otevřít předpis", () => CatalogAction(win, () => {
                if (selected == null) return;
                if (selected.Recipe != null)
                {
                    launch = selected;
                    win.DialogResult = DialogResult.OK;
                    return;
                }
                var previous = phrase.Text;
                try
                {
                    phrase.Text = editor.Text;
                    AfterStage(Add() ? 0 : 2);
                }
                finally { phrase.Text = previous; }
                win.DialogResult = DialogResult.OK;
            }), true);
            g.Controls.Add(Strip(new Control[] { Btn("Zavřít", win.Close), immediate, ok }, -28, -34, -38));

            Action update = () => {
                selected = results.SelectedItem as GeneratorSearchItem;
                star.Enabled = selected != null;
                star.Text = selected != null && selected.Starred ? "★" : "☆";
                star.ForeColor = selected != null && selected.Starred ? accent : ink;
                tips.SetToolTip(star, selected != null && selected.Starred ? "Odebrat z oblíbených" : "Přidat do oblíbených");
                bool template = selected != null && selected.CatalogRow != null;
                editor.ReadOnly = !template;
                editor.Text = selected == null ? "" : template ? selected.CatalogText : selected.Recipe.Name;
                guide.Text = selected == null ? "" : selected.Description;
                fill.Enabled = template && Regex.IsMatch(editor.Text, @"\[[^\]]+\]");
                nativeLink.Enabled = selected != null && selected.NativeLink;
                nativeLink.Text = selected != null && selected.CatalogRow != null && ToolLinks.ContainsKey(selected.CatalogRow[1])
                    ? "Nástroj SW" : "Vložit značku…";
                immediate.Enabled = template && !String.IsNullOrWhiteSpace(editor.Text);
                ok.Text = template ? "Do výběru" : "Otevřít recept";
                ok.Enabled = selected != null;
            };
            Action<GeneratorSearchItem> refresh = keep => {
                var terms = Regex.Split(SearchContent(query.Text).Trim(), @"\s+").Where(term => term.Length > 0).ToArray();
                var matches = entries.Where(item => (category.SelectedIndex == 0 || item.Category == category.Text) &&
                    (!starred.Checked || item.Starred) && terms.All(term => SearchContent(item.Searchable).Contains(term))).ToArray();
                results.BeginUpdate();
                results.Items.Clear();
                results.Items.AddRange(matches);
                results.EndUpdate();
                count.Text = matches.Length + " z " + entries.Count + " položek";
                if (matches.Length != 0) results.SelectedItem = matches.Contains(keep) ? keep : matches[0];
                else update();
            };

            star.Click += (sender, args) => CatalogAction(win, () => {
                if (selected == null) return;
                var keep = selected;
                string oldText = editor.Text;
                bool wasStarred = selected.Starred;
                if (wasStarred) starsFromDisk.Remove(selected.Key);
                else starsFromDisk.Add(selected.Key);
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(starFile));
                    File.WriteAllLines(starFile, starsFromDisk.OrderBy(x => x));
                }
                catch
                {
                    if (wasStarred) starsFromDisk.Add(selected.Key);
                    else starsFromDisk.Remove(selected.Key);
                    throw;
                }
                keep.Starred = !wasStarred;
                refresh(keep);
                if (selected == keep && keep.CatalogRow != null) editor.Text = oldText;
            });
            results.SelectedIndexChanged += (sender, args) => update();
            category.SelectedIndexChanged += (sender, args) => refresh(selected);
            starred.CheckedChanged += (sender, args) => refresh(selected);
            query.TextChanged += (sender, args) => refresh(selected);
            editor.TextChanged += (sender, args) => {
                if (selected == null || selected.CatalogRow == null) return;
                fill.Enabled = Regex.IsMatch(editor.Text, @"\[[^\]]+\]");
                immediate.Enabled = !String.IsNullOrWhiteSpace(editor.Text);
            };
            results.DoubleClick += (sender, args) => {
                if (selected == null) return;
                if (selected.Recipe != null) ok.PerformClick();
                else if (fill.Enabled) fill.PerformClick();
                else editor.Focus();
            };
            win.AcceptButton = ok;
            win.Shown += (sender, args) => query.Focus();
            refresh(null);
            if (win.ShowDialog(this) != DialogResult.OK || launch == null) return;
            if (nativeLaunch) OpenCatalogNative(launch.CatalogRow[1]);
            else
            {
                topic.SelectedItem = launch.Recipe.Category;
                variant.SelectedItem = launch.Recipe.Name;
                if (pages.SelectedIndex != 3) pages.SelectedIndex = 3;
            }
        }
    }
    void CatalogAction(Form owner, Action action)
    {
        try { action(); }
        catch (Exception error) { MessageBox.Show(owner, error.Message, "AV Tools", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    void EditCatalogText(string[] row)
    {
        using (var win = Dialog(row[0] + "  /  " + row[1], 340))
        {
            var g = Grid(win, 28, -100, 80, 32, 38);
            var title = Caption("Text na výkres", true);
            title.Dock = DockStyle.Fill;
            g.Controls.Add(title);
            var editor = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, Text = row[2] };
            g.Controls.Add(editor);
            var desc = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White, BorderStyle = BorderStyle.None, Text = row[3] };
            g.Controls.Add(desc);
            var fill = Btn("Doplnit údaje", () => CatalogAction(win, () => FillCatalogText(editor)));
            bool native = CatalogLinks.ContainsKey(row[1]) || ToolLinks.ContainsKey(row[1]);
            if (native)
                g.Controls.Add(Across(fill, Btn("Nativní nástroj SW", () => { win.Close(); OpenCatalogNative(row[1]); })));
            else g.Controls.Add(fill);
            g.Controls.Add(Across(Btn("Přidat ihned", () => CatalogAction(win, () => { InsertStandaloneNote(canon(editor.Text)); win.Close(); })),
                Btn("Přidat do výběru", () => CatalogAction(win, () => {
                    var previous = phrase.Text;
                    try
                    {
                        phrase.Text = editor.Text;
                        AfterStage(Add()?0:2);
                    }
                    finally { phrase.Text = previous; }
                    win.Close();
                }), true)));
            win.ShowDialog(this);
        }
    }

    void FillCatalogText(TextBox editor)
    {
        string template = editor.Text;
        var matches = Regex.Matches(template, @"\[([^\]]+)\]").Cast<Match>().ToArray();
        if (matches.Length == 0) { editor.Focus(); return; }
        using (var win = Dialog("Doplnit údaje", Math.Min(620, 80 + matches.Length * 65)))
        {
            var g = Grid(win, -100, 37);
            var scroll = new Panel { AutoScroll = true, Dock = DockStyle.Fill };
            g.Controls.Add(scroll);
            var boxes = new List<Control>();
            int y = 0;
            foreach (var match in matches)
            {
                string name = match.Groups[1].Value;
                var label = Caption(name, false);
                label.SetBounds(0, Px(y), Px(365), Px(24));
                scroll.Controls.Add(label);
                var input = SuggestInput(name, "text");
                input.AccessibleName = name;
                input.SetBounds(0, Px(y + 26), Px(365), Px(27));
                scroll.Controls.Add(input);
                boxes.Add(input);
                y += 61;
            }
            var apply = Btn("Doplnit do textu", () => {
                if (boxes.Any(x => String.IsNullOrWhiteSpace(x.Text) || Regex.IsMatch(x.Text, @"[\[\]<>$]")))
                { MessageBox.Show(win, "Vyplň všechny hodnoty prostým textem."); return; }
                int index = 0;
                editor.Text = Regex.Replace(template, @"\[([^\]]+)\]", m => boxes[index++].Text.Trim());
                win.Close();
            }, true);
            g.Controls.Add(apply);
            win.AcceptButton = apply;
            win.ShowDialog((IWin32Window)editor.FindForm() ?? this);
        }
    }

    void OpenCatalogNative(string name)
    {
        if (ToolLinks.ContainsKey(name))
        {
            Guard();
            Require(sw.RunCommand(ToolLinks[name], ""), "Tento příkaz není k dispozici.");
            return;
        }
        var target = forms.First(f => f.Name == CatalogLinks[name]);
        pages.SelectedIndex = 3;
        topic.SelectedItem = target.Category;
        variant.SelectedItem = target.Name;
        if (target.Name == NativeName)
        {
            inputs[0].Text = name.Contains("Rz") ? "Rz" : "Ra";
            inputs[1].Text = name == "Ra 3,2" ? "3,2" : "";
            inputs[1].Focus();
        }
        else
        {
            if (name == "MAG" || name == "TIG") inputs[4].Text = name == "MAG" ? "135" : "141";
            if (name == "Geometrie") { inputs[0].Text = "Profil plochy"; inputs[7].Text = "Volný rámeček"; }
        }
        RefreshPreview();
    }
}
