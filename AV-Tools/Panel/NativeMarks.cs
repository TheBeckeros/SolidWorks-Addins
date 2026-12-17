using System;
using System.Globalization;
using System.Text.RegularExpressions;
using SolidWorks.Interop.sldworks;

// SOLIDWORKS API 2026:
// IModelDoc2.IInsertWeldSymbol3, IWeldSymbol.SetText, IWeldSymbol.SetSymmetric,
// IWeldSymbol.SetPeripheral, IWeldSymbol.SetFieldWeld, IWeldSymbol.SetProcess.
// IModelDoc2.IInsertGtol, IGtol.SetFrameSymbols2, IGtol.SetFrameValues2.
// https://help.solidworks.com/2026/english/api/sldworksapi/SolidWorks.Interop.sldworks~SolidWorks.Interop.sldworks.IModelDoc2~IInsertWeldSymbol3.html
// https://help.solidworks.com/2026/english/api/sldworksapi/SolidWorks.Interop.sldworks~SolidWorks.Interop.sldworks.IWeldSymbol~SetText.html
// https://help.solidworks.com/2026/english/api/sldworksapi/SOLIDWORKS.Interop.sldworks~SOLIDWORKS.Interop.sldworks.IGtol~SetFrameSymbols2.html
// https://help.solidworks.com/2026/English/api/sldworksapi/Insert_GTol_Example_CSharp.htm
// The installed language-specific gtol.sym supplies the WELD and IGTOL symbol codes.
// The API inserts a legacy-compatible Gtol (confirmed by GetFrame(1) returning null
// in SW 2026 SP5.2). The native frame therefore accepts the legacy frame setters.
public partial class AVPanel
{
    private static readonly string[] NativeWeldSymbols = {
        "BUTT", "BUSQ", "BUSV", "BUSB", "BUSVBR", "BUSBR", "BUSU", "BUSJ", "BACK", "FILL", "PLUG", "SPOT", "SPOTC", "SEAM", "SEAMC"
    };
    private static readonly string[] NativeGtolSymbols = {
        "STRAIGHT", "FLAT", "CIRC", "CYL", "LPROF", "SPROF", "PARA", "PERP", "ANGULAR", "POSI", "CONC",
        "SYMMETRY", "SRUN", "TRUN"
    };

    // ISO system A: the continuous reference line is above the dashed line.
    // The upper mark is therefore the arrow side. Equal marks on both sides
    // use the symmetric representation; the user determines actual joint details.
    public static Annotation InsertNativeWeld(ModelDoc2 d, Sheet h, string symbol, string side,
        string size, string length, bool allAround, bool field, bool stagger, string process, double x, double y)
    {
        if (Array.IndexOf(NativeWeldSymbols, symbol) < 0)
            throw new ArgumentException("Neplatný typ svarové značky ISO.");
        if (side != "arrow" && side != "other" && side != "both")
            throw new ArgumentException("Vyberte stranu šipky, protilehlou stranu nebo obě strany.");
        size = NativeMarkText(size);
        length = NativeMarkText(length);
        process = NativeMarkText(process);
        if (symbol == "FILL" && !Regex.IsMatch(size, @"^[az][ ]*[0-9]+(?:[.,][0-9]+)?$"))
            throw new ArgumentException("U koutového svaru určete a nebo z a kladný rozměr, např. a3.");
        if (size.Length != 0)
        {
            decimal magnitude;
            if (!Regex.IsMatch(size, @"^[azs]?[ ]*[0-9]+(?:[.,][0-9]+)?$") ||
                !TryNativeMarkNumber(size.TrimStart('a', 'z', 's').Trim(), out magnitude) || magnitude <= 0m)
                throw new ArgumentException("Příčný rozměr svaru musí být kladná číselná hodnota.");
        }
        if (length.Length != 0 && !NativeWeldLengthValid(length))
            throw new ArgumentException("Délku zadejte kladnou hodnotou nebo počtem, délkou a mezerou, např. 3x20(15).");
        if (stagger && (side != "both" || !Regex.IsMatch(length, @"[xX×]")))
            throw new ArgumentException("Střídavý svar vyžaduje obě strany a přerušované úseky s mezerami.");

        NativeMarkSheet(d, h, x, y);
        SelectionMgr selection = d.SelectionManager as SelectionMgr;
        int count = selection == null ? 0 : selection.GetSelectedObjectCount2(-1);
        // IInsertWeldSymbol3 returns null without a selected drawing edge in SW 2026.
        if (count != 1 || selection.GetSelectedObjectType3(1,-1) != 1 ||
            selection.GetSelectedObjectsDrawingView2(1,-1) == null)
            throw new InvalidOperationException("Nejprve vyberte jednu hranu skutečného spoje v pohledu výkresu.");

        WeldSymbol weld = null;
        Annotation annotation = null;
        try
        {
            weld = d.IInsertWeldSymbol3();
            if (weld == null)
                throw new InvalidOperationException("SOLIDWORKS nevytvořil svarovou značku na vybrané hraně.");
            annotation = weld.IGetAnnotation();
            if (annotation == null)
                throw new InvalidOperationException("Svařovací značka nemá rozhraní anotace.");

            string weldCode = "<WELD-" + symbol + ">";
            bool upper = side != "other", lower = side != "arrow";
            // swWeldSymmetric=1, swWeldDashedLineOnBottom=3, swWeldContourNone=1.
            int symmetry = side == "both" && !stagger ? 1 : 3;
            if (!weld.SetSymmetric(symmetry) || !weld.SetStagger(stagger))
                throw new InvalidOperationException("SOLIDWORKS nepřijal uspořádání svarové značky.");
            if (!weld.SetText(true, upper ? size : "", upper ? weldCode : "", upper ? length : "", "", 1) ||
                !weld.SetText(false, lower ? size : "", lower ? weldCode : "", lower ? length : "", "", 1))
                throw new InvalidOperationException("SOLIDWORKS nepřijal rozměry nebo typ svarové značky.");

            // swFieldWeldUp=2, swFieldWeldNone=1.
            if (!weld.SetPeripheral(allAround) || !weld.SetFieldWeld(field ? 2 : 1) ||
                !weld.SetProcess(process.Length > 0, process, false))
                throw new InvalidOperationException("SOLIDWORKS nepřijal doplňující údaje svaru.");
            if (weld.GetText(upper ? 2 : 6) != weldCode ||
                weld.GetText(upper ? 1 : 5) != size ||
                weld.GetText(upper ? 3 : 7) != length)
                throw new InvalidOperationException("Zadaná data neodpovídají údajům ve vytvořené svarové značce.");

            CompleteNativeMark(annotation, "AVTOOLS_Weld_", x, y);
            if (!weld.IsAttached())
                throw new InvalidOperationException("Svarová značka nebyla připojena k vybrané hraně.");
            return annotation;
        }
        catch
        {
            RemoveFailedNativeMark(d, annotation);
            throw;
        }
        finally
        {
            d.ClearSelection2(true);
            d.GraphicsRedraw2();
        }
    }

