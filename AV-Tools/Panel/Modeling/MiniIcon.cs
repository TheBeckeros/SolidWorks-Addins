using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace S4Ai
{
    // Original, compact CAD-inspired glyphs suitable for both tab and command surfaces.
    public static class MiniIcon
    {
        public static Bitmap Create(string key, int size)
        {
            var bitmap = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(size / 24f, size / 24f);
                using (var pen = new Pen(Theme.Glyph, 1.8f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var gold = new SolidBrush(Theme.Gold))
                using (var blue = new SolidBrush(Theme.Glyph))
                using (var pale = new SolidBrush(Theme.AccentSoft))
                {
                    switch (key)
                    {
                        case "palette":
                            g.FillEllipse(pale, 2, 3, 20, 17); g.DrawEllipse(pen, 2, 3, 20, 17);
                            g.FillEllipse(gold, 5, 6, 4, 4); g.FillEllipse(blue, 12, 5, 4, 4);
                            g.FillEllipse(Brushes.Teal, 5, 13, 4, 4); g.FillEllipse(Brushes.Gray, 14, 11, 5, 5); break;
                        case "brush":
                            g.FillPolygon(gold, new[]{new Point(3,21),new Point(5,14),new Point(11,14),new Point(10,20)});
                            g.DrawPolygon(pen,new[]{new Point(3,21),new Point(5,14),new Point(11,14),new Point(10,20)});
                            g.DrawLine(pen, 9, 14, 20, 3); g.DrawLine(pen, 12, 14, 21, 5); break;
                        case "sketch":
                        case "edit":
                            g.DrawRectangle(pen, 3, 4, 15, 15);
                            g.DrawLine(pen, 5, 16, 16, 7);
                            g.FillPolygon(gold,new[]{new Point(10,15),new Point(12,10),new Point(19,3),new Point(22,6),new Point(15,13)});
                            g.DrawLines(pen,new[]{new Point(10,15),new Point(12,10),new Point(19,3),new Point(22,6),new Point(15,13),new Point(10,15)}); break;
                        case "tree":
                            g.DrawLine(pen, 5, 3, 5, 20);
                            for(int y=4;y<22;y+=7) { g.DrawLine(pen, 5, y, 11, y); g.FillRectangle(gold, 11,y-2,9,5); g.DrawRectangle(pen,11,y-2,9,5); } break;
                        case "tools":
                            g.FillEllipse(pale, 5,5,14,14); g.DrawEllipse(pen,4,4,16,16);
                            g.DrawEllipse(pen,9,9,6,6); g.FillEllipse(gold,10,10,4,4);
                            for (int i=0;i<8;i++){double a=i*Math.PI/4;g.DrawLine(pen,12+8*(float)Math.Cos(a),12+8*(float)Math.Sin(a),12+11*(float)Math.Cos(a),12+11*(float)Math.Sin(a));}break;
                        case "add":
                            g.DrawLine(pen, 12,4,12,20); g.DrawLine(pen, 4,12,20,12); break;
                        case "delete":
                        case "close":
                            g.DrawLine(pen,5,5,19,19);g.DrawLine(pen,19,5,5,19);break;
                        case "save":
                            g.FillRectangle(pale,3,3,18,18);g.DrawRectangle(pen,3,3,18,18);g.FillRectangle(gold,7,3,10,7);g.DrawRectangle(pen,7,13,10,8);break;
                        case "run":
                            g.FillPolygon(gold,new[]{new Point(7,3),new Point(20,12),new Point(7,21)});g.DrawPolygon(pen,new[]{new Point(7,3),new Point(20,12),new Point(7,21)});break;
                        case "stop":
                            g.FillRectangle(gold,5,5,14,14);g.DrawRectangle(pen,5,5,14,14);break;
                        case "reload":
                            g.DrawArc(pen,4,4,16,16,32,280);g.FillPolygon(gold,new[]{new Point(13,2),new Point(21,3),new Point(20,11)});break;
                        case "show":
                        case "hide":
                            g.DrawArc(pen,2,6,20,12,180,180);g.DrawArc(pen,2,6,20,12,0,180);
                            g.FillEllipse(gold,9,9,6,6);g.DrawEllipse(pen,9,9,6,6);
                            if(key=="hide")g.DrawLine(pen,3,21,21,3);break;
                        case "window":
                            g.DrawRectangle(pen,3,6,13,12);g.FillRectangle(pale,10,3,11,12);g.DrawRectangle(pen,10,3,11,12);g.FillRectangle(gold,11,4,9,3);break;
                        case "assembly":
                        case "body":
                            Point[] top={new Point(12,2),new Point(21,7),new Point(12,12),new Point(3,7)};
                            g.FillPolygon(gold,top);g.DrawPolygon(pen,top);
                            g.FillPolygon(pale,new[]{new Point(3,7),new Point(12,12),new Point(12,21),new Point(3,16)});
                            g.DrawPolygon(pen,new[]{new Point(3,7),new Point(12,12),new Point(12,21),new Point(3,16)});
                            g.DrawPolygon(pen,new[]{new Point(12,12),new Point(21,7),new Point(21,16),new Point(12,21)});break;
                    }
                }
            }
            return bitmap;
        }
    }
}
