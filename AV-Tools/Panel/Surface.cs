using System;
using System.Globalization;
using System.Text.RegularExpressions;
using SolidWorks.Interop.sldworks;
using SurfaceNote = SolidWorks.Interop.sldworks.Note;
using SurfaceView = SolidWorks.Interop.sldworks.View;

public partial class AVPanel
{
    private const string SurfaceMark = "AVTOOLS_Surface_";
    private const string SurfaceLeft = "AVTOOLS_SurfaceLeft_";
    private const string SurfaceRight = "AVTOOLS_SurfaceRight_";

    // SOLIDWORKS API values. Keep swconst out of the add-in's runtime dependencies.
    private const int SurfaceBasic = 0; // swSFBasic
    private const int SurfaceNoLeader = 0; // swNO_LEADER
    private const int SurfaceNoLay = 0; // swSFNone
    private const int SurfaceNoArrow = 10; // swNO_ARROWHEAD
    private const int SurfaceTexture1 = 8; // swSFSymbolRoughnessValue1
    private const int SurfaceMaxRoughness = 5; // swSFSymbolMaximumRoughness

    private static void SetSurfaceProcess(SFSymbol symbol,int type){
        if(symbol.GetSymbol()!=type)symbol.SetSymbol(type,0,false);
        Require(symbol.GetSymbol()==type,"SOLIDWORKS odmítl zvolený způsob výroby.");
    }
    private static void PutMainSurface(ModelDoc2 d, Sheet h, int process, string parameter, string value, bool brackets, double x, double y)
    {
        if (parameter != "Ra" && parameter != "Rz")
            throw new ArgumentException("Parametr drsnosti musí být Ra nebo Rz.", "parameter");
        value = (value ?? "").Trim();
        decimal roughness;
        if (!Regex.IsMatch(value, @"^[0-9]+(?:[.,][0-9]+)?$") ||
            !decimal.TryParse(value.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out roughness) || roughness <= 0m)
            throw new ArgumentException("Drsnost musí být kladná číselná hodnota v µm.", "value");

        SurfaceView view = SurfaceSheetView(d, h, true);
        double width = 0, height = 0;
        h.GetSize(ref width, ref height);
        if (!(x > 0 && x < width && y > 0 && y < height))
            throw new ArgumentException("Poloha značky drsnosti leží mimo list.");

        Annotation ann = FindSurfaceAnnotation(view, SurfaceMark);
        SFSymbol symbol = ann == null ? null : ann.GetSpecificAnnotation() as SFSymbol;
        if (ann != null && symbol == null)
            throw new InvalidOperationException("Identifikátor značky AV Tools je obsazen jiným typem objektu.");
        bool created = symbol == null;
        string old = created ? null : GetSurfaceTexture(symbol);
        double[] oldPosition = created ? null : ann.GetPosition() as double[];
        try
        {
            if (created)
            {
                d.ClearSelection2(true);
                symbol = d.Extension.InsertSurfaceFinishSymbol3(process, SurfaceNoLeader, x, y, 0,
                    SurfaceNoLay, SurfaceNoArrow, "", "", "", "", "", "", "");
                if (symbol == null) throw new InvalidOperationException("SOLIDWORKS nevytvořil značku drsnosti.");
                ann = symbol.IGetAnnotation();
                if (ann == null || !ann.SetName(SurfaceMark + Guid.NewGuid().ToString("N")))
                    throw new InvalidOperationException("Značku drsnosti nelze jednoznačně označit.");
            }
            SetSurfaceProcess(symbol,process);
            SetSurfaceTexture(symbol, parameter + " " + value.Replace('.', ','));
            if (!ann.SetPosition2(x, y, 0))
                throw new InvalidOperationException("Polohu značky drsnosti se nepodařilo nastavit.");
            d.GraphicsRedraw2();

            if (brackets)
            {
                double left = double.PositiveInfinity, right = double.NegativeInfinity;
                double bottom = double.PositiveInfinity, top = double.NegativeInfinity;
                double lowerVertexX = 0;
                for (int i = 0; i < symbol.GetLineCount(); i++)
                {
                    var line = symbol.GetLineAtIndex(i) as double[];
                    if (line == null || line.Length < 7) continue;
                    left = Math.Min(left, Math.Min(line[1], line[4]));
                    right = Math.Max(right, Math.Max(line[1], line[4]));
                    if (line[2] < bottom) { bottom = line[2]; lowerVertexX = line[1]; }
                    if (line[5] < bottom) { bottom = line[5]; lowerVertexX = line[4]; }
                    top = Math.Max(top, Math.Max(line[2], line[5]));
                }
                // The symbol's lines are in display coordinates. Convert their offsets from
                // the lower vertex to sheet coordinates by anchoring that vertex at (x, y).
                double glyphWidth = right - left;
                double glyphHeight = top - bottom;
                double leftOffset = left - lowerVertexX;
                if (!(glyphWidth > 0 && glyphWidth < 0.12))
                {
                    glyphWidth = 0.015;
                    leftOffset = -0.002;
                }
                if (!(glyphHeight > 0 && glyphHeight < 0.04)) glyphHeight = 0.007;
                double size = glyphHeight + 0.001;
                double topOfBracket = y + glyphHeight + 0.0005;
                double rightOffset = leftOffset + glyphWidth;
                // In some drawing standards the line API omits the extension below the text.
                // The text objects have their own start coordinates relative to the symbol.
                for (int i = 0; i < symbol.GetTextCount(); i++)
                {
                    string caption = symbol.GetTextAtIndex(i);
                    var position = symbol.GetTextPositionAtIndex(i) as double[];
                    double textHeight = symbol.GetTextHeightAtIndex(i);
                    if (string.IsNullOrEmpty(caption) || position == null || position.Length < 2) continue;
                    double start = position[0] - lowerVertexX;
                    if (!(Math.Abs(start) < 0.12 && textHeight > 0.0001 && textHeight < 0.04)) continue;
                    rightOffset = Math.Max(rightOffset, start + caption.Length * textHeight * 0.65);
                }
                // Use a conservative width when SOLIDWORKS has not populated its display cache.
                rightOffset = Math.Max(rightOffset, 0.004 + (parameter.Length + 1 + value.Length) * glyphHeight * 0.28);
                PutSurfaceBracket(d, view, SurfaceLeft, "(", x + leftOffset - size * 0.64, topOfBracket, size);
                PutSurfaceBracket(d, view, SurfaceRight, ")", x + rightOffset + size * 0.12, topOfBracket, size);
            }
            else
            {
                RemoveSurfaceAnnotation(d, FindSurfaceAnnotation(view, SurfaceLeft));
                RemoveSurfaceAnnotation(d, FindSurfaceAnnotation(view, SurfaceRight));
            }
        }
        catch
        {
            if (created)
            {
                RemoveSurfaceAnnotation(d, FindSurfaceAnnotation(view, SurfaceLeft));
                RemoveSurfaceAnnotation(d, FindSurfaceAnnotation(view, SurfaceRight));
                RemoveSurfaceAnnotation(d, ann);
            }
            else
            {
                SetSurfaceTexture(symbol, old);
                if (oldPosition != null && oldPosition.Length >= 3)
                    ann.SetPosition2(oldPosition[0], oldPosition[1], oldPosition[2]);
            }
            throw;
        }
        finally
        {
            d.ClearSelection2(true);
            d.GraphicsRedraw2();
        }
    }