    public static Annotation InsertNativeGtol(ModelDoc2 d, Sheet h, string symbol, string tolerance,
        bool diameter, string modifier, string datum1, string datum2, string datum3, double x, double y)
    {
        if (Array.IndexOf(NativeGtolSymbols, symbol) < 0)
            throw new ArgumentException("Neplatný typ geometrické tolerance ISO.");
        tolerance = NativeMarkText(tolerance);
        modifier = NativeMarkText(modifier);
        datum1 = NativeMarkText(datum1);
        datum2 = NativeMarkText(datum2);
        datum3 = NativeMarkText(datum3);
        if (modifier != "" && modifier != "M" && modifier != "L")
            throw new ArgumentException("Modifikátor materiálu musí být M, L nebo bez modifikátoru.");
        decimal number;
        if (!TryNativeMarkNumber(tolerance, out number) || number < 0m ||
            (number == 0m && modifier == ""))
            throw new ArgumentException("Geometrická tolerance musí být kladná, nula vyžaduje odpovídající materiálovou podmínku.");
        if ((datum1 == "" && (datum2 != "" || datum3 != "")) || (datum2 == "" && datum3 != ""))
            throw new ArgumentException("Základny předepisujte souvisle od první po třetí.");
        foreach (string datum in new[] { datum1, datum2, datum3 })
            if (datum.Length > 0 && !Regex.IsMatch(datum, @"^[A-Z]{1,2}(?:-[A-Z]{1,2})*$"))
                throw new ArgumentException("Použijte označení základen velkými písmeny, např. A nebo A-B.");
        if (Array.IndexOf(new[] { "STRAIGHT","FLAT","CIRC","CYL" },symbol) >= 0 && datum1 != "")
            throw new ArgumentException("Samostatná tolerance tvaru nemá odkaz na základnu.");
        if (Array.IndexOf(new[] { "PARA","PERP","ANGULAR","CONC","SYMMETRY","SRUN","TRUN" },symbol) >= 0 && datum1 == "")
            throw new ArgumentException("Vybraná geometrická tolerance vyžaduje základnu.");
        if (diameter && Array.IndexOf(new[] { "FLAT","CIRC","CYL","LPROF","SPROF","SYMMETRY","SRUN","TRUN" },symbol) >= 0)
            throw new ArgumentException("U zvoleného typu tolerance nelze předepsat válcové toleranční pole symbolem průměru.");
        if (modifier != "" && Array.IndexOf(new[] { "CIRC","CYL","LPROF","SPROF","SRUN","TRUN" },symbol) >= 0)
            throw new ArgumentException("Tato geometrická tolerance nepřipouští modifikátor maxima nebo minima materiálu.");

        DrawingDoc drawing = NativeMarkSheet(d, h, x, y);
        SelectionMgr selection = d.SelectionManager as SelectionMgr;
        int count = selection == null ? 0 : selection.GetSelectedObjectCount2(-1);
        if (count > 1)
            throw new InvalidOperationException("Vyberte právě jeden prvek pro připojení tolerančního rámečku.");
        if (count == 1 && selection.GetSelectedObjectsDrawingView2(1, -1) == null)
            throw new InvalidOperationException("Vyberte skutečný prvek v pohledu výkresu nebo zrušte výběr pro rámeček bez odkazové čáry.");
        if (count == 0)
        {
            drawing.EditSheet();
            drawing.ActivateView("");
        }

        Annotation annotation = null;
        try
        {
            Gtol gtol = d.IInsertGtol();
            if (gtol == null) throw new InvalidOperationException("SOLIDWORKS nevytvořil toleranční rámeček.");
            annotation = gtol.IGetAnnotation();
            if (annotation == null) throw new InvalidOperationException("Toleranční rámeček nemá rozhraní anotace.");

            string symbolCode = "<IGTOL-" + symbol + ">";
            string materialCode = modifier == "M" ? "<MOD-MMC>" : modifier == "L" ? "<MOD-LMC>" : "";
            gtol.SetFrameSymbols2(1, symbolCode, diameter, materialCode, false,"","","","");
            if (!gtol.SetFrameValues2(1, tolerance.Replace('.', ','), "", datum1, datum2, datum3))
                throw new InvalidOperationException("SOLIDWORKS nepřijal text tolerančního rámečku.");

            string[] symbols = gtol.GetFrameSymbols2(1) as string[];
            string[] values = gtol.GetFrameValues(1) as string[];
            var diameters = gtol.GetFrameDiameterSymbols(1) as bool[];
            if (symbols == null || symbols.Length < 2 || symbols[0] != symbolCode ||
                symbols[1] != materialCode || values == null || values.Length < 5 ||
                values[0] != tolerance.Replace('.', ',') || values[2] != datum1 ||
                values[3] != datum2 || values[4] != datum3 ||
                diameters == null || diameters.Length < 1 || diameters[0] != diameter)
                throw new InvalidOperationException("SOLIDWORKS nepřijal zadaný symbol nebo všechny údaje rámečku.");

            CompleteNativeMark(annotation, "AVTOOLS_Gtol_", x, y);
            if (count == 1 && annotation.GetAttachedEntityCount3() == 0)
                throw new InvalidOperationException("Toleranční rámeček se nepodařilo připojit k vybranému prvku.");
            return annotation;
        }
        catch
        {
            RemoveFailedNativeMark(d, annotation);
            throw;
        }
        finally
        {
            d.ClearSelection2(true);
            d.GraphicsRedraw2();
        }
    }

