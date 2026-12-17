using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using SolidWorks.Interop.sldworks;
using EdgeNote = SolidWorks.Interop.sldworks.Note;
using EdgeView = SolidWorks.Interop.sldworks.View;

public partial class AVPanel
{
    private const string EdgeMarkPrefix = "AVTOOLS_Edge_";
    private const string EdgeGeneralReference = "AVTOOLS_EdgeRef_";
    private const string EdgeGeneralPrefix = "AVTOOLS_Edge_General_";
    private const string EdgeBlockPrefix = "AVTOOLS_EdgeBlock_";

    public static string ValidateEdgeMark(string sign, string amount)
    {
        if (sign != "+" && sign != "-" && sign != "−" && sign != "±")
            return "Vyber znaménko: + přesah, – úbytek nebo ± obojí.";
        decimal limit;
        if (!Regex.IsMatch((amount ?? "").Trim(), @"^[0-9]{1,4}(?:[.,][0-9]{1,5})?$") ||
            !decimal.TryParse(amount.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out limit) || limit <= 0m)
            return "Zadej kladnou velikost mezní odchylky v mm.";
        return null;
    }

    /// <summary>
    /// Inserts an editable SW sketch block for a general indication (returns null),
    /// or an associative SW note for an individual projected edge or vertex.
    /// x and y denote the upper-left corner of the free space, in sheet metres.
    /// </summary>
    public static Annotation InsertEdgeMark(ModelDoc2 d, Sheet h, string sign, string amount, bool local,
        double x, double y)
    {
        string error = ValidateEdgeMark(sign, amount);
        if (error != null) throw new ArgumentException(error);
        var drawing = d as DrawingDoc;
        if (drawing == null || h == null || drawing.IGetCurrentSheet().GetName() != h.GetName())
            throw new InvalidOperationException("Nejprve aktivuj správný výkres a list.");

        // ISO 13715 uses a single limit next to its sign.
        string number = (sign == "-" ? "−" : sign) + amount.Trim().Replace('.', ',');
        // Use the drawing's surface texture lettering to keep manufacturing
        // indications at a consistent reading size on the printed sheet.
        TextFormat figureFormat = d.Extension.GetUserPreferenceTextFormat(5, 0);
        double height = figureFormat == null ? .0025 : figureFormat.CharHeight;
        if (height < .0015 || height > .01) height = .0025;
        if (!local)
        {
            InsertGeneralEdgeBlock(d, drawing, h, number, x, y, height);
            return null;
        }

        var selection = (SelectionMgr)d.SelectionManager;
        if (selection.GetSelectedObjectCount2(-1) != 1)
            throw new InvalidOperationException("Vyber na výkresu jednu hranu nebo vrchol.");
        int type = selection.GetSelectedObjectType3(1, -1);
        EdgeView selectedView = selection.GetSelectedObjectsDrawingView2(1, -1);
        if ((type != 1 && type != 3 && type != 51) || selectedView == null || selectedView == drawing.IGetFirstView())
            throw new InvalidOperationException("Vyber skutečnou hranu nebo vrchol ve výkresovém pohledu.");
        double sheetW = 0, sheetH = 0;
        h.GetSize(ref sheetW, ref sheetH);
        if (x < .006 || x + (number.Length + 2) * height >= sheetW - .006 || y > sheetH - .006 || y < .010)
            throw new InvalidOperationException("Pro značku hran není dost místa na listu.");

        Annotation mark = null;
        try
        {
            // The dividing-line glyph has its end above the underline. Unlike the
            // box-drawing upright, it does not cross the lower reference line.
            var note = d.IInsertNote("∣" + number);
            if (note == null) throw new InvalidOperationException("SOLIDWORKS nevytvořil značku hran.");
            mark = note.IGetAnnotation();
            if (mark == null || !mark.SetName(EdgeMarkPrefix + Guid.NewGuid().ToString("N")))
                throw new InvalidOperationException("Značku hran nelze pojmenovat.");
            ApplyEdgeFont(mark, height, true);
            if (!mark.SetPosition2(x, y, 0))
                throw new InvalidOperationException("Značku hran nelze umístit.");
            // Native underlined leader creates the second reference line and arrow.
            int status = mark.SetLeader3(3, 1, false, false, false, false);
            if (status != 0 || mark.GetLeaderCount() != 1 || mark.GetAttachedEntityCount3() == 0)
                throw new InvalidOperationException("SOLIDWORKS nevytvořil připojenou odkazovou čáru značky.");
            mark.SetArrowHeadStyleAtIndex(0, 1);
            d.ClearSelection2(true);
            d.GraphicsRedraw2();
            return mark;
        }
        catch
        {
            RemoveEdgeAnnotation(d, mark);
            throw;
        }
    }

