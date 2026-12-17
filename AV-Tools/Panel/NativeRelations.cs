using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using SolidWorks.Interop.sldworks;
using S4Ai;

namespace AvTools
{
    // Commands share the existing relation job with the task pane and floating panel.
    // The SOLIDWORKS enable callbacks use cached state; they never make COM calls.
    public sealed partial class SolidWorksAddin
    {
        private const int RelationGroupId = 1842055;
        private const int PartDocumentType = 1;
        private const int AssemblyDocumentType = 2;
        private const string RelationTabName = "AV Vazby skici";
        private readonly List<CommandTab> relationTabs = new List<CommandTab>();
        private bool relationGroupCreated;
        private bool editingSketch;
        private RelationJob relationJob;

        private static readonly string[] RelationCallbacks = {
            "RelHorizontal", "RelVertical", "RelCoincident", "RelMidpoint",
            "RelParallel", "RelPerpendicular", "RelCollinear", "RelTangent",
            "RelEqual", "RelConcentric", "RelSymmetric", "RelFixed"
        };
        private static readonly string[] ModeCallbacks = {
            "RelSingle", "RelPairs", "RelChain", "RelAnchor"
        };
        private static readonly int[] IconSizes = { 20, 32, 40, 64, 96, 128 };

        private void CreateRelationCommands()
        {
            if (commands == null) return;
            try
            {
                string iconDir = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "AV-SW", "RelationIcons29");
                Directory.CreateDirectory(iconDir);
                string[] iconLists = IconSizes.Select(size => WriteRelationIconStrip(iconDir, size, false)).ToArray();
                string[] mainIcons = IconSizes.Select(size => WriteRelationIconStrip(iconDir, size, true)).ToArray();

                int errors = 0;
                var group = commands.CreateCommandGroup2(RelationGroupId, RelationTabName,
                    "Vazby ve skici klikáním", RelationTabName, -1, false, ref errors);
                if (group == null)
                    throw new InvalidOperationException("SOLIDWORKS nevytvořil příkazy vazeb AV (" + errors + ").");
                relationGroupCreated = true;
                group.SmallIconList = iconLists[0];
                group.LargeIconList = iconLists[1];
                group.SmallMainIcon = mainIcons[0];
                group.LargeMainIcon = mainIcons[1];
                // Full DPI support is available from SOLIDWORKS 2016.
                try { group.IconList = iconLists; group.MainIconList = mainIcons; }
                catch (Exception exception) { Log("AV Vazby – ikony vysokého DPI", exception); }

                var indices = new List<int>();
                for (int i = 0; i < Rel.Keys.Length; i++)
                {
                    string key = Rel.Keys[i];
                    string callback = RelationCallbacks[i];
                    indices.Add(group.AddCommandItem2(Rel.Names[key], -1, Rel.Tips[key], Rel.Names[key],
                        i, callback, "Enable" + callback, 100 + i, MenuAndToolbar));
                }
                for (int i = 0; i < Rel.Modes.Length; i++)
                {
                    string key = Rel.Modes[i];
                    string callback = ModeCallbacks[i];
                    indices.Add(group.AddCommandItem2(SketchTab.ShortMode[key], -1, Rel.ModeTips[key], Rel.ModeNames[key],
                        Rel.Keys.Length + i, callback, "Enable" + callback, 200 + i, MenuAndToolbar));
                }
                indices.Add(group.AddCommandItem2("Zastavit", -1, "Ukončit režim vazeb ve skice", "Zastavit vazby",
                    Rel.Keys.Length + Rel.Modes.Length, "RelStop", "EnableRelStop", 300, MenuAndToolbar));
                indices.Add(group.AddCommandItem2("Rychlé vazby AV", -1, "Otevřít paletu dvanácti vazeb a čtyř režimů", "Rychlé vazby AV",
                    17, "RelPalette", "", 301, MenuAndToolbar));
                group.HasToolbar = true;
                group.HasMenu = true;
                if (indices.Any(index => index < 0) || !group.Activate())
                    throw new InvalidOperationException("SOLIDWORKS neaktivoval příkazy vazeb AV.");
                var ids = indices.Select(index => group.get_CommandID(index)).ToArray();
                foreach (int docType in new[] { PartDocumentType, AssemblyDocumentType })
                {
                    var tab = commands.GetCommandTab(docType, RelationTabName);
                    if (tab != null)
                    {
                        relationTabs.Add(tab);
                        continue;
                    }
                    tab = commands.AddCommandTab(docType, RelationTabName);
                    if (tab == null)
                        throw new InvalidOperationException("Nelze založit kartu " + RelationTabName + ".");
                    relationTabs.Add(tab);
                    AddRelationBox(tab, ids.Take(6).ToArray());
                    AddRelationBox(tab, ids.Skip(6).Take(6).ToArray());
                    AddRelationBox(tab, ids.Skip(12).ToArray());
                }
            }
            catch (Exception exception) { Log("Příkazy vazeb AV", exception); }
        }

