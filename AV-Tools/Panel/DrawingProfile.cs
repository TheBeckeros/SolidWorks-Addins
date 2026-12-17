using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

public partial class AVPanel
{
    internal const string ProfileName = "AV ČSN ISO 2026";
    private string profilePath;
    private static string AutoProfilePath
    {
        get { return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "AV Tools", "AutoDrawingProfile.txt"); }
    }

    private sealed class ProfileRule
    {
        internal readonly string Name, Target;
        internal readonly Func<string> Read;
        internal readonly Func<bool> Equal, Set;
        internal ProfileRule(string name, string target, Func<string> read, Func<bool> equal, Func<bool> set)
        {
            Name = name; Target = target; Read = read; Equal = equal; Set = set;
        }
    }

    private static string Millimetres(double value)
    {
        return (value * 1000).ToString("0.###", CultureInfo.GetCultureInfo("cs-CZ")) + " mm";
    }

    private static ProfileRule IntegerRule(ModelDocExtension ext, string name, swUserPreferenceIntegerValue_e id, int value, string display, int option = 0)
    {
        return new ProfileRule(name, display, () => {
            int actual = ext.GetUserPreferenceInteger((int)id, option);
            return actual == value ? display : actual.ToString(CultureInfo.InvariantCulture);
        }, () => ext.GetUserPreferenceInteger((int)id, option) == value, () => ext.SetUserPreferenceInteger((int)id, option, value));
    }

    private static ProfileRule ToggleRule(ModelDocExtension ext, string name, swUserPreferenceToggle_e id, bool value, int option = 0)
    {
        return new ProfileRule(name, value ? "Ano" : "Ne",
            () => ext.GetUserPreferenceToggle((int)id, option) ? "Ano" : "Ne",
            () => ext.GetUserPreferenceToggle((int)id, option) == value,
            () => ext.SetUserPreferenceToggle((int)id, option, value));
    }

    private static ProfileRule DoubleRule(ModelDocExtension ext, string name, swUserPreferenceDoubleValue_e id, double value, int option = 0)
    {
        return new ProfileRule(name, Millimetres(value), () => Millimetres(ext.GetUserPreferenceDouble((int)id, option)),
            () => Math.Abs(ext.GetUserPreferenceDouble((int)id, option) - value) < 0.000001,
            () => ext.SetUserPreferenceDouble((int)id, option, value));
    }

    private static ProfileRule FontRule(ModelDocExtension ext, string name, int id, double height, int option = 0)
    {
        return new ProfileRule(name, "ISOCPEUR " + Millimetres(height), () => {
            var format = ext.GetUserPreferenceTextFormat(id, option);
            return format == null ? "Nedostupné" : format.TypeFaceName + " " + Millimetres(format.CharHeight) +
                (format.IsHeightSpecifiedInPts() ? " (bodová výška)" : "");
        }, () => {
            var format = ext.GetUserPreferenceTextFormat(id, option);
            return format != null && !format.IsHeightSpecifiedInPts() &&
                String.Equals(format.TypeFaceName, "ISOCPEUR", StringComparison.OrdinalIgnoreCase) &&
                Math.Abs(format.CharHeight - height) < .000001;
        }, () => {
            var format = ext.GetUserPreferenceTextFormat(id, option);
            if (format == null) return false;
            format.TypeFaceName = "ISOCPEUR";
            format.CharHeight = height;
            return ext.SetUserPreferenceTextFormat(id, option, format);
        });
    }

    private static List<ProfileRule> ProfileRules(ModelDoc2 document)
    {
        var ext = document.Extension;
        var rules = new List<ProfileRule>();
        rules.Add(IntegerRule(ext, "Základ výkresové normy", swUserPreferenceIntegerValue_e.swDetailingDimensionStandard, 2, "ISO"));
        rules.Add(IntegerRule(ext, "Značky textury povrchu", (swUserPreferenceIntegerValue_e)629, 2, "ISO 21920-1"));
        rules.Add(IntegerRule(ext, "Délky", swUserPreferenceIntegerValue_e.swUnitsLinear, 0, "mm"));
        rules.Add(IntegerRule(ext, "Vedlejší délky", swUserPreferenceIntegerValue_e.swUnitsDualLinear, 0, "mm"));
        rules.Add(IntegerRule(ext, "Úhly", swUserPreferenceIntegerValue_e.swUnitsAngular, 0, "stupně"));
        rules.Add(ToggleRule(ext, "Dvojí kótování", swUserPreferenceToggle_e.swDetailingDualDimensions, false));
        rules.Add(ToggleRule(ext, "Velká písmena – poznámky", swUserPreferenceToggle_e.swDraftingStandardUppercase, false));
        rules.Add(ToggleRule(ext, "Velká písmena – tabulky", (swUserPreferenceToggle_e)676, false));
        rules.Add(ToggleRule(ext, "Velká písmena – kóty a díry", (swUserPreferenceToggle_e)754, false));
        rules.Add(DoubleRule(ext, "Mezera vynášecí čáry", swUserPreferenceDoubleValue_e.swDetailingWitnessLineGap, .0028));
        rules.Add(DoubleRule(ext, "Přesah vynášecí čáry", swUserPreferenceDoubleValue_e.swDetailingWitnessLineExtension, .0028));
        rules.Add(DoubleRule(ext, "Odstup první kóty", swUserPreferenceDoubleValue_e.swDetailingObjectToDimOffset, .010));
        rules.Add(DoubleRule(ext, "Rozestup dalších kót", swUserPreferenceDoubleValue_e.swDetailingDimToDimOffset, .007));
        var lines = new[] { 
            new { Name = "Viditelné hrany", Id = 53, Style = 0, Weight = 4 },
            new { Name = "Skryté hrany", Id = 55, Style = 1, Weight = 2 },
            new { Name = "Rovina řezu", Id = 61, Style = 3, Weight = 4 },
            new { Name = "Kóty", Id = 63, Style = 0, Weight = 2 },
            new { Name = "Konstrukční čáry", Id = 65, Style = 4, Weight = 2 },
            new { Name = "Šrafy", Id = 67, Style = 0, Weight = 2 }
        };
        var styles = new[] {"Plná", "Čárkovaná", "Dvojitě čerchovaná", "Řetězová", "Osová"};
        foreach (var line in lines)
        {
            rules.Add(IntegerRule(ext, line.Name + " – skupina tloušťky", (swUserPreferenceIntegerValue_e)line.Id,
                line.Weight, line.Weight == 4 ? "Silná (0,70 mm)" : "Tenká (0,35 mm)"));
            rules.Add(IntegerRule(ext, line.Name + " – styl", (swUserPreferenceIntegerValue_e)(line.Id + 1), line.Style, styles[line.Style]));
        }
        var weights = new[] {.00018, .00025, .00035, .0005, .0007, .001, .0014, .002};
        for (int i = 0; i < weights.Length; i++)
            rules.Add(DoubleRule(ext, "Tloušťka čáry " + (i + 1), (swUserPreferenceDoubleValue_e)(48 + i), weights[i]));
        var types = new[] { "Celkové", "Úhlové", "Obloukové", "Zkosení", "Průměrové", "Díry", "Lineární", "Souřadnicové", "Poloměrové", "Průběžné úhly" };
        for (int i = 0; i < types.Length; i++)
        {
            int option = i + 200;
            rules.Add(ToggleRule(ext, types[i] + " – ANSI zalomení odkazu", swUserPreferenceToggle_e.swDetailingDimANSIBentLeader, false, option));
            rules.Add(ToggleRule(ext, types[i] + " – přepis stylu odkazu", swUserPreferenceToggle_e.swDetailingDimLeaderOverrideStandard, false, option));
            // Each dimension type has independent line properties; option 0 is the general line font.
            if (i != 0)
            {
                rules.Add(IntegerRule(ext, types[i] + " – kótovací čára", swUserPreferenceIntegerValue_e.swLineFontDimensionsThickness, 2, "0,35 mm", option));
                rules.Add(IntegerRule(ext, types[i] + " – styl kótovací čáry", swUserPreferenceIntegerValue_e.swLineFontDimensionsStyle, 0, "Plná", option));
            }
            // Match the native drawing templates. Extension-line controls
            // are supported by angle, arc, diameter, linear, ordinate and angular running dimensions.
            if (i == 1 || i == 2 || i == 4 || i == 6 || i == 7 || i == 9)
            {
                rules.Add(ToggleRule(ext, types[i] + " – převzít styl kótovací čáry", swUserPreferenceToggle_e.swDimensionsExtensionLineStyleSameAsLeader, true, option));
                rules.Add(IntegerRule(ext, types[i] + " – vynášecí čára", swUserPreferenceIntegerValue_e.swDimensionsExtensionLineStyleThickness, 2, "0,35 mm", option));
                rules.Add(IntegerRule(ext, types[i] + " – styl vynášecí čáry", swUserPreferenceIntegerValue_e.swDimensionsExtensionLineStyle, 0, "Plná", option));
            }
            rules.Add(FontRule(ext, types[i] + " – písmo kót", 1, .0035, option));
        }
        var fontNames = new[] {
            "Poznámky", "Kóty", "Řez", "Detail", "Šipka pohledu", "Drsnost", "Svar", "Obecná tabulka", "Pozice",
            "Označení detailu", "Označení řezu", "Kusovník", "Tabulka děr", "Revize", "Základny", "Geometrické tolerance",
            "Pomocný pohled", "Tabulky", "Pohled", "Popisy", "Razítko", "Ortog. pohled", "Ohyby", "Název řezu",
            "Písmeno řezu", "Měřítko řezu", "Oddělovač řezu", "Průrazy", "Poznámky ohybů", "Kořen svaru", "Název jiného pohledu",
            "Měřítko jiného pohledu", "Oddělovač jiného pohledu", "Název pomocného pohledu", "Písmeno pomocného pohledu",
            "Otočení pomocného pohledu", "Měřítko pomocného pohledu", "Oddělovač pomocného pohledu", "Otočení řezu",
            "Název ortog. pohledu", "Měřítko ortog. pohledu", "Oddělovač ortog. pohledu", "Název detailu",
            "Písmeno detailu", "Měřítko detailu", "Oddělovač detailu", "Umístění detailu", "Bod / osa / souřadnice",
            "Označení souřadnic", "MBD plechové díly", "Tabulka rodiny"
        };
        var large = new HashSet<int> { 2, 3, 4, 9, 10, 18, 23, 24, 34, 42, 43 };
        for (int i = 0; i < fontNames.Length; i++)
        {
            if (i == 16 || i == 20 || i == 21 || i == 47 || i == 48 || i == 49) continue;
            try {
                if (ext.GetUserPreferenceTextFormat(i, 0) != null)
                    rules.Add(FontRule(ext, fontNames[i] + " – písmo", i, large.Contains(i) ? .005 : .0035));
            } catch (System.Runtime.InteropServices.COMException) { }
        }
        return rules;
    }

    private static List<string> ApplyRules(IEnumerable<ProfileRule> rules)
    {
        var selected = rules.ToList();
        var failed = new List<string>();
        foreach (var rule in selected)
        {
            try
            {
                if (!rule.Equal()) rule.Set();
            }
            catch (Exception ex) { failed.Add(rule.Name + " – " + ex.Message); }
        }
        foreach (var rule in selected)
        {
            try
            {
                if (!rule.Equal()) failed.Add(rule.Name + " – zpětná kontrola neodpovídá");
            }
            catch (Exception ex) { failed.Add(rule.Name + " – nelze ověřit: " + ex.Message); }
        }
        return failed;
    }

    private static ModelDoc2 RequireDrawing(SldWorks app)
    {
        var document = app == null ? null : app.IActiveDoc2;
        if (document == null || ((IModelDoc2)document).GetType() != 3)
            throw new InvalidOperationException("Nejdřív otevři výkres.");
        return document;
    }

    private static void BackupStandard(ModelDoc2 document)
    {
        string directory = Path.Combine(Path.GetDirectoryName(AutoProfilePath), "Zálohy norem");
        Directory.CreateDirectory(directory);
        string file = Path.Combine(directory, "AV-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff") + "-" +
            Guid.NewGuid().ToString("N").Substring(0, 6) + ".sldstd");
        if (!document.Extension.SaveDraftingStandard(file) || !File.Exists(file))
            throw new IOException("Zálohu nastavení dokumentu se nepodařilo uložit.");
    }

    private static List<string> ApplyWholeProfile(ModelDoc2 document, string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("Chybí soubor výkresové normy.", path);
        if (!document.Extension.LoadDraftingStandard(path)) throw new InvalidOperationException("SOLIDWORKS normu nenačetl.");
        var failed = ApplyRules(ProfileRules(document));
        document.GraphicsRedraw2();
        return failed;
    }

    internal bool AutoProfileEnabled
    {
        get { return File.Exists(AutoProfilePath) && File.ReadAllText(AutoProfilePath).Trim() == "1"; }
    }

    internal void ApplyProfileToNewDrawing(ModelDoc2 document)
    {
        if (!AutoProfileEnabled || document == null || ((IModelDoc2)document).GetType() != 3) return;
        var errors = ApplyWholeProfile(document, profilePath);
        Message(errors.Count == 0 ? "Novému výkresu byl použit profil AV ČSN ISO." :
            "Profil nového výkresu – počet odchylek " + errors.Count, errors.Count != 0);
        if (errors.Count != 0) throw new InvalidOperationException(String.Join(System.Environment.NewLine, errors));
    }

    private void ProfileDialog()
    {
        Require(!PlacementActive, "Nejdřív dokonči umísťování značky.");
        var document = RequireDrawing(sw);
        using (var form = new Form { Text = "AV Tools / Výkresové normy ČSN/ISO", Font = Font, StartPosition = FormStartPosition.CenterParent,
            ClientSize = new System.Drawing.Size(Px(735), Px(570)), MinimumSize = new System.Drawing.Size(Px(535), Px(430)),
            BackColor = System.Drawing.Color.White, ShowInTaskbar = false, Padding = new Padding(Px(10)) })
        {
            var grid = Grid(form, 32, 54, -100, 34, 36, 36, 32);
            grid.Controls.Add(Section(ProfileName));
            var summary = new Label { Dock = DockStyle.Fill };
            grid.Controls.Add(summary);
            var list = new ListView { View = System.Windows.Forms.View.Details, CheckBoxes = true, Dock = DockStyle.Fill, FullRowSelect = true };
            list.Columns.Add("Vlastnost", Px(285));
            list.Columns.Add("Nyní", Px(170));
            list.Columns.Add("Profil AV", Px(155));
            list.Columns.Add("Stav", Px(94));
            grid.Controls.Add(list);
            var auto = new CheckBox { Text = "Použít profil automaticky jen při vytvoření nového výkresu", Dock = DockStyle.Fill, Checked = AutoProfileEnabled };
            auto.CheckedChanged += delegate {
                try { Directory.CreateDirectory(Path.GetDirectoryName(AutoProfilePath)); File.WriteAllText(AutoProfilePath, auto.Checked ? "1" : "0"); }
                catch (Exception ex) { MessageBox.Show(form, ex.Message); }
            };
            grid.Controls.Add(auto);
            Action ensure = () => {
                if (!ReferenceEquals(document, RequireDrawing(sw))) throw new InvalidOperationException("Aktivní výkres se změnil.");
            };
            Action refresh = () => {
                ensure(); list.BeginUpdate(); list.Items.Clear();
                int deviations = 0;
                foreach (var rule in ProfileRules(document))
                {
                    string actual, state; bool diff = false;
                    try { actual = rule.Read(); diff = !rule.Equal(); state = diff ? "Odchylka" : "Shoda"; }
                    catch (Exception ex) { actual = ex.Message; state = "Nedostupné"; }
                    var item = new ListViewItem(new[] { rule.Name, actual, rule.Target, state }) { Tag = rule, Checked = diff };
                    list.Items.Add(item);
                    if (diff) deviations++;
                }
                list.EndUpdate();
                var sheet = ((DrawingDoc)document).IGetCurrentSheet();
                var props = sheet == null ? null : sheet.GetProperties2() as double[];
                string projection = props != null && props.Length > 4 ? (props[4] != 0 ? "1. kvadrant" : "3. kvadrant – ověř značku a pohledy") : "nezjištěno";
                summary.Text = document.GetTitle() + "  •  " + deviations + " odchylek v kontrolovaných vlastnostech." + System.Environment.NewLine +
                    "Promítání: " + projection + ". Kontrola profilu nenahrazuje kontrolu výkresu.";
            };
            Action<Action> run = action => {
                try { ensure(); action(); }
                catch (Exception ex) { MessageBox.Show(form, ex.Message, "AV Tools", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            Action<List<string>> show = errors => {
                refresh();
                if (errors.Count != 0) MessageBox.Show(form, String.Join(System.Environment.NewLine, errors), "Neověřené změny profilu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };
            grid.Controls.Add(Across(Btn("Zkontrolovat", () => run(refresh)), Btn("Opravit zaškrtnuté", () => run(() => {
                var selected = list.CheckedItems.Cast<ListViewItem>().Select(item => (ProfileRule)item.Tag).ToList();
                if (selected.Count == 0) return;
                BackupStandard(document);
                show(ApplyRules(selected)); document.GraphicsRedraw2();
            }), true)));
            grid.Controls.Add(Across(Btn("Použít celý profil AV", () => run(() => {
                if (MessageBox.Show(form, "Načtení profilu změní výchozí nastavení výkresu. Pokračovat?", ProfileName,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                BackupStandard(document); show(ApplyWholeProfile(document, profilePath));
            }), true), Btn("Kontrola listu", () => run(() => MessageBox.Show(form, AuditDocument(document), "Kontrola listu")))));
            grid.Controls.Add(Across(Btn("Importovat .sldstd", () => run(() => {
                using (var file = new OpenFileDialog { Filter = "Výkresový standard (*.sldstd)|*.sldstd", CheckFileExists = true })
                {
                    if (file.ShowDialog(form) != DialogResult.OK) return;
                    BackupStandard(document);
                    if (!document.Extension.LoadDraftingStandard(file.FileName)) throw new IOException("SOLIDWORKS normu nenačetl.");
                    document.GraphicsRedraw2(); refresh();
                }
            })), Btn("Exportovat .sldstd", () => run(() => {
                using (var file = new SaveFileDialog { Filter = "Výkresový standard (*.sldstd)|*.sldstd", FileName = ProfileName + ".sldstd", AddExtension = true })
                {
                    if (file.ShowDialog(form) != DialogResult.OK) return;
                    if (!document.Extension.SaveDraftingStandard(file.FileName)) throw new IOException("SOLIDWORKS normu neuložil.");
                }
            }))));
            grid.Controls.Add(new Label { Text = "Původní standard se před změnou zálohuje v místních datech AV Tools.", Dock = DockStyle.Fill });
            refresh(); form.ShowDialog(this);
        }
    }
}

