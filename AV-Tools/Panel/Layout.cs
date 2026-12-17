using System;
using System.Collections.Generic;
using System.Linq;
using SolidWorks.Interop.sldworks;

public partial class AVPanel
{
    // All coordinates are in sheet metres and measured from the lower-left corner.
    internal const double PrescriptionNoteWidth = .177;
    internal const double PrescriptionSurfaceWidth = .065;
    internal const double PrescriptionSurfaceHeight = .018;
    internal const double PrescriptionClearance = .004;
    private const double SheetMargin = .010;
    private const double BindingMargin = .020;
    private const double SurfaceAnchorInsetX = .008;
    private const double SurfaceAnchorInsetY = .003;
    private const double NoteLineHeight = .006;
    private const double ModernTitleWidth = .180;
    private const double ModernTitleHeight = .058;

    internal struct SheetBounds
    {
        internal readonly double Left, Bottom, Right, Top;

        internal SheetBounds(double left, double bottom, double right, double top)
        {
            Left = left;
            Bottom = bottom;
            Right = right;
            Top = top;
        }

        internal bool Near(SheetBounds other)
        {
            return Left < other.Right + PrescriptionClearance - 1e-8 &&
                Right > other.Left - PrescriptionClearance + 1e-8 &&
                Bottom < other.Top + PrescriptionClearance - 1e-8 &&
                Top > other.Bottom - PrescriptionClearance + 1e-8;
        }
    }

    // Keep general prescriptions aligned to the native title block. The AV04
    // template is identified by its linked fields even if SW returns no extents.
    // Older drawings retain the original fallback and vertical allowance.
    internal static SheetBounds ResolveTitleBounds(double sheetWidth, double sheetHeight, bool modern,
        double left, double top, double right, double bottom)
    {
        double fallbackLeft = modern ? sheetWidth - SheetMargin - ModernTitleWidth : sheetWidth - .188;
        double fallbackTop = modern ? SheetMargin + ModernTitleHeight : .062;
        if (left >= 0 && right > left && right <= sheetWidth + 1e-8 &&
            bottom >= 0 && top > bottom && top <= sheetHeight + 1e-8)
        {
            fallbackLeft = left;
            fallbackTop = Math.Max(fallbackTop, top);
        }
        return new SheetBounds(Math.Max(BindingMargin, fallbackLeft), 0, sheetWidth, fallbackTop);
    }

    private static SheetBounds TitleBounds(Sheet sheet, double sheetWidth, double sheetHeight)
    {
        double left = 0, top = 0, right = 0, bottom = 0;
        var title = sheet.TitleBlock;
        if (title != null)
            title.GetExtents(ref left, ref top, ref right, ref bottom);
        return ResolveTitleBounds(sheetWidth, sheetHeight, title != null && IsModernTitle(sheet),
            left, top, right, bottom);
    }

    private enum TableCorner
    {
        TopLeft = 1, TopRight = 2, BottomLeft = 3, BottomRight = 4
    }

    internal static SheetBounds TableBounds(double x, double y, double width, double height, int anchorType)
    {
        switch ((TableCorner)anchorType)
        {
            case TableCorner.TopLeft: return new SheetBounds(x, y - height, x + width, y);
            case TableCorner.TopRight: return new SheetBounds(x - width, y - height, x, y);
            case TableCorner.BottomLeft: return new SheetBounds(x, y, x + width, y + height);
            case TableCorner.BottomRight: return new SheetBounds(x - width, y, x, y + height);
            // Reserve all possible growth directions when an older annotation has no anchor type.
            default: return new SheetBounds(x - width, y - height, x + width, y + height);
        }
    }