        private static void AddRelationBox(CommandTab tab, int[] ids)
        {
            var box = tab.AddCommandTabBox();
            if (box == null || !box.AddCommands(ids, Enumerable.Repeat(TextBelowIcon, ids.Length).ToArray()))
                throw new InvalidOperationException("SOLIDWORKS nepřidal příkazy vazeb do karty.");
        }

        private void RemoveRelationCommands()
        {
            if (commands == null) return;
            foreach (var tab in relationTabs)
                Cleanup(() => commands.RemoveCommandTab(tab));
            relationTabs.Clear();
            if (relationGroupCreated)
                Cleanup(() => commands.RemoveCommandGroup2(RelationGroupId, true));
            relationGroupCreated = false;
            relationJob = null;
            editingSketch = false;
        }

        private static string WriteRelationIconStrip(string directory, int size, bool main)
        {
            string path = Path.Combine(directory, (main ? "main-" : "commands-") + size + ".png");
            int count = main ? 1 : Rel.Keys.Length + Rel.Modes.Length + 2;
            using (var bitmap = new Bitmap(size * count, size, PixelFormat.Format32bppArgb))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Transparent);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                if (main) DrawRelationIcon(graphics, "coincident", new RectangleF(0, 0, size, size));
                else
                {
                    for (int i = 0; i < Rel.Keys.Length; i++)
                        DrawRelationIcon(graphics, Rel.Keys[i], new RectangleF(i * size, 0, size, size));
                    for (int i = 0; i < Rel.Modes.Length; i++)
                        DrawModeIcon(graphics, Rel.Modes[i], new RectangleF((Rel.Keys.Length + i) * size, 0, size, size));
                    var last = new RectangleF((count-1)*size,0,size,size);
                    for(int i=0;i<4;i++) DrawRelationIcon(graphics,Rel.Keys[i],new RectangleF(last.X+(i%2)*size/2f,(i/2)*size/2f,size/2f,size/2f));
                    var stop = new RectangleF((count - 2) * size, 0, size, size);
                    stop.Inflate(-size * .20f, -size * .20f);
                    using (var brush = new SolidBrush(Color.FromArgb(195, 59, 49))) graphics.FillRectangle(brush, stop);
                    using (var pen = new Pen(Color.FromArgb(120, 35, 29), Math.Max(1f, size / 26f))) graphics.DrawRectangle(pen, stop.X, stop.Y, stop.Width, stop.Height);
                }
                bitmap.Save(path, ImageFormat.Png);
            }
            return path;
        }

        private static void DrawRelationIcon(Graphics graphics, string key, RectangleF area)
        {
            RectangleF tile = area;
            tile.Inflate(-area.Width * .08f, -area.Height * .08f);
            using (var brush = new SolidBrush(Color.FromArgb(206, 232, 199)))
            using (var pen = new Pen(Color.FromArgb(59, 121, 61), Math.Max(1f, area.Width / 25f)))
            {
                graphics.FillRectangle(brush, tile);
                graphics.DrawRectangle(pen, tile.X, tile.Y, tile.Width, tile.Height);
            }
            tile.Inflate(-area.Width * .06f, -area.Height * .06f);
            RelIcons.Draw(graphics, key, tile, Color.FromArgb(36, 89, 39));
        }

        private static void DrawModeIcon(Graphics graphics, string key, RectangleF area)
        {
            // Simplified links and nodes remain legible on a 20px toolbar.
            PointF[] nodes;
            int[][] links;
            switch (key)
            {
                case "single":
                    nodes = new[] { new PointF(5, 12), new PointF(12, 12), new PointF(19, 12) };
                    links = new int[0][];
                    break;
                case "pairs":
                    nodes = new[] { new PointF(4, 12), new PointF(9, 12), new PointF(15, 12), new PointF(20, 12) };
                    links = new[] { new[] { 0, 1 }, new[] { 2, 3 } };
                    break;
                case "chain":
                    nodes = new[] { new PointF(4, 15), new PointF(10, 7), new PointF(16, 15), new PointF(20, 7) };
                    links = new[] { new[] { 0, 1 }, new[] { 1, 2 }, new[] { 2, 3 } };
                    break;
                default:
                    nodes = new[] { new PointF(5, 12), new PointF(19, 5), new PointF(19, 12), new PointF(19, 19) };
                    links = new[] { new[] { 0, 1 }, new[] { 0, 2 }, new[] { 0, 3 } };
                    break;
            }
            var state = graphics.Save();
            graphics.TranslateTransform(area.X, area.Y);
            graphics.ScaleTransform(area.Width / 24f, area.Height / 24f);
            using (var pen = new Pen(Color.FromArgb(47, 105, 156), 2f))
            using (var fill = new SolidBrush(Color.FromArgb(116, 179, 232)))
            using (var anchor = new SolidBrush(Color.FromArgb(225, 160, 62)))
            {
                foreach (int[] link in links) graphics.DrawLine(pen, nodes[link[0]], nodes[link[1]]);
                for (int i = 0; i < nodes.Length; i++)
                {
                    var circle = new RectangleF(nodes[i].X - 2.4f, nodes[i].Y - 2.4f, 4.8f, 4.8f);
                    graphics.FillEllipse(key == "anchor" && i == 0 ? anchor : fill, circle);
                    graphics.DrawEllipse(pen, circle);
                }
            }
            graphics.Restore(state);
        }

        private void RefreshRelationState()
        {
            editingSketch = false;
            if (application == null) return;
            var pane = panel == null ? null : panel.ModelPane;
            relationJob = pane == null ? null : pane.Relations;
            try
            {
                var document = application.IActiveDoc2;
                if (document == null) return;
                int type = ((IModelDoc2)document).GetType();
                editingSketch = relationJob != null && (type == PartDocumentType || type == AssemblyDocumentType) && document.GetActiveSketch2() != null;
            }
            catch (Exception exception) { Log("Stav skici AV", exception); }
        }

        private RelationJob CurrentRelationJob()
        {
            var pane = panel == null ? null : panel.ModelPane;
            if (pane == null) throw new InvalidOperationException("Rychlé vazby nejsou v tomto dokumentu dostupné.");
            relationJob = pane.Relations;
            return relationJob;
        }

        public void RelPalette(){
            if(panel.InvokeRequired){panel.BeginInvoke(new Action(RelPalette));return;}
            Cleanup(()=>RelFloat.ShowFor(application,CurrentRelationJob()));
        }
        private void SelectRelation(string key)
        {
            if(panel.InvokeRequired){panel.BeginInvoke(new Action(()=>SelectRelation(key)));return;}
            Cleanup(() =>
            {
                RefreshRelationState();
                if (!editingSketch) return;
                RelationJob job = CurrentRelationJob();
                job.Opts.Relation = key;
                if (job.Opts.Pairing == "single" && !Rel.SingleOk.Contains(key))
                    job.Opts.Pairing = "pairs";
                job.Opts.Save();
                job.OptsUpdated();
                if (!job.Running) JobHost.Start(job, application);
            });
        }

        private void SelectMode(string key)
        {
            if(panel.InvokeRequired){panel.BeginInvoke(new Action(()=>SelectMode(key)));return;}
            Cleanup(() =>
            {
                RefreshRelationState();
                if (!editingSketch) return;
                RelationJob job = CurrentRelationJob();
                if (key == "single" && !Rel.SingleOk.Contains(job.Opts.Relation)) return;
                job.Opts.Pairing = key;
                job.Opts.Save();
                job.OptsUpdated();
            });
        }

        private int RelationState(string key)
        {
            if (!editingSketch) return 0;
            return relationJob != null && relationJob.Running && relationJob.Opts.Relation == key ? 3 : 1;
        }

        private int ModeState(string key)
        {
            if (!editingSketch) return 0;
            var options = relationJob == null ? null : relationJob.Opts;
            if (options == null) return 1;
            bool singleAllowed = Rel.SingleOk.Contains(options.Relation);
            if (key == "single" && !singleAllowed) return 0;
            string effective = options.Pairing == "single" && !singleAllowed ? "pairs" : options.Pairing;
            return effective == key ? 3 : 1;
        }

        public string SketchDiagnostics(){
            return "UI="+(!panel.InvokeRequired)+" ticks="+(relationJob==null?-1:relationJob.TickCount)+" tabs="+relationTabs.Count;
        }
        public string NativeRelationStatus()
        {
            if (relationJob == null) return editingSketch ? "sketch" : "inactive";
            return relationJob.Opts.Relation + "/" + relationJob.Opts.Pairing + "/" + relationJob.Running + "/" + relationJob.Count + "/" + relationJob.Message;
        }

        public void RelHorizontal() { SelectRelation("horizontal"); }
        public void RelVertical() { SelectRelation("vertical"); }
        public void RelCoincident() { SelectRelation("coincident"); }
        public void RelMidpoint() { SelectRelation("midpoint"); }
        public void RelParallel() { SelectRelation("parallel"); }
        public void RelPerpendicular() { SelectRelation("perpendicular"); }
        public void RelCollinear() { SelectRelation("collinear"); }
        public void RelTangent() { SelectRelation("tangent"); }
        public void RelEqual() { SelectRelation("equal"); }
        public void RelConcentric() { SelectRelation("concentric"); }
        public void RelSymmetric() { SelectRelation("symmetric"); }
        public void RelFixed() { SelectRelation("fixed"); }
        public void RelSingle() { SelectMode("single"); }
        public void RelPairs() { SelectMode("pairs"); }
        public void RelChain() { SelectMode("chain"); }
        public void RelAnchor() { SelectMode("anchor"); }
        public void RelStop() { if(panel.InvokeRequired){panel.BeginInvoke(new Action(RelStop));return;} Cleanup(() => { if (relationJob != null) relationJob.Stop(); }); }

        public int EnableRelHorizontal() { return RelationState("horizontal"); }
        public int EnableRelVertical() { return RelationState("vertical"); }
        public int EnableRelCoincident() { return RelationState("coincident"); }
        public int EnableRelMidpoint() { return RelationState("midpoint"); }
        public int EnableRelParallel() { return RelationState("parallel"); }
        public int EnableRelPerpendicular() { return RelationState("perpendicular"); }
        public int EnableRelCollinear() { return RelationState("collinear"); }
        public int EnableRelTangent() { return RelationState("tangent"); }
        public int EnableRelEqual() { return RelationState("equal"); }
        public int EnableRelConcentric() { return RelationState("concentric"); }
        public int EnableRelSymmetric() { return RelationState("symmetric"); }
        public int EnableRelFixed() { return RelationState("fixed"); }
        public int EnableRelSingle() { return ModeState("single"); }
        public int EnableRelPairs() { return ModeState("pairs"); }
        public int EnableRelChain() { return ModeState("chain"); }
        public int EnableRelAnchor() { return ModeState("anchor"); }
        public int EnableRelStop() { return relationJob != null && relationJob.Running ? 1 : 0; }
    }
}