    public static void DeleteSurface(ModelDoc2 d, Sheet h)
    {
        SurfaceView view = SurfaceSheetView(d, h, true);
        DeleteFinishBlock(d,FinishBlock(view));
        foreach(var a in new System.Collections.Generic.List<Annotation>(ManagedFinish(view)))RemoveSurfaceAnnotation(d,a);
        d.GraphicsRedraw2();
    }

    public static string[] ReadSurface(ModelDoc2 d, Sheet h)
    {
        SurfaceView view = SurfaceSheetView(d, h, false);
        Annotation ann = FindSurfaceAnnotation(view, SurfaceMark);
        var block=FinishBlock(view);
        Require(block==null||ann==null,"Na listu je současně blok i starší značka AV.");
        if(block!=null)return ReadFinishBlock(block);
        var symbol = ann == null ? null : ann.GetSpecificAnnotation() as SFSymbol;
        if (symbol == null) return null;
        var match = Regex.Match(GetSurfaceTexture(symbol), @"^(Ra|Rz)\s+(.+)$");
        if (!match.Success) return null;
        bool brackets = FindSurfaceAnnotation(view, SurfaceLeft) != null &&
                        FindSurfaceAnnotation(view, SurfaceRight) != null;
        return ReadFinishExtras(view,new[] { match.Groups[1].Value, match.Groups[2].Value.Replace('.',','), FinishCode(brackets ? "1" : "0",symbol.GetSymbol().ToString()) });
    }