    private static List<SheetBounds> SheetTables(DrawingDoc drawing)
    {
        var bounds = new List<SheetBounds>();
        // IGetFirstView includes the sheet view, which can own sheet-level tables.
        for (var view = drawing.IGetFirstView(); view != null; view = view.IGetNextView())
        {
            var tables = view.GetTableAnnotations() as Array;
            if (tables == null) continue;
            foreach (TableAnnotation table in tables)
            {
                if (table == null) continue;
                var annotation = table.GetAnnotation();
                if (annotation == null) continue;
                var position = annotation.GetPosition() as double[];
                if (position == null || position.Length < 2)
                    throw new InvalidOperationException("SOLIDWORKS nevrátil polohu tabulky. Předpisy nelze bezpečně umístit.");

                double width = 0, height = 0, tallestRow = 0;
                for (int col = 0; col < table.TotalColumnCount; col++)
                    if (!table.get_ColumnHidden(col)) width += table.GetColumnWidth(col);
                for (int row = 0; row < table.TotalRowCount; row++)
                {
                    if (table.get_RowHidden(row)) continue;
                    var rowHeight = table.GetRowHeight(row);
                    height += rowHeight;
                    tallestRow = Math.Max(tallestRow, rowHeight);
                }

                if (width <= 0 || height <= 0) continue;

                // Some tables can display a title outside their row extents.
                // Reserve its height on both sides when visible, independently of header style.
                var box = TableBounds(position[0], position[1], width, height, table.AnchorType);
                if (table.TitleVisible)
                    box = new SheetBounds(box.Left, box.Bottom - tallestRow, box.Right, box.Top + tallestRow);
                bounds.Add(box);
            }
        }
        return bounds;
    }

    internal static List<SheetBounds> SheetObstacles(DrawingDoc drawing, bool includeBlock,string skip=null,List<double[]> leaders=null)
    {
        var occupied = SheetTables(drawing);
        foreach(var b in EdgeBlockBounds(drawing)) occupied.Add(new SheetBounds(b[0],b[1],b[2],b[3]));
        var page = drawing.IGetFirstView();
        if(includeBlock&&page!=null){
            var block=FinishBlock(page);
            if(block!=null){
                var b=BlockSheetBounds(block,SheetScale(drawing.IGetCurrentSheet()));
                occupied.Add(new SheetBounds(b[0],b[1],b[2],b[3]));
            }
        }
        if (page == null) throw new InvalidOperationException("Chybí aktivní list.");
        for (var v = page; v != null; v = v.IGetNextView())
        {
            if (v != page && v.GetVisible())
            {
                var outline = v.GetOutline() as double[];
                if (outline == null || outline.Length < 4 || !(outline[2] > outline[0] && outline[3] > outline[1]))
                    throw new InvalidOperationException("Nelze načíst obrys pohledu. Přestav výkres.");
                occupied.Add(new SheetBounds(outline[0], outline[1], outline[2], outline[3]));
            }
            for (var a = v.GetFirstAnnotation3(); a != null; a = a.GetNext3())
            {
                var name = a.GetName() ?? "";
                if(skip!=null&&name==skip)continue;
                if(name.StartsWith("AVTOOLS_Note_")){
                    var note=a.GetSpecificAnnotation() as Note;
                    var point=a.GetPosition() as double[];
                    if(note!=null&&point!=null&&point.Length>=2){
                        occupied.Add(new SheetBounds(point[0],point[1]-NoteLineHeight*note.GetText().Split('\n').Length,
                            point[0]+PrescriptionNoteWidth,point[1]));
                    }
                    continue;
                }
                bool surface = name.StartsWith("AVTOOLS_Surface_") || name.StartsWith(ExtraPrefix);
                if (surface && !includeBlock) continue;
                if (!surface && !name.StartsWith("AVTOOLS_Symbol_") && !name.StartsWith("AVTOOLS_Edge_") && !name.StartsWith("AVTOOLS_EdgeRef_") && !name.StartsWith("AVTOOLS_Weld_") &&
                    !name.StartsWith("AVTOOLS_Gtol_") && !name.StartsWith("AVTOOLS_Local_")) continue;
                var p = a.GetPosition() as double[];
                if (p == null || p.Length < 2) throw new InvalidOperationException("Nelze určit polohu značky AV.");
                if(leaders!=null&&a.GetLeaderCount()>0){
                    var line=a.GetLeaderPointsAtIndex(0) as double[];
                    if(line!=null)for(int j=3;j<line.Length-1;j+=3)
                        leaders.Add(new[]{line[j-3],line[j-2],line[j],line[j+1]});
                }
                if (surface) occupied.Add(new SheetBounds(p[0]-.008,p[1]-.003,p[0]+.057,p[1]+.015));
                else if(name.StartsWith("AVTOOLS_Symbol_"))occupied.Add(MarkBox(p[0],p[1],false));
                else if(name.StartsWith("AVTOOLS_EdgeRef_"))occupied.Add(new SheetBounds(p[0]-.001,p[1]-.006,p[0]+.024,p[1]+.002));
                else if(name.StartsWith("AVTOOLS_Edge_"))occupied.Add(new SheetBounds(p[0]-.013,p[1]-.016,p[0]+.022,p[1]+.002));
                else if(name.StartsWith("AVTOOLS_Gtol_")){
                    var gt=a.GetSpecificAnnotation() as Gtol;
                    var values=gt==null?null:gt.GetFrameValues(1) as string[];
                    double width=values==null?.050:.020+.003*values.Where(s=>!string.IsNullOrEmpty(s)).Sum(s=>s.Length);
                    occupied.Add(new SheetBounds(p[0]-.003,p[1]-.009,p[0]+width,p[1]+.003));
                }else if(name.StartsWith("AVTOOLS_Local_")){
                    bool datum=a.GetSpecificAnnotation() is DatumTag;
                    if(datum&&leaders!=null&&v!=page){
                        var o=(double[])v.GetOutline();
                        // The datum leader runs perpendicular to the selected edge.
                        double dx=Math.Max(0,Math.Max(o[0]-p[0],p[0]-o[2]));
                        double dy=Math.Max(0,Math.Max(o[1]-p[1],p[1]-o[3]));
                        if(dx>0&&dy==0)leaders.Add(new[]{p[0],p[1],p[0]<o[0]?o[0]:o[2],p[1]});
                        if(dy>0&&dx==0)leaders.Add(new[]{p[0],p[1],p[0],p[1]<o[1]?o[1]:o[3]});
                    }
                    occupied.Add(new SheetBounds(p[0]-.007,p[1]-.006,p[0]+(datum?.008:.030),p[1]+.012));
                }else occupied.Add(MarkBox(p[0],p[1],true));
            }
        }
        if (includeBlock)
        {
            var n = Find((ModelDoc2)drawing);
            if (n != null)
            {
                var p = (double[])n.IGetAnnotation().GetPosition();
                occupied.Add(new SheetBounds(p[0],p[1]-NoteLineHeight*n.GetText().Split('\n').Length,p[0]+PrescriptionNoteWidth,p[1]));
            }
        }
        return occupied;
    }

