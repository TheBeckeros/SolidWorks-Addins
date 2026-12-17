using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

public partial class AVPanel
{
    internal static string AuditDocument(ModelDoc2 document)
    {
        if (document == null || ((IModelDoc2)document).GetType() != (int)swDocumentTypes_e.swDocDRAWING)
            return "Otevři výkres, který chceš zkontrolovat.";

        return AuditDrawingSheet(document, ((DrawingDoc)document).IGetCurrentSheet(), true);
    }

    private static string AuditDrawingSheet(ModelDoc2 document, Sheet sheet, bool countTables)
    {
        var report = new StringBuilder();
        var findings = new List<string>();
        var extension = document.Extension;
        var czech = CultureInfo.GetCultureInfo("cs-CZ");
        const int noOption = (int)swUserPreferenceOption_e.swDetailingNoOptionSpecified;

        report.AppendLine(document.GetTitle());
        var drafting = (swDetailingStandard_e)extension.GetUserPreferenceInteger(
            (int)swUserPreferenceIntegerValue_e.swDetailingDimensionStandard, noOption);
        var draftingName = extension.GetUserPreferenceString(
            (int)swUserPreferenceStringValue_e.swDetailingDimensionStandardName, noOption);
        var surfaceSetting = (swDetailingSFSymbolStandard_e)extension.GetUserPreferenceInteger(
            (int)swUserPreferenceIntegerValue_e.swDetailingSFSymbolStandard, noOption);
        string surfaceName;
        switch (surfaceSetting)
        {
            case swDetailingSFSymbolStandard_e.swDetailingSFSymbolStandard_21920_1:
                surfaceName = "ISO 21920-1";
                break;
            case swDetailingSFSymbolStandard_e.swDetailingSFSymbolStandard_1302_1992:
                surfaceName = "ISO 1302:1992";
                break;
            case swDetailingSFSymbolStandard_e.swDetailingSFSymbolStandard_1302_2002:
                surfaceName = "ISO 1302:2002";
                break;
            default:
                surfaceName = "neznámé nastavení (" + ((int)surfaceSetting).ToString(czech) + ")";
                break;
        }

        report.AppendLine("Výkresový standard   " + (String.IsNullOrWhiteSpace(draftingName)
            ? drafting.ToString().Replace("swDetailingStandard", "") : draftingName));
        report.AppendLine("Značky textury povrchu   " + surfaceName);
        if (drafting != swDetailingStandard_e.swDetailingStandardISO)
            findings.Add("Pro nový český výkres ověř profil ISO a pravidla zakázky.");
        if (surfaceSetting != swDetailingSFSymbolStandard_e.swDetailingSFSymbolStandard_21920_1)
            findings.Add("Pro nový výkres ověř použití ČSN EN ISO 21920-1. U staršího výkresu rozhoduje smluvené vydání.");

        var length = (swLengthUnit_e)extension.GetUserPreferenceInteger(
            (int)swUserPreferenceIntegerValue_e.swUnitsLinear, noOption);
        var angle = (swAngleUnit_e)extension.GetUserPreferenceInteger(
            (int)swUserPreferenceIntegerValue_e.swUnitsAngular, noOption);
        var unit = document.IGetUserUnit((int)swUserUnitsType_e.swLengthUnit);
        report.AppendLine("Délky / úhly   " + (length == swLengthUnit_e.swMM ? "mm" : length.ToString())
            + " / " + (angle == swAngleUnit_e.swDEGREES ? "°" : angle.ToString()));
        if (unit != null)
        {
            string separator = unit.SeparatorCharacter;
            report.AppendLine("Desetinný oddělovač délky   " + (String.IsNullOrEmpty(separator) ? "nezjištěn" : separator));
            if (separator == ".")
                findings.Add("České desetinné zápisy obvykle používají čárku. Ověř požadovaný jazyk výkresu.");
        }
        if (length != swLengthUnit_e.swMM)
            findings.Add("Zkontroluj deklarované jednotky výkresu a jednotky hodnot ve formulářích AV.");

        var dimensions = extension.GetUserPreferenceInteger(
            (int)swUserPreferenceIntegerValue_e.swDetailingLinearDimPrecision, noOption);
        var tolerance = extension.GetUserPreferenceInteger(
            (int)swUserPreferenceIntegerValue_e.swDetailingLinearTolPrecision, noOption);
        report.AppendLine("Desetinná místa kót / tolerancí   " + DisplayPrecision(dimensions) + " / " + DisplayPrecision(tolerance));
        var font = extension.GetUserPreferenceTextFormat(
            (int)swUserPreferenceTextFormat_e.swDetailingDimensionTextFormat, noOption);
        if (font != null)
            report.AppendLine("Písmo kót   " + font.TypeFaceName + ", " + (font.CharHeight * 1000).ToString("0.##", czech) + " mm");

        if (sheet != null)
        {
            var props = sheet.GetProperties2() as double[];
            if (props != null && props.Length == 8)
            {
                double width = props[5] * 1000;
                double height = props[6] * 1000;
                var format = DetectSheetFormat(width, height);
                bool firstAngle = props[4] != 0;
                report.AppendLine("List   " + sheet.GetName() + " • " + format + " • "
                    + width.ToString("0.#", czech) + " × " + height.ToString("0.#", czech) + " mm");
                report.AppendLine("Měřítko listu   " + props[2].ToString("0.###", czech) + ":" + props[3].ToString("0.###", czech)
                    + " • " + (firstAngle ? "promítání v 1. kvadrantu" : "promítání ve 3. kvadrantu"));
                if (!firstAngle)
                    findings.Add("Ověř shodu metody promítání se značkou v razítku a s požadavkem zakázky.");
                if (format == "vlastní formát")
                    findings.Add("Vlastní rozměr listu ověř proti požadavkům projektu.");
            }
            if (countTables)
            {
                int tables = 0;
                int boms = 0;
                var drawing = (DrawingDoc)document;
                for (View view = drawing.IGetFirstView(); view != null; view = view.IGetNextView())
                {
                    var items = view.GetTableAnnotations() as object[];
                    if (items == null)
                        continue;
                    foreach (var item in items)
                    {
                        var table = item as TableAnnotation;
                        if (table == null)
                            continue;
                        tables++;
                        if (table.Type == (int)swTableAnnotationType_e.swTableAnnotation_BillOfMaterials)
                            boms++;
                    }
                }
                report.AppendLine("Tabulky na listu   " + tables + " • kusovníky   " + boms);
            }
        }

        var prescription = Find(document);
        if (IsModernTitle(sheet))
        {
            string titleTolerance = read(document.Extension.get_CustomPropertyManager(""),ToleranceKey);
            if (!ValidToleranceClass(titleTolerance))
                findings.Add("Označení třídy ISO 2768:2026 v razítku ověř podle smluveného vydání normy.");
            var norm = ToleranceStandard(titleTolerance);
            if (prescription != null && norm != "" && ToleranceNotesContain(prescription.GetText(),norm))
                findings.Add("Všeobecná rozměrová tolerance je uvedená v razítku i v předpisu. Ověř rozsah a odstraň duplicitu.");
        }
        if (prescription != null)
        {
            string text = prescription.GetText();
            if (!ValidToleranceClass(text))
                findings.Add("Třída ISO 2768:2026 se liší od příkladů v dostupných podkladech. Ověř její označení podle úplné normy, smluveného vydání a rozsahu.");
            if (System.Text.RegularExpressions.Regex.IsMatch(text, @"elox", System.Text.RegularExpressions.RegexOptions.IgnoreCase) &&
                System.Text.RegularExpressions.Regex.IsMatch(text, @"\bS[0-9]{3}[A-Z]", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                findings.Add("Předpis kombinuje eloxování a označení oceli. Ověř materiál, povlak a platnost pro jednotlivé díly.");
        }
        report.AppendLine();
        report.AppendLine(findings.Count == 0 ? "V základních nastaveních nebyl nalezen nesoulad s profilem AV." : "Ke kontrole");
        foreach (var finding in findings)
            report.AppendLine("• " + finding);
        report.Append("Ručně ověř úplnost kót a tolerancí, vhodnost značek, razítko a geometrické vazby.");
        return report.ToString();
    }

    private static string DisplayPrecision(int precision)
    {
        switch ((swDimensionPrecisionSettings_e)precision)
        {
            case swDimensionPrecisionSettings_e.swTolerancePrecisionFollowsNominal:
                return "podle nominální kóty";
            case swDimensionPrecisionSettings_e.swPrecisionFollowsDocumentSetting:
                return "podle dokumentu";
            case swDimensionPrecisionSettings_e.swDoNotChangePrecisionSetting:
                return "beze změny";
            default:
                return precision >= 0 ? precision.ToString(CultureInfo.InvariantCulture) : "nezjištěno";
        }
    }

    internal static string DetectSheetFormat(double width, double height)
    {
        var formats = new[,] { { 841, 1189 }, { 594, 841 }, { 420, 594 }, { 297, 420 }, { 210, 297 } };
        double shortSide = Math.Min(width, height);
        double longSide = Math.Max(width, height);
        for (int i = 0; i < formats.GetLength(0); i++)
        {
            if (Math.Abs(formats[i, 0] - shortSide) <= 0.6 && Math.Abs(formats[i, 1] - longSide) <= 0.6)
                return "A" + i;
        }
        return "vlastní formát";
    }
}