    private static SurfaceView SurfaceSheetView(ModelDoc2 d, Sheet h, bool edit)
    {
        var drawing = d as DrawingDoc;
        if (drawing == null || h == null) throw new ArgumentException("Drsnost vyžaduje list výkresu.");
        Sheet current = drawing.GetCurrentSheet() as Sheet;
        if (current == null || current.GetName() != h.GetName())
            throw new InvalidOperationException("Nejdřív aktivujte vybraný list výkresu.");
        if (edit)
        {
            drawing.EditSheet();
            drawing.ActivateView("");
            d.ClearSelection2(true);
        }
        SurfaceView view = drawing.IGetFirstView();
        if (view == null) throw new InvalidOperationException("Aktivní list výkresu není dostupný.");
        return view;
    }

    private static Annotation FindSurfaceAnnotation(SurfaceView view, string prefix)
    {
        for (Annotation a = view.GetFirstAnnotation3(); a != null; a = a.GetNext3())
            if ((a.GetName() ?? "").StartsWith(prefix, StringComparison.Ordinal)) return a;
        return null;
    }

    private static string GetSurfaceTexture(SFSymbol symbol)
    {
        string texture = symbol.GetText(SurfaceTexture1);
        return !string.IsNullOrEmpty(texture) ? texture : symbol.GetText(SurfaceMaxRoughness) ?? "";
    }

    private static void SetSurfaceTexture(SFSymbol symbol, string text)
    {
        if (symbol.SetText(SurfaceTexture1, text) && symbol.GetText(SurfaceTexture1) == text) return;
        if (!symbol.SetText(SurfaceMaxRoughness, text) || symbol.GetText(SurfaceMaxRoughness) != text)
            throw new InvalidOperationException("SOLIDWORKS nepřijal text drsnosti pro normu výkresu.");
    }

    private static void PutSurfaceBracket(ModelDoc2 d, SurfaceView view, string prefix, string text,
                                          double x, double y, double height)
    {
        Annotation ann = FindSurfaceAnnotation(view, prefix);
        SurfaceNote note;
        if (ann == null)
        {
            d.ClearSelection2(true);
            note = d.IInsertNote(text);
            if (note == null) throw new InvalidOperationException("SOLIDWORKS nevytvořil závorku drsnosti.");
            ann = note.IGetAnnotation();
            if (ann == null || !ann.SetName(prefix + Guid.NewGuid().ToString("N")))
            {
                RemoveSurfaceAnnotation(d, ann);
                throw new InvalidOperationException("Závorku drsnosti nelze jednoznačně označit.");
            }
        }
        else
        {
            note = ann.GetSpecificAnnotation() as SurfaceNote;
            if (note == null)
                throw new InvalidOperationException("Identifikátor závorky je obsazen jiným typem objektu.");
            if (note.GetText() != text && !note.SetText(text))
                throw new InvalidOperationException("Závorku drsnosti nelze aktualizovat.");
        }
        TextFormat format = ann.IGetTextFormat(0);
        if (format != null)
        {
            format.TypeFaceName = "Segoe UI Light";
            format.Bold = false;
            format.CharHeight = height;
            ann.ISetTextFormat(0, false, format);
        }
        if (!ann.SetPosition2(x, y, 0))
            throw new InvalidOperationException("Polohu závorky se nepodařilo nastavit.");
    }

    private static void RemoveSurfaceAnnotation(ModelDoc2 d, Annotation ann)
    {
        if (ann == null) return;
        d.ClearSelection2(true);
        bool removed = ann.Select3(false, null) && d.Extension.DeleteSelection2(0);
        d.ClearSelection2(true);
        if (!removed) throw new InvalidOperationException("Prvek značky drsnosti AV Tools se nepodařilo odstranit.");
    }
}


