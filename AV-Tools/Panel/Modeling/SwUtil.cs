// Spolecni pomocnici, kteri mluvi se SolidWorks (port z common.py).
using System;
using System.Collections.Generic;
using System.Linq;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace S4Ai
{
    public class SelItem
    {
        public object Obj;
        public int Type;
        public Component2 Comp;
    }

    public static class SwUtil
    {
        public const int DocPart = 1, DocAsm = 2, DocDrw = 3;
        public static readonly Dictionary<int, string> DocKind = new Dictionary<int, string> { { 1, "díl" }, { 2, "sestava" }, { 3, "výkres" } };

        /// <summary>Aktivni dokument pozadovaneho typu, jinak UserError s hlaskou.</summary>
        public static ModelDoc2 ActiveDoc(SldWorks sw, params int[] kinds)
        {
            var doc = sw.ActiveDoc as ModelDoc2;
            if (doc == null) throw new UserError("V SolidWorks není otevřený žádný dokument.");
            if (kinds.Length > 0 && !kinds.Contains(doc.GetType()))
            {
                string need = string.Join(" nebo ", kinds.Select(k => DocKind[k]));
                string have;
                if (!DocKind.TryGetValue(doc.GetType(), out have)) have = "?";
                throw new UserError("Tahle funkce pracuje s typem " + need + ". Aktivní je " + have + ".");
            }
            return doc;
        }

        public static List<ModelDoc2> OpenDocs(SldWorks sw)
        {
            var arr = sw.GetDocuments() as object[];
            return arr == null ? new List<ModelDoc2>() : arr.OfType<ModelDoc2>().ToList();
        }

        /// <summary>Vybrane objekty v poradi vyberu. types = null: vse.</summary>
        public static List<SelItem> Selection(ModelDoc2 doc, ICollection<int> types = null, int limit = 2000)
        {
            var sel = (SelectionMgr)doc.SelectionManager;
            var outp = new List<SelItem>();
            int n = Math.Min(sel.GetSelectedObjectCount2(-1), limit);
            for (int i = 1; i <= n; i++)
            {
                int t = sel.GetSelectedObjectType3(i, -1);
                if (types != null && !types.Contains(t)) continue;
                outp.Add(new SelItem
                {
                    Obj = sel.GetSelectedObject6(i, -1),
                    Type = t,
                    Comp = sel.GetSelectedObjectsComponent4(i, -1) as Component2
                });
            }
            return outp;
        }

        public static int SelectionCount(ModelDoc2 doc)
        {
            return ((SelectionMgr)doc.SelectionManager).GetSelectedObjectCount2(-1);
        }

        /// <summary>Vsechny prvky stromu (i vnorene skici pod prvky), v poradi stromu.</summary>
        public static List<Feature> FeatureTree(Feature first, bool sub = true)
        {
            var outp = new List<Feature>();
            for (var f = first; f != null; f = f.GetNextFeature() as Feature)
            {
                outp.Add(f);
                if (!sub) continue;
                for (var s = f.GetFirstSubFeature() as Feature; s != null; s = s.GetNextSubFeature() as Feature) outp.Add(s);
            }
            return outp;
        }

        public static void Redraw(ModelDoc2 doc)
        {
            try { doc.GraphicsRedraw2(); } catch { }
        }

        public static object[] Arr(object o)
        {
            return o as object[] ?? new object[0];
        }
    }
}