    private static string NativeMarkText(string value)
    {
        value = (value ?? "").Trim();
        if (Regex.IsMatch(value, @"[\p{Cc}<>]"))
            throw new ArgumentException("Použijte jednořádkový text bez řídicích znaků a značek makra.");
        return value;
    }

    private static bool TryNativeMarkNumber(string text, out decimal value)
    {
        value = 0m;
        return Regex.IsMatch(text, @"^[0-9]+(?:[.,][0-9]+)?$") &&
            decimal.TryParse(text.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
    }

    internal static bool NativeWeldLengthValid(string length)
    {
        decimal value;
        if (TryNativeMarkNumber(length, out value)) return value > 0m;
        var match = Regex.Match(length, @"^([1-9][0-9]*)\s*[xX×]\s*([0-9]+(?:[.,][0-9]+)?)\s*\(([0-9]+(?:[.,][0-9]+)?)\)$");
        decimal segment, gap;
        return match.Success && TryNativeMarkNumber(match.Groups[2].Value, out segment) && segment > 0m &&
            TryNativeMarkNumber(match.Groups[3].Value, out gap) && gap > 0m;
    }

    private static DrawingDoc NativeMarkSheet(ModelDoc2 d, Sheet h, double x, double y)
    {
        var drawing = d as DrawingDoc;
        if (drawing == null || h == null) throw new ArgumentException("Značka vyžaduje aktivní výkresový list.");
        var current = drawing.GetCurrentSheet() as Sheet;
        if (current == null || current.GetName() != h.GetName())
            throw new InvalidOperationException("Nejdřív aktivujte vybraný výkresový list.");
        if (!drawing.GetEditSheet())
            throw new InvalidOperationException("Ukončete úpravu formátu listu.");
        double width = 0, height = 0;
        h.GetSize(ref width, ref height);
        if (!(x > 0 && x < width && y > 0 && y < height))
            throw new ArgumentException("Poloha značky leží mimo list.");
        return drawing;
    }

    private static void CompleteNativeMark(Annotation annotation, string prefix, double x, double y)
    {
        if (!annotation.SetName(prefix + Guid.NewGuid().ToString("N")))
            throw new InvalidOperationException("Značku nelze jednoznačně pojmenovat.");
        if (!annotation.SetPosition2(x,y,0))
            throw new InvalidOperationException("Polohu značky se nepodařilo nastavit.");
    }

    private static void RemoveFailedNativeMark(ModelDoc2 d, Annotation annotation)
    {
        if (annotation == null) return;
        d.ClearSelection2(true);
        if (annotation.Select3(false,null)) d.Extension.DeleteSelection2(0);
        d.ClearSelection2(true);
    }
}
