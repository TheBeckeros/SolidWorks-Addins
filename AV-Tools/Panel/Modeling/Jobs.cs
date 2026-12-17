// Rezimy na pozadi (port z jobs.py): bezi, dokud je uzivatel nevypne. Sleduji vyber v SolidWorks casovacem
// na hlavnim vlakne SolidWorks (doplnek bezi primo v procesu SW, takze je to rychle a bez COM mezi procesy).
// Najednou bezi nejvys jeden rezim.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace S4Ai
{
    public abstract class Job
    {
        public abstract string Title { get; }
        public bool Running { get; private set; }
        public int Count { get; protected set; }
        public string Message { get; protected set; }
        public bool IsError { get; private set; }
        public event Action Changed;

        protected SldWorks Sw;
        readonly Timer timer = new Timer();
        bool inTick;

        protected Job(int intervalMs)
        {
            timer.Interval = intervalMs;
            timer.Tick += (s, e) => Tick();
        }

        public void Start(SldWorks sw)
        {
            Sw = sw;
            Count = 0;
            IsError = false;
            try
            {
                Begin();
                Running = true;
                timer.Start();
            }
            catch (Exception ex) { Fail(ex); }
            Raise();
        }

        public void Stop(string msg = null)
        {
            timer.Stop();
            if (!Running && msg == null) return;
            Running = false;
            Message = msg ?? "Vypnuto.";
            Raise();
        }

        public int TickCount {get;private set;}
        void Tick()
        {
            if (inTick || !Running) return;
            TickCount++; inTick = true;
            try
            {
                string end = Step();
                if (end != null) Stop(end);
            }
            catch (Exception ex) { timer.Stop(); Running = false; Fail(ex); Raise(); }
            finally { inTick = false; }
        }

        void Fail(Exception ex)
        {
            IsError = true;
            Message = ex is UserError ? ex.Message : ex.GetType().Name + ": " + ex.Message;
        }

        protected void Say(string msg) { Message = msg; Raise(); }

        protected void Add(int n, string msg)
        {
            Count += n;
            if (msg != null) Message = msg;
            Raise();
        }

        protected void Raise()
        {
            var h = Changed;
            if (h != null) h();
        }

        protected abstract void Begin();

        /// <summary>Jedno kolo. Vrati text = rezim konci s touto hlaskou.</summary>
        protected abstract string Step();
    }

    public static class JobHost
    {
        public static Job Current { get; private set; }

        public static void Start(Job job, SldWorks sw)
        {
            if (Current != null && Current != job && Current.Running) Current.Stop("Vypnuto, spustil se " + job.Title.ToLowerInvariant() + ".");
            Current = job;
            job.Start(sw);
        }

        public static void StopAll()
        {
            if (Current != null && Current.Running) Current.Stop();
        }
    }

    // ================================================================== chytry stetec

    public class BrushJob : Job
    {
        public readonly BrushOpts Opts;
        ModelDoc2 doc;
        string title;
        static string p2m;

        public static readonly Dictionary<string, string> TargetCz = new Dictionary<string, string>
        {
            { "face", "plochy" }, { "part", "díl" }, { "component", "díl v sestavě" },
        };

        public BrushJob(BrushOpts opts) : base(250) { Opts = opts; }

        public override string Title { get { return "Chytrý štětec"; } }

        protected override void Begin()
        {
            doc = SwUtil.ActiveDoc(Sw, SwUtil.DocPart, SwUtil.DocAsm);
            title = doc.GetTitle();
            doc.ClearSelection2(true);
            Message = "Klikej na prvky v SolidWorks, obarví se hned.";
        }

        protected override string Step()
        {
            var cur = Sw.ActiveDoc as ModelDoc2;
            if (cur == null || cur.GetTitle() != title) return "Aktivní dokument se změnil, štětec se vypnul.";
            if (SwUtil.SelectionCount(doc) == 0) return null;
            var items = SwUtil.Selection(doc);
            string note;
            int n = Paint(items, out note);
            doc.ClearSelection2(true);
            doc.GraphicsRedraw2();
            if (n > 0) Add(n, "Obarveno " + n + "× (" + TargetCz[Opts.Target] + ").");
            else if (note != null) Say(note);
            return null;
        }

        /// <summary>Obarvi vybrane prvky podle cile. -> kolik; poznamka, kdyz nic.</summary>
        int Paint(List<SelItem> items, out string note)
        {
            var vals = Colors.MaterialValues(Colors.HexToRgb(Opts.Color));
            bool asm = doc.GetType() == SwUtil.DocAsm;
            const int thisCfg = (int)swInConfigurationOpts_e.swThisConfiguration;
            if (Opts.Target == "face")
            {
                var faces = items.Where(i => i.Type == (int)swSelectType_e.swSelFACES).Select(i => (Face2)i.Obj).ToList();
                if (faces.Count > 0 && asm && Opts.FaceLevel == "asm") FacesInAssembly(faces);
                else foreach (var f in faces) f.SetMaterialPropertyValues2(vals, thisCfg, null);
                note = "Pro cíl Plochy klikej na plochy.";
                return faces.Count;
            }
            if (!asm)
            {
                if (Opts.Target == "component")
                {
                    note = "Cíl „Díl v sestavě“ potřebuje sestavu. V dílu zvol cíl Plochy nebo Díl.";
                    return 0;
                }
                doc.Extension.SetMaterialPropertyValues(vals, thisCfg, null);
                note = null;
                return 1;
            }
            var comps = new Dictionary<string, Component2>();
            foreach (var i in items)
            {
                var c = i.Comp ?? (i.Type == (int)swSelectType_e.swSelCOMPONENTS ? i.Obj as Component2 : null);
                if (c != null) comps[c.Name2] = c;
            }
            foreach (var c in comps.Values)
            {
                if (Opts.Target == "component")
                {
                    c.SetMaterialPropertyValues2(vals, thisCfg, null);
                    continue;
                }
                var model = c.GetModelDoc2() as ModelDoc2;
                if (model == null) continue;
                model.Extension.SetMaterialPropertyValues(vals, (int)swInConfigurationOpts_e.swSpecifyConfiguration, new[] { c.ReferencedConfiguration });
                c.RemoveMaterialProperty2(thisCfg, null); // barva soucasti by barvu dilu prebila
            }
            note = "Klikni na díl v sestavě (plochu, hranu nebo ve stromu).";
            return comps.Count;
        }

        /// <summary>Vzhled „barva“ z instalace SolidWorks (data\graphics\Materials\color.p2m), zaklad pro vlastni barvu.</summary>
        string ColorP2m()
        {
            if (p2m == null)
            {
                string exe = Sw.GetExecutablePath() ?? "";
                var cands = new[]
                {
                    Path.Combine(exe, "data", "graphics", "Materials", "color.p2m"),
                    Path.Combine(Path.GetDirectoryName(exe) ?? "", "data", "graphics", "Materials", "color.p2m"),
                    @"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\data\graphics\Materials\color.p2m",
                };
                p2m = cands.FirstOrDefault(File.Exists) ?? "";
            }
            if (p2m == "") throw new UserError("Nenašel jsem vzhled color.p2m v instalaci SolidWorks, barvu do sestavy nejde zapsat.");
            return p2m;
        }

        /// <summary>Barva plochy jen v sestave: vzhled pridany v sestave, soubor dilu se nezmeni.</summary>
        void FacesInAssembly(List<Face2> faces)
        {
            var ext = doc.Extension;
            var rm = ext.CreateRenderMaterial(ColorP2m());
            if (rm == null) throw new UserError("SolidWorks nevytvořil vzhled pro sestavu.");
            var rgb = Colors.HexToRgb(Opts.Color);
            rm.PrimaryColor = rgb[0] | (rgb[1] << 8) | (rgb[2] << 16); // COLORREF
            foreach (var f in faces) rm.AddEntity(f);
            int id1, id2;
            if (!ext.AddDisplayStateSpecificRenderMaterial(rm, (int)swDisplayStateOpts_e.swThisDisplayState, null, out id1, out id2))
                throw new UserError("SolidWorks vzhled do sestavy nepřidal.");
        }
    }

    // ================================================================== vazby ve skici klikanim

    public class RelationJob : Job
    {
        public readonly RelOpts Opts;
        ModelDoc2 doc;
        string title, skName, setup;
        RelationPairer pairer;
        readonly Dictionary<string, string> kinds = new Dictionary<string, string>();
        List<string> last = new List<string>();

        /// <summary>Vazba nebo rezim zmenene v jednom okne (zalozka Skica / plovouci okno), at se prekresli i druhe.</summary>
        public event Action OptsChanged;
        public void OptsUpdated() { var h = OptsChanged; if (h != null) h(); }

        public List<Slot> Slots { get; private set; }
        public string Hint { get; private set; }

        static readonly HashSet<int> Seg = new HashSet<int> { (int)swSelectType_e.swSelSKETCHSEGS, (int)swSelectType_e.swSelEXTSKETCHSEGS };
        static readonly HashSet<int> Pt = new HashSet<int> { (int)swSelectType_e.swSelSKETCHPOINTS, (int)swSelectType_e.swSelEXTSKETCHPOINTS };

        public RelationJob(RelOpts opts) : base(150) { Opts = opts; }

        public override string Title { get { return "Vazby ve skici"; } }

        static string SketchName(Sketch sk) { return ((Feature)sk).Name; }

        protected override void Begin()
        {
            doc = SwUtil.ActiveDoc(Sw, SwUtil.DocPart, SwUtil.DocAsm);
            var sk = doc.GetActiveSketch2() as Sketch;
            if (sk == null) throw new UserError("Otevři skicu pro úpravy (dvojklik na skicu > Upravit skicu) a spusť znovu.");
            skName = SketchName(sk);
            title = doc.GetTitle();
            kinds.Clear();
            last = new List<string>();
            NewPairer();
            doc.ClearSelection2(true);
        }

        void NewPairer()
        {
            pairer = new RelationPairer(Opts.Relation, Opts.Pairing);
            setup = Opts.Relation + "|" + Opts.Pairing;
            last = new List<string>();
            Message = "Vazba " + Rel.Names[Opts.Relation].ToLowerInvariant() + ": klikej na entity skici.";
            UpdateStage();
        }

        void UpdateStage()
        {
            string hint;
            Slots = pairer.Stage(k => { string v; return kinds.TryGetValue(k, out v) ? v : null; }, out hint);
            Hint = hint;
        }

        static int[] Ids(object o)
        {
            var a = o as int[];
            if (a != null) return a;
            return SwUtil.Arr((object)o).Select(Convert.ToInt32).ToArray();
        }

        /// <summary>-> (klic, druh pt|line|arc|curve).</summary>
        static string Entity(object obj, int t, out string kind)
        {
            if (Pt.Contains(t))
            {
                kind = "pt";
                return "p|" + string.Join("|", Ids(((SketchPoint)obj).GetID()));
            }
            var s = (SketchSegment)obj;
            int st = s.GetType();
            kind = st == (int)swSketchSegments_e.swSketchLINE ? "line" : st == (int)swSketchSegments_e.swSketchARC ? "arc" : "curve";
            return SegKey(s);
        }

        /// <summary>ID usecky je jedinecne jen v ramci typu (cara 0,1 i kruznice 0,1), proto klic nese i typ.</summary>
        static string SegKey(SketchSegment s) { return "s|" + s.GetType() + "|" + string.Join("|", Ids(s.GetID())); }

        /// <summary>Entita podle ID v aktualni skice. Ulozene COM odkazy se nepouzivaji: SolidWorks entity
        /// pri vazbe slucuje a maze a volani na smazanou entitu ho shodi.</summary>
        static object Resolve(Sketch sk, string key)
        {
            bool pt = key.StartsWith("p|");
            foreach (var x in SwUtil.Arr((object)(pt ? sk.GetSketchPoints2() : sk.GetSketchSegments())))
            {
                string k = pt ? "p|" + string.Join("|", Ids(((SketchPoint)x).GetID()))
                              : SegKey((SketchSegment)x);
                if (k == key) return x;
            }
            return null;
        }

        protected override string Step()
        {
            var cur = Sw.ActiveDoc as ModelDoc2;
            var sk = cur != null && cur.GetTitle() == title ? cur.GetActiveSketch2() as Sketch : null;
            if (sk == null || SketchName(sk) != skName) return "Skica se zavřela nebo se přepnul dokument, vazby se vypnuly.";
            var rm = sk.RelationManager;
            if (Opts.Relation + "|" + Opts.Pairing != setup) { NewPairer(); Raise(); } // zmena v panelu za behu plati hned

            var keys = new List<string>();
            if (SwUtil.SelectionCount(doc) > 0)
                foreach (var s in SwUtil.Selection(doc, Seg.Concat(Pt).ToList()))
                {
                    string kind;
                    string k = Entity(s.Obj, s.Type, out kind);
                    kinds[k] = kind;
                    keys.Add(k);
                }
            var fresh = Rel.SelectionDelta(last, keys);
            last = keys;
            bool applied = false;
            foreach (var k in fresh)
            {
                bool restart = false;
                foreach (var act in pairer.Feed(k, kinds[k]))
                {
                    if (!Apply(rm, sk, act))
                    {
                        // predchozi entita zmizela: zacit znovu od prave kliknute
                        pairer = new RelationPairer(Opts.Relation, Opts.Pairing);
                        pairer.Feed(k, kinds[k]);
                        restart = true;
                        break;
                    }
                    applied = true;
                }
                if (restart) break;
            }
            if (applied)
            {
                doc.ClearSelection2(true);
                doc.GraphicsRedraw2();
                last = new List<string>();
            }
            if (fresh.Count > 0) { UpdateStage(); Raise(); }
            return null;
        }

        /// <summary>false = entita uz neexistuje (volajici vynuluje parovani).</summary>
        bool Apply(SketchRelationManager rm, Sketch sk, RelAction act)
        {
            string rel = Opts.Relation;
            if (act.Kind == "axis") { Say("Osa symetrie vybraná, teď klikej na dvojice entit."); return true; }
            if (act.Kind == "error") { Say("Nejde: " + act.Why + "."); return true; }
            List<string> keys;
            int code;
            if (act.Kind == "single")
            {
                keys = new List<string> { act.A };
                code = Rel.Single(rel, kinds[act.A]);
            }
            else if (act.Kind == "pair")
            {
                string why;
                code = Rel.Pair(rel, kinds[act.A], kinds[act.B], out why);
                if (code < 0) { Say("Nejde: " + why + "."); return true; }
                keys = new List<string> { act.A, act.B };
            }
            else
            {
                keys = new List<string> { act.A, act.B, act.Axis };
                code = Rel.SYMMETRIC;
            }
            var objs = keys.Select(k => Resolve(sk, k)).ToList();
            if (objs.Any(o => o == null))
            {
                Say("Předchozí entita už ve skice není (SolidWorks ji sloučil). Pokračuj od poslední kliknuté.");
                return false;
            }
            // Vyber + SketchAddConstraints jako v UI: SolidWorks vazbu overi a hned vyresi. AddRelation prijal
            // i nesmyslnou kombinaci (rovnobeznost kruznice s carou) a vratil vazbu, ktera nikdy neplatila.
            string sg = Rel.SgName(code);
            if (sg == null) { Say("Tuhle vazbu neumím přidat."); return true; }
            int before = sk.GetConstrainedStatus();
            int countBefore = rm.GetRelationsCount((int)swSketchRelationFilterType_e.swAll);
            doc.ClearSelection2(true);
            foreach (var o in objs)
            {
                var seg = o as SketchSegment;
                bool ok = seg != null ? seg.Select4(true, null) : ((SketchPoint)o).Select4(true, null);
                if (!ok) { doc.ClearSelection2(true); Say("Entitu se nepodařilo vybrat, zkus to znovu."); return true; }
            }
            doc.SketchAddConstraints(sg);
            doc.ClearSelection2(true);
            if (rm.GetRelationsCount((int)swSketchRelationFilterType_e.swAll) <= countBefore && code != Rel.MERGEPOINTS)
            {
                Say("SolidWorks vazbu nepřidal (je v konfliktu nebo už existuje).");
                return true;
            }
            int over = (int)swConstrainedStatus_e.swOverConstrained;
            if (sk.GetConstrainedStatus() == over && before != over)
            {
                doc.EditUndo2(1);
                Say(sk.GetConstrainedStatus() == over ? "Pozor: skica je po vazbě přeurčená (vrať ji Ctrl+Z)." : "Vazba by skicu přeurčila, proto je vrácená.");
                return true;
            }
            Add(1, "Přidána vazba " + Rel.Names[rel].ToLowerInvariant() + ".");
            return true;
        }
    }
}