    static SheetBounds MarkBox(double x,double y,bool wide)
    {
        return new SheetBounds(x-(wide?.033:.010), y-.018, x+(wide?.069:.056), y+.014);
    }

    // Refine after insertion, once SW provides the actual arrow endpoint on the projected entity.
    internal static bool CrossesBox(double x,double y,double tx,double ty,SheetBounds b){
        double lo=0,hi=1;
        for(int i=0;i<2;i++){
            double s=i==0?x:y,d=(i==0?tx:ty)-s;
            double low=(i==0?b.Left:b.Bottom)-.001,high=(i==0?b.Right:b.Top)+.001;
            if(Math.Abs(d)<1e-10){if(s<low||s>high)return false;continue;}
            double a=(low-s)/d,z=(high-s)/d;
            lo=Math.Max(lo,Math.Min(a,z));hi=Math.Min(hi,Math.Max(a,z));
            if(lo>hi)return false;
        }
        return true;
    }
    internal static bool LinesCross(double x,double y,double u,double v,double[] l){
        double dx=u-x,dy=v-y,a=l[2]-l[0],b=l[3]-l[1],det=dx*b-dy*a;
        if(Math.Abs(det)<1e-10)return false;
        double m=((l[0]-x)*b-(l[1]-y)*a)/det,n=((l[0]-x)*dy-(l[1]-y)*dx)/det;
        return m>.01&&m<.99&&n>.01&&n<.99;
    }
    static bool RefineLeader(ModelDoc2 d,Sheet h,Annotation a,string kind,double[] outline){
        if(a.GetLeaderCount()==0)return true;
        var lead=a.GetLeaderPointsAtIndex(0) as double[];
        if(lead==null||lead.Length<6)return false;
        var anchor=(double[])a.GetPosition();
        int last=lead.Length-3;
        // The returned order varies by annotation. The endpoint farther from the annotation is the arrow.
        int k=Math.Pow(lead[0]-anchor[0],2)+Math.Pow(lead[1]-anchor[1],2)>
              Math.Pow(lead[last]-anchor[0],2)+Math.Pow(lead[last+1]-anchor[1],2)?0:last;
        double x=lead[k],y=lead[k+1],w=0,t=0;h.GetSize(ref w,ref t);
        if(x<=0||x>w||y<=0||y>t)return false;
        bool wide=kind==WeldName||kind==GtolName;
        var leaders=new List<double[]>();
        var blocks=SheetObstacles((DrawingDoc)d,true,a.GetName(),leaders);
        blocks.Add(TitleBounds(h,w,t));
        var avoid=blocks.Where(b=>!(x>=b.Left-.001&&x<=b.Right+.001&&y>=b.Bottom-.001&&y<=b.Top+.001)).ToArray();
        double score=double.MaxValue,px=anchor[0],py=anchor[1];bool clear=false;
        double inset=Math.Min(.008,Math.Min(outline[2]-outline[0],outline[3]-outline[1])*.35);
        var inside=new SheetBounds(outline[0]+inset,outline[1]+inset,outline[2]-inset,outline[3]-inset);
        bool boundary=x<inside.Left||x>inside.Right||y<inside.Bottom||y>inside.Top;
        Action<double,double> rate=(u,v)=>{
            var box=kind==EdgeName?new SheetBounds(u-.002,v-.007,u+.018,v+.002):
                kind==LocalName?new SheetBounds(u-.005,v-.003,u+.029,v+.012):
                kind==GtolName?new SheetBounds(u-.003,v-.009,u+.054,v+.003):MarkBox(u,v,wide);
            if(box.Left<.019999||box.Bottom<.009999||box.Right>w-.009999||box.Top>t-.009999||blocks.Any(box.Near))return;
            double length=Math.Sqrt((u-x)*(u-x)+(v-y)*(v-y));
            double endY=kind==EdgeName?v-.005:v;
            double cost=length+(Math.Abs(u-x)<.008?.016:0)+(kind==EdgeName&&u<x?.045:0)+(kind==EdgeName&&v<y+.012?.060:0);
            if(Math.Abs(endY-y)<length*.20)cost+=.38;
            if(cost>=score)return;
            int blocked=avoid.Count(b=>CrossesBox(x,y,u,endY,b));
            cost+=.18*leaders.Count(l=>LinesCross(x,y,u,endY,l)||CrossesBox(l[0],l[1],l[2],l[3],box));
            if(boundary&&CrossesBox(x,y,u,endY,inside))blocked+=2;
            cost+=blocked*.25;
            if(cost>=score)return;
            score=cost;px=u;py=v;clear=blocked==0&&!leaders.Any(l=>LinesCross(x,y,u,endY,l)||CrossesBox(l[0],l[1],l[2],l[3],box));
        };
        rate(px,py);
        for(int m=0;m<48;m++){
            double angle=Math.PI*(m+1)/24;
            for(double radius=.024;radius<=.240&&radius<score;radius+=.006)
                rate(x+radius*Math.Cos(angle),y+radius*Math.Sin(angle));
        }
        if(score==double.MaxValue)return false;
        if(Math.Abs(px-anchor[0])+Math.Abs(py-anchor[1])>.0001&&!a.SetPosition2(px,py,0))return false;
        return clear;
    }