    private static void InsertGeneralEdgeBlock(ModelDoc2 document, DrawingDoc drawing, Sheet sheet,
        string number, double x, double y, double height)
    {
        var sheetView = drawing.IGetFirstView();
        if (sheetView == null) throw new InvalidOperationException("Aktivní list nemá pohled listu.");
        var sheetSketch = sheetView.GetSketch();
        if (sheetSketch != null)
        {
            var instances = sheetSketch.GetSketchBlockInstances() as object[];
            if (instances != null)
                foreach (SketchBlockInstance instance in instances)
                    if (EdgeBlockName(instance).StartsWith(EdgeBlockPrefix, StringComparison.Ordinal))
                        throw new InvalidOperationException("Na listu už existuje obecná značka hran AV. Uprav nebo odstraň její blok.");
        }
        // Keep legacy marks intact. Explicit deletion of the previous general symbol
        // is required to avoid contradictory limits.
        var obsoleteReference = new List<Annotation>();
        for (Annotation a = sheetView.GetFirstAnnotation3(); a != null; a = a.GetNext3())
        {
            string name = a.GetName() ?? "";
            if (name.StartsWith(EdgeGeneralPrefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Na listu už existuje obecná značka hran ze starší verze AV. Odstraň ji a vlož nový blok.");
            if (name.StartsWith(EdgeGeneralReference, StringComparison.Ordinal)) obsoleteReference.Add(a);
        }

        double scale = height / .0035;
        double sheetScale = SheetScale(sheet);
        double sheetWidth = 0, sheetHeight = 0;
        sheet.GetSize(ref sheetWidth, ref sheetHeight);
        if (x < .006 || y > sheetHeight - .006 || y - .017 * scale < .006)
            throw new InvalidOperationException("Pro obecnou značku hran není dost místa na listu.");
        var sketchManager = document.SketchManager;
        var entities = new List<SketchSegment>();
        var notes = new List<EdgeNote>();
        SketchBlockDefinition block = null;
        bool oldAddToDB = sketchManager.AddToDB;
        try
        {
            document.ClearSelection2(true);
            if (!drawing.ActivateView("")) throw new InvalidOperationException("List nelze aktivovat.");
            var reference = InsertEdgeBlockNote(document, notes, "ISO 13715", x, y, height);
            double[] referenceExtent = (double[])reference.GetExtent();
            double cornerX = referenceExtent[3] + .0035 * scale;
            var value = InsertEdgeBlockNote(document, notes, number, cornerX + .0016 * scale, y, height);
            double[] extent = (double[])value.GetExtent();

            // The upper reference line touches the vertical stroke. The leader
            // meets the lower reference line. These native sketch lines use the
            // actual note extent to accommodate different values and font sizes.
            double baseY = Math.Min(extent[1], referenceExtent[1]) - .0005 * scale;
            double leaderY = baseY - .0008 * scale;
            double leaderX = cornerX - .001 * scale;
            double endX = Math.Max(extent[3] + .0012 * scale, cornerX + .008 * scale);
            double arrowX = leaderX - .009 * scale;
            double arrowY = leaderY - .009 * scale;
            if (endX + .001 > sheetWidth - .006 || arrowY < .006)
                throw new InvalidOperationException("Pro obecnou značku hran není dost místa na listu.");

            sketchManager.AddToDB = true;
            AddScaledEdgeLine(sketchManager, entities, sheetScale, cornerX, baseY + .005 * scale, cornerX, baseY);
            AddScaledEdgeLine(sketchManager, entities, sheetScale, cornerX, baseY, endX, baseY);
            AddScaledEdgeLine(sketchManager, entities, sheetScale, leaderX, leaderY, endX + .001 * scale, leaderY);
            AddScaledEdgeLine(sketchManager, entities, sheetScale, leaderX, leaderY, arrowX, arrowY);
            // Filled triangular arrow assembled from native vector lines. Spacing
            // smaller than stroke width creates a closed black arrow in PDF export.
            double unit = 1 / Math.Sqrt(2);
            double arrowLength = .0033 * scale;
            double halfWidth = .00085 * scale;
            int sections = Math.Max(12, (int)Math.Ceiling(arrowLength / .00012));
            for (int i = 1; i <= sections; i++)
            {
                double t = (double)i / sections;
                double centerX = arrowX + unit * arrowLength * t;
                double centerY = arrowY + unit * arrowLength * t;
                double offset = unit * halfWidth * t;
                AddScaledEdgeLine(sketchManager, entities, sheetScale, centerX - offset, centerY + offset,
                    centerX + offset, centerY - offset);
            }
            sketchManager.AddToDB = oldAddToDB;

            MathPoint origin = reference.IGetTextPoint2();
            origin.ArrayData = new double[] { x / sheetScale, y / sheetScale, 0 };
            document.ClearSelection2(true);
            foreach (SketchSegment segment in entities)
                if (!segment.Select4(true, null))
                    throw new InvalidOperationException("Nelze vybrat grafickou čáru pro blok.");
            foreach (EdgeNote note in notes)
                if (!note.IGetAnnotation().Select3(true, null))
                    throw new InvalidOperationException("Nelze vybrat text pro blok.");
            block = sketchManager.MakeSketchBlockFromSelected(origin);
            if (block == null || block.GetNoteCount() != notes.Count || block.GetInstanceCount() != 1)
                throw new InvalidOperationException("SOLIDWORKS nedokázal vytvořit jeden blok obecné značky hran.");

            // Store the dimensions in millimetres as part of the block definition
            // name. They remain available after reopening the drawing and provide
            // a conservative collision rectangle even if the block was moved.
            int widthMm = (int)Math.Ceiling((endX + .002 * scale - x) * 1000);
            int depthMm = (int)Math.Ceiling((y - arrowY + .001 * scale) * 1000);
            int topMm = (int)Math.Ceiling(.002 * scale * 1000);
            string blockName = EdgeBlockPrefix + widthMm + "_" + depthMm + "_" + topMm +
                "_" + Guid.NewGuid().ToString("N");
            block.GetFeature().Name = blockName;
            var items = (object[])block.GetInstances();
            var instance = (SketchBlockInstance)items[0];
            instance.Name = blockName;
            if (!EdgeBlockName(instance).StartsWith(EdgeBlockPrefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Blok značky hran nelze pojmenovat.");
            foreach (Annotation orphan in obsoleteReference) RemoveEdgeAnnotation(document, orphan);
            document.ClearSelection2(true);
            document.GraphicsRedraw2();
        }
        catch
        {
            document.ClearSelection2(true);
            if (block != null)
            {
                var definition = block.GetFeature();
                if (definition != null && definition.Select2(false, 0))
                    document.Extension.DeleteSelection2(0);
            }
            else
            {
                foreach (EdgeNote note in notes) RemoveEdgeAnnotation(document, note.IGetAnnotation());
                document.ClearSelection2(true);
                int selected = 0;
                foreach (SketchSegment segment in entities)
                    if (segment.Select4(true, null)) selected++;
                if (selected > 0) document.Extension.DeleteSelection2(0);
            }
            throw;
        }
        finally
        {
            sketchManager.AddToDB = oldAddToDB;
            document.ClearSelection2(true);
        }
    }

    private static EdgeNote InsertEdgeBlockNote(ModelDoc2 d, List<EdgeNote> notes, string text,
        double x, double y, double height)
    {
        d.ClearSelection2(true);
        EdgeNote note = d.IInsertNote(text);
        if (note == null) throw new InvalidOperationException("SOLIDWORKS nevytvořil text značky.");
        notes.Add(note);
        Annotation a = note.IGetAnnotation();
        if (a == null) throw new InvalidOperationException("Text značky nemá anotaci.");
        ApplyEdgeFont(a, height, false);
        var referenceFormat = d.Extension.GetUserPreferenceTextFormat(5, 0);
        if (referenceFormat != null)
        {
            var format = a.IGetTextFormat(0);
            format.TypeFaceName = referenceFormat.TypeFaceName;
            format.Bold = referenceFormat.Bold;
            if (!a.ISetTextFormat(0, false, format))
                throw new InvalidOperationException("Nelze nastavit písmo značky podle dokumentu.");
        }
        a.SetLeader3(0, 0, false, false, false, false);
        if (!a.SetPosition2(x, y, 0))
            throw new InvalidOperationException("Nelze umístit text značky hran.");
        return note;
    }

    internal static double SheetScale(Sheet sheet)
    {
        var properties = (double[])sheet.GetProperties2();
        double scale = properties[2] / properties[3];
        if (scale <= 0 || Double.IsNaN(scale) || Double.IsInfinity(scale))
            throw new InvalidOperationException("Nelze určit měřítko listu.");
        return scale;
    }

    // Notes are in sheet metres. Sketch lines and the block insertion point
    // are in model metres, even when the sheet view is active.
    private static void AddScaledEdgeLine(SketchManager manager, List<SketchSegment> entities,
        double sheetScale, double x1, double y1, double x2, double y2)
    {
        AddEdgeLine(manager, entities, x1 / sheetScale, y1 / sheetScale, x2 / sheetScale, y2 / sheetScale);
    }

    private static void AddEdgeLine(SketchManager manager, List<SketchSegment> entities,
        double x1, double y1, double x2, double y2)
    {
        var segment = manager.CreateLine(x1, y1, 0, x2, y2, 0);
        if (segment == null) throw new InvalidOperationException("SOLIDWORKS nevytvořil grafickou čáru.");
        entities.Add(segment);
        segment.Width = 1;
        segment.Color = 0;
    }

    private static string EdgeBlockName(SketchBlockInstance instance)
    {
        var definition = instance.Definition;
        var feature = definition == null ? null : definition.GetFeature();
        string name = feature == null ? "" : feature.Name ?? "";
        return name.StartsWith(EdgeBlockPrefix, StringComparison.Ordinal) ? name : instance.Name ?? "";
    }

    // Derive collision rectangles from the current definition, including edited
    // values, moved instances and sheet scale changes.
    internal static IEnumerable<double[]> EdgeBlockBounds(DrawingDoc drawing)
    {
        var view = drawing.IGetFirstView();
        var sketch = view == null ? null : view.GetSketch();
        if (sketch == null) yield break;
        var objects = sketch.GetSketchBlockInstances() as object[];
        if (objects == null) yield break;
        double sheetScale = SheetScale(drawing.IGetCurrentSheet());
        foreach (SketchBlockInstance instance in objects)
        {
            if (!EdgeBlockName(instance).StartsWith(EdgeBlockPrefix, StringComparison.Ordinal)) continue;
            yield return BlockSheetBounds(instance,sheetScale);
        }
    }

    private static double[] BlockSheetBounds(SketchBlockInstance instance,double sheetScale)
    {
            var definition = instance.Definition;
            var blockSketch = definition.GetSketch();
            var transform = (double[])instance.BlockToSketchTransform.ArrayData;
            double minX = double.PositiveInfinity, minY = double.PositiveInfinity;
            double maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;
            Action<double,double> include = (x,y) =>
            {
                double px = (transform[9] + transform[12] * (x * transform[0] + y * transform[3])) * sheetScale;
                double py = (transform[10] + transform[12] * (x * transform[1] + y * transform[4])) * sheetScale;
                minX = Math.Min(minX, px);
                minY = Math.Min(minY, py);
                maxX = Math.Max(maxX, px);
                maxY = Math.Max(maxY, py);
            };
            foreach (SketchSegment segment in (object[])blockSketch.GetSketchSegments())
            {
                var line = segment as SketchLine;
                if (line == null) continue;
                var first = line.IGetStartPoint2();
                var last = line.IGetEndPoint2();
                include(first.X, first.Y);
                include(last.X, last.Y);
            }
            foreach (EdgeNote note in (object[])definition.GetNotes())
            {
                var ext = (double[])note.GetExtent();
                include(ext[0], ext[1]);
                include(ext[0], ext[4]);
                include(ext[3], ext[1]);
                include(ext[3], ext[4]);
            }
            if (Double.IsInfinity(minX))
                throw new InvalidOperationException("Nelze určit oblast značky hran.");
            // Allow one millimetre for line thickness and font breathing room.
            return new double[] { minX - .001, minY - .001, maxX + .001, maxY + .001 };
    }

    private static void ApplyEdgeFont(Annotation a, double height, bool underline)
    {
        var font = a.IGetTextFormat(0);
        font.TypeFaceName = "Segoe UI Symbol";
        font.CharHeight = height;
        font.Underline = underline;
        if (!a.ISetTextFormat(0, false, font))
            throw new InvalidOperationException("Nelze nastavit písmo značky hran.");
    }

    private static void RemoveEdgeAnnotation(ModelDoc2 d, Annotation a)
    {
        try
        {
            if (a == null) return;
            d.ClearSelection2(true);
            if (a.Select3(false, null)) d.Extension.DeleteSelection2(0);
        }
        catch (System.Runtime.InteropServices.COMException) { }
    }
}
