using System;
using System.Drawing;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using AvTools;
using SolidWorks.Interop.swconst;

public partial class AVPanel
{
    private NavigationController navigationController;
    private CheckBox navigationEnabled, reverseWheel;
    private NumericUpDown panSensitivity, clickTolerance;
    private Button resetNavigation;
    private Label navigationStatus;
    private bool syncingNavigation;

    internal void AttachNavigation(NavigationController controller)
    {
        navigationController = controller;
        if(sw!=null)try{
            var wheel=AvPreferences.ImportedReverseWheel();
            if(wheel.HasValue){
                int option=(int)swUserPreferenceToggle_e.swViewReverseWheelZoomDirection;
                sw.SetUserPreferenceToggle(option,wheel.Value);
                Require(sw.GetUserPreferenceToggle(option)==wheel.Value,"SOLIDWORKS nepotvrdil směr kolečka.");
                AvPreferences.ConfirmReverseWheel();
            }
        }catch(Exception ex){Message("Import zoomu selhal. "+ex.Message,true);}
        SyncNavigation();
    }

    internal void ShowNavigation() { SelectMode(2); }

    internal void RefreshNavigationStatus()
    {
        if (navigationStatus != null && navigationController != null)
            navigationStatus.Text = navigationController.Description;
    }

    internal void SyncNavigation()
    {
        if (navigationEnabled == null) return;
        syncingNavigation = true;
        try
        {
            var settings = navigationController == null ? NavigationSettings.Default() : navigationController.Settings;
            bool available = navigationController != null;
            navigationEnabled.Checked = settings.Enabled;
            panSensitivity.Value = settings.Sensitivity;
            clickTolerance.Value = settings.ClickTolerance;
            navigationEnabled.Enabled = available;
            panSensitivity.Enabled = clickTolerance.Enabled = available && settings.Enabled;
            resetNavigation.Enabled = available;
            navigationStatus.Text = available ? navigationController.Description : "Navigace je dostupná v nativním doplňku AV Tools.";
            reverseWheel.Enabled = sw != null;
            if (sw != null)
            {
                try { reverseWheel.Checked = sw.GetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewReverseWheelZoomDirection); }
                catch (Exception) { reverseWheel.Enabled = false; }
            }
        }
        finally { syncingNavigation = false; }
    }

    private void ApplyNavigationControls()
    {
        if (syncingNavigation || navigationController == null) return;
        try
        {
            navigationController.Configure(new NavigationSettings(navigationEnabled.Checked, (int)panSensitivity.Value, (int)clickTolerance.Value));
            navigationStatus.Text = "Nastavení posunu uloženo.";
        }
        catch (Exception exception) { MessageBox.Show(this, exception.Message,"AV Tools"); }
        finally { SyncNavigation(); }
    }

    private void ApplyReverseWheel()
    {
        if (syncingNavigation || sw == null) return;
        try
        {
            int preference = (int)swUserPreferenceToggle_e.swViewReverseWheelZoomDirection;
            sw.SetUserPreferenceToggle(preference, reverseWheel.Checked);
            Require(sw.GetUserPreferenceToggle(preference) == reverseWheel.Checked, "SOLIDWORKS nepotvrdil změnu směru zoomu.");
            tips.SetToolTip(reverseWheel,"Platí pro celý SOLIDWORKS.");
        }
        catch (Exception e) { MessageBox.Show(this, e.Message,"AV Tools"); }
        finally { SyncNavigation(); }
    }

    private void InitNavigation(Panel page)
    {
        var table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Margin = Padding.Empty };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        page.Controls.Add(table);
        Action<Control, int> row = (control, height) =>
        {
            int index = table.RowCount++;
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(height)));
            control.Dock = DockStyle.Fill;
            table.Controls.Add(control, 0, index);
        };
        InitPreferenceControls(row);
        row(Section("Myš  ·  Posun pohledu"), 32);
        navigationEnabled = new CheckBox { Text = "Posun pravým tlačítkem", AutoSize = true, Checked = true };
        row(navigationEnabled, 34);
        panSensitivity = new NumericUpDown { Minimum = 25, Maximum = 300, Increment = 5, Value = 100, TextAlign = HorizontalAlignment.Right, AccessibleName = "Citlivost posunu v procentech" };
        clickTolerance = new NumericUpDown { Minimum = 1, Maximum = 20, Increment = 1, Value = 2, TextAlign = HorizontalAlignment.Right, AccessibleName = "Tolerance kliku v pixelech" };
        row(Strip(new Control[] { Caption("Citlivost (%)", false), panSensitivity }, -70, -30), 34);
        row(Strip(new Control[] { Caption("Tolerance kliku (px)", false), clickTolerance }, -70, -30), 34);
        var instructions = new Label
        {
            Text = "Klik otevře nabídku. Tažení od nastaveného počtu pixelů posouvá pohled.\r\n\r\nShift + pravé tlačítko zachová původní ovládání.",
            ForeColor = secondary,
            Padding = new Padding(Px(4), Px(6), Px(4), 0)
        };
        row(instructions, 112);
        tips.SetToolTip(panSensitivity, "100 % = posun pohledu o skutečný pohyb kurzoru.");
        tips.SetToolTip(clickTolerance, "Vzdálenost od stisku potřebná pro rozlišení tažení od kliku.");
        resetNavigation = Btn("Obnovit výchozí nastavení AV", () =>
        {
            if (navigationController == null) return;
            navigationController.Configure(NavigationSettings.Default());
            SyncNavigation();
            navigationStatus.Text = "Výchozí posun obnoven.";
        });
        row(resetNavigation, 38);
        navigationStatus = new Label { ForeColor = accent, Padding = new Padding(Px(4)) };
        row(navigationStatus, 60);
        row(Section("Zoom · nastavení systému"), 32);
        reverseWheel = new CheckBox { Text = "Obrátit směr zoomu kolečkem", AutoSize = true };
        row(reverseWheel, 36);
        navigationEnabled.CheckedChanged += (o, e) => ApplyNavigationControls();
        panSensitivity.ValueChanged += (o, e) => ApplyNavigationControls();
        clickTolerance.ValueChanged += (o, e) => ApplyNavigationControls();
        reverseWheel.CheckedChanged += (o, e) => ApplyReverseWheel();
        SyncNavigation();
    }
    private void InitPreferenceControls(Action<Control, int> row)
    {
        if (!String.IsNullOrEmpty(AvPreferences.ImportError))
        {
            var error = new Label { Text = "Předvolby se nepodařilo načíst. " + AvPreferences.ImportError, ForeColor = Color.Firebrick };
            row(error, 80);
        }
        row(Section("Výchozí chování"), 32);
        var normalCase = new CheckBox { Text = "Velká písmena ve výchozím stavu", Checked = AvPreferences.DefaultCaps };
        var showSelection = new CheckBox { Text = "Po přidání přejít do Výběru", Checked = AvPreferences.JumpToSelection };
        var autoProfile = new CheckBox { Text = "Nové výkresy podle profilu AV ČSN ISO", Checked = AutoProfileEnabled };
        row(normalCase, 30);
        row(showSelection, 30);
        row(autoProfile, 34);
        tips.SetToolTip(normalCase, "Výchozí velikost písmen pro nové dokumenty bez vlastní volby. Jednotky a značky si zachovávají význam.");
        tips.SetToolTip(showSelection, "Vypni, pokud chceš po přidání zůstat v generátoru a pokračovat dalším předpisem.");
        tips.SetToolTip(autoProfile, "Použije výkresový standard AV při vytvoření nového výkresu.");
        var titleDefaults = new Dictionary<string, Control>();
        Action save = () =>
        {
            var values = new Dictionary<string, string>();
            foreach (var item in titleDefaults) values.Add(item.Key, item.Value.Text);
            AvPreferences.SaveDefaults(normalCase.Checked, showSelection.Checked, values);
            Directory.CreateDirectory(Path.GetDirectoryName(AutoProfilePath));
            File.WriteAllText(AutoProfilePath, autoProfile.Checked ? "1" : "0");
            MessageBox.Show(this, "Výchozí nastavení AV Tools bylo uloženo.", "AV Tools");
        };

        row(Strip(new Control[]{Section("Výchozí hodnoty razítka"),TitleGuide()},-100,31),32);
        var explanation = new Label
        {
            Text = "Doplň údaje, které používáš opakovaně. Platí pro dosud nevyplněné hodnoty razítka. Prázdné pole ponechá bez předvolby.",
            ForeColor = secondary,
            Padding = new Padding(Px(4), Px(4), Px(4), 0)
        };
        row(explanation, 65);
        string[] fields = { "Druh", ToleranceKey, "Vyhotovil", "Schválil", "Projekt", "Polotovar", "Jazyk", "Revize", "Technologie", "Povrch" };
        foreach (string key in fields)
        {
            string label = key == "Druh" ? "Druh dokumentu" : key;
            var input = TitleInput(key);
            input.Text = AvPreferences.TitleDefault(key);
            input.AccessibleName = "Výchozí " + label;
            if(input is TextBox)((TextBox)input).MaxLength=150;
            titleDefaults.Add(key, input);
            row(Strip(new Control[] { Caption(label, false), input }, -42, -58), 31);
        }
        row(Btn("Uložit výchozí nastavení", () =>
        {
            try { save(); }
            catch (Exception exception) { MessageBox.Show(this, exception.Message, "AV Tools"); }
        }, true), 36);

        row(Section("Záloha a přenos nastavení"), 32);
        row(new Label {
            Text = "Jeden soubor přenese předvolby generátoru, razítka, oblíbené sady, palety, barvy, štětec, vazby a nastavení myši.",
            ForeColor = secondary,
            Padding = new Padding(Px(4), Px(4), Px(4), 0)
        }, 76);
        row(Across(Btn("Export…", () => TransferPreferences(true)), Btn("Import…", () => TransferPreferences(false))), 36);
        row(new Label {
            Text = "Importované předvolby se použijí po restartu SOLIDWORKSu. Vlastní dokumenty a jejich obsah zůstávají samostatné.",
            ForeColor = secondary,
            Padding = new Padding(Px(4), Px(4), Px(4), 0)
        }, 62);
    }

    private void TransferPreferences(bool export)
    {
        try
        {
            using (FileDialog dialog = export ? (FileDialog)new SaveFileDialog() : new OpenFileDialog())
            {
                dialog.Filter = "Předvolby AV Tools (*.avsettings)|*.avsettings";
                dialog.DefaultExt = "avsettings";
                dialog.AddExtension = true;
                dialog.RestoreDirectory = true;
                if (export) dialog.FileName = "AV-Tools-nastaveni.avsettings";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (export)
                {
                    bool? wheel = null;
                    if (sw != null) wheel = sw.GetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewReverseWheelZoomDirection);
                    AvPreferences.Export(dialog.FileName, wheel);
                    MessageBox.Show(this, "Předvolby byly exportovány. Můžeš je přenést na jiné PC.", "AV Tools");
                }
                else
                {
                    if (MessageBox.Show(this, "Předvolby z importu při příštím spuštění přepíšou odpovídající uložená nastavení. Pokračovat?",
                        "Import AV Tools", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    AvPreferences.ScheduleImport(dialog.FileName);
                    MessageBox.Show(this, "Předvolby jsou připravené. Ulož rozpracované dokumenty a restartuj SOLIDWORKS.", "AV Tools");
                }
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "AV Tools");
        }
    }
}