    internal static double[] MarkLocation(ModelDoc2 d, Sheet h, bool wide, bool local,bool generalEdge=false)
    {
        double w=0,t=0;h.GetSize(ref w,ref t);
        var title=TitleBounds(h,w,t);
        double tx=title.Left,ty=title.Top;
        double x0=tx+(wide?.033:.010),y0=ty+.022;
        var blocks=SheetObstacles((DrawingDoc)d,true);
        blocks.Add(title);
        if(local){
            var sel=d.ISelectionManager;
            Require(sel.GetSelectedObjectCount2(-1)==1,"Vyber jeden prvek ve výkresovém pohledu.");
            var v=sel.GetSelectedObjectsDrawingView2(1,-1);
            Require(v!=null&&v!=((DrawingDoc)d).IGetFirstView(),"Vyber prvek v pohledu.");
            var b=(double[])v.GetOutline();
            x0=(b[0]+b[2])/2;y0=(b[1]+b[3])/2;
        }
        var shape=MarkBox(0,0,wide);
        if(generalEdge){
            var format=d.Extension.GetUserPreferenceTextFormat(5,0);
            double font=format==null?.0025:format.CharHeight;
            if(font<.0015||font>.010)font=.0025;
            shape=new SheetBounds(-.002,-(font*4.5+.002),font*20+.002,font*.6+.001);
            x0=tx+.008;y0=ty+.004-shape.Bottom;
        }
        var xs=blocks.SelectMany(b=>new[]{b.Left-.004-shape.Right,b.Right+.004-shape.Left})
            .Concat(new[]{x0,.020-shape.Left,w-.010-shape.Right}).Distinct();
        var ys=blocks.SelectMany(b=>new[]{b.Bottom-.004-shape.Top,b.Top+.004-shape.Bottom})
            .Concat(new[]{y0,.010-shape.Bottom,t-.010-shape.Top}).Distinct();
        var choices=from x in xs from y in ys let box=new SheetBounds(x+shape.Left,y+shape.Bottom,x+shape.Right,y+shape.Top)
            where box.Left>=.019999 && box.Right<=w-.009999 && box.Bottom>=(local?.009999:ty+.003999)
                && box.Top<=t-.009999 && !blocks.Any(box.Near)
            orderby local ? Math.Pow(x-x0,2)+Math.Pow(y-y0,2) : (y-y0)*2+Math.Abs(x-x0)
            select new[]{x,y};
        var result=choices.FirstOrDefault();
        Require(result!=null,"Značka se mezi pohledy a tabulky nevejde. Uvolni místo nebo použij ruční umístění.");
        return result;
    }

    internal static double[] LocateBlock(ModelDoc2 document, Sheet sheet, int count, bool surface,double rowWidth=PrescriptionSurfaceWidth)
    {
        double width = 0, height = 0;
        sheet.GetSize(ref width, ref height);
        var title = TitleBounds(sheet, width, height);
        return ComputeBlockLocation(width, height, title.Left, title.Top, count, surface, SheetObstacles((DrawingDoc)document,false),rowWidth);
    }

    internal static double[] ComputeBlockLocation(double sheetWidth, double sheetHeight, double preferredX,
        double titleTop, int count, bool surface, IList<SheetBounds> tables,double rowWidth=PrescriptionSurfaceWidth)
    {
        if (count < 0) throw new ArgumentOutOfRangeException("count");
        if (count == 0 && !surface) return new double[4];

        var noteHeight = count * NoteLineHeight;
        var symbolHeight = surface ? PrescriptionSurfaceHeight : 0;
        var gap = surface && count > 0 ? PrescriptionClearance : 0;
        var blockHeight = noteHeight + gap + symbolHeight;
        var blockWidth = Math.Max(count>0?PrescriptionNoteWidth:0,surface?rowWidth:0);
        var firstY = Math.Max(SheetMargin, titleTop + PrescriptionClearance);
        var lastX = sheetWidth - SheetMargin - blockWidth;
        var lastY = sheetHeight - SheetMargin - blockHeight;
        preferredX = Math.Max(BindingMargin, Math.Min(preferredX, lastX));

        // A lowest feasible placement touches the lower bound or the top of an obstacle.
        // On each candidate level, keep the left edge aligned with the title block where possible.
        var candidatesY = tables.Select(t => t.Top + PrescriptionClearance).Concat(new[] { firstY }).Distinct().OrderBy(y => y);
        var candidatesX = tables.SelectMany(t => new[] { t.Left - PrescriptionClearance - blockWidth, t.Right + PrescriptionClearance })
            .Concat(new[] { preferredX, BindingMargin, lastX }).Distinct().OrderBy(x => Math.Abs(x - preferredX));
        foreach (var y in candidatesY.Where(y => y >= firstY - 1e-8 && y <= lastY + 1e-8))
        {
            foreach (var x in candidatesX.Where(x => x >= BindingMargin - 1e-8 && x <= lastX + 1e-8))
            {
                var occupied = new SheetBounds(x, y, x + blockWidth, y + blockHeight);
                if (tables.Any(occupied.Near)) continue;
                // The native surface-finish symbol is the closest element to the title block.
                return new[] { x, y + blockHeight, x + SurfaceAnchorInsetX, y + SurfaceAnchorInsetY };
            }
        }
        throw new InvalidOperationException("Na listu nad razítkem chybí místo pro předpisy. Zkontroluj pohledy a tabulky nebo zkrať blok.");
    }
}


