// Viditelnost prvku ve stromu (port vis_read / vis_set ze skici.py): skryva prvky jako Skryt v mistni nabidce,
// ne pres oko v grafice. Nic nemaze a nemeni geometrii.
using System;
using System.Collections.Generic;
using System.Linq;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace S4Ai
{
    public class VisItem
    {
        public string Key, Group, Name, Owner;
        public bool Visible;
        internal object Obj;
    }

    public static class Visibility
    {
        public static readonly string[][] Groups =
        {
            new[] { "planes", "Roviny" }, new[] { "axes", "Osy" }, new[] { "points", "Body" }, new[] { "origin", "Počátek" },
            new[] { "coords", "Souřadné systémy" }, new[] { "sketches", "Skici" }, new[] { "curves", "Křivky" },
            new[] { "bodies", "Tělesa" }, new[] { "components", "Součásti" },
        };

        static readonly Dictionary<string, string> ByType = new Dictionary<string, string>
        {
            { "RefPlane", "planes" }, { "RefAxis", "axes" }, { "RefPoint", "points" }, { "OriginProfileFeature", "origin" },
            { "CoordSys", "coords" }, { "ProfileFeature", "sketches" }, { "3DProfileFeature", "sketches" },
            { "CompositeCurve", "curves" }, { "Helix", "curves" }, { "RefCurve", "curves" }, { "CurveInFile", "curves" },
            { "ProjCurve", "curves" }, { "ImportedCurve", "curves" },
        };

        /// <summary>Skupiny, ktere skryje tlacitko Skryt pomocne (telesa a soucasti zustanou).</summary>
        public static readonly HashSet<string> Helper = new HashSet<string> { "planes", "axes", "points", "origin", "coords", "sketches", "curves" };

        /// <summary>Skryva se pres BlankSketch: skici a pocatek (BlankRefGeom pocatek neskryje, overeno v SW 2026).</summary>
        static bool IsSketch(Feature f)
        {
            string t = f.GetTypeName2();
            return t == "ProfileFeature" || t == "3DProfileFeature" || t == "OriginProfileFeature";
        }

        public static List<VisItem> Read(ModelDoc2 doc)
        {
            var outp = new Dictionary<string, VisItem>();
            Action<Feature, string> feats = (first, owner) =>
            {
                foreach (var f in SwUtil.FeatureTree(first))
                {
                    string g;
                    if (!ByType.TryGetValue(f.GetTypeName2(), out g)) continue;
                    outp["f|" + owner + "|" + f.Name] = new VisItem
                    {
                        Key = "f|" + owner + "|" + f.Name, Group = g, Name = f.Name, Owner = owner, Obj = f,
                        Visible = f.Visible != (int)swVisibilityState_e.swVisibilityStateHide
                    };
                }
            };
            feats(doc.FirstFeature() as Feature, "");
            if (doc.GetType() == SwUtil.DocPart)
            {
                foreach (var bt in new[] { (int)swBodyType_e.swSolidBody, (int)swBodyType_e.swSheetBody })
                    foreach (Body2 b in SwUtil.Arr((object)((PartDoc)doc).GetBodies2(bt, false)))
                        outp["b||" + b.Name] = new VisItem
                        {
                            Key = "b||" + b.Name, Group = "bodies", Name = b.Name + (bt == (int)swBodyType_e.swSheetBody ? " (plocha)" : ""),
                            Owner = "", Obj = b, Visible = b.Visible
                        };
            }
            else
            {
                foreach (Component2 c in SwUtil.Arr((object)((AssemblyDoc)doc).GetComponents(false)))
                {
                    if (c.IsSuppressed()) continue;
                    outp["c|" + c.Name2] = new VisItem
                    {
                        Key = "c|" + c.Name2, Group = "components", Name = c.Name2, Owner = "", Obj = c,
                        Visible = c.Visible == (int)swComponentVisibilityState_e.swComponentVisible
                    };
                    feats(c.FirstFeature(), c.Name2);
                }
            }
            return outp.Values.ToList();
        }

        /// <summary>Objem teles soucasti v m3.</summary>
        static double Volume(Component2 c)
        {
            object info;
            double v = 0;
            foreach (Body2 b in SwUtil.Arr((object)c.GetBodies3((int)swBodyType_e.swSolidBody, out info)))
            {
                var mp = b.GetMassProperties(1) as double[];
                if (mp != null) v += mp[3];
            }
            return v;
        }

        /// <summary>Skryje soucasti s objemem pod limitem. -> pocet zmen.</summary>
        public static int HideSmall(ModelDoc2 doc, double belowCm3)
        {
            if (!(belowCm3 > 0)) throw new UserError("Objem musí být kladné číslo v cm³.");
            double limit = belowCm3 / 1e6;
            var items = Read(doc);
            var keys = items.Where(i => i.Group == "components" && i.Visible && Volume((Component2)i.Obj) < limit).Select(i => i.Key).ToList();
            return Set(doc, keys, false, items);
        }

        /// <summary>Nastavi viditelnost prvku podle klicu. -> pocet zmen.</summary>
        public static int Set(ModelDoc2 doc, ICollection<string> keys, bool show, List<VisItem> items = null)
        {
            var byKey = (items ?? Read(doc)).ToDictionary(i => i.Key);
            var refgeom = new List<Feature>();
            var sketches = new List<Feature>();
            int n = 0;
            foreach (var k in keys)
            {
                VisItem it;
                if (!byKey.TryGetValue(k, out it) || it.Visible == show) continue;
                n++;
                if (it.Group == "bodies") ((Body2)it.Obj).HideBody(!show);
                else if (it.Group == "components")
                    ((Component2)it.Obj).Visible = show ? (int)swComponentVisibilityState_e.swComponentVisible : (int)swComponentVisibilityState_e.swComponentHidden;
                else if (IsSketch((Feature)it.Obj)) sketches.Add((Feature)it.Obj);
                else refgeom.Add((Feature)it.Obj);
            }
            if (refgeom.Count > 0)
            {
                doc.ClearSelection2(true);
                foreach (var f in refgeom) f.Select2(true, 0);
                if (show) doc.UnBlankRefGeom(); else doc.BlankRefGeom();
            }
            if (sketches.Count > 0)
            {
                doc.ClearSelection2(true);
                foreach (var f in sketches) f.Select2(true, 0);
                if (show) doc.UnblankSketch(); else doc.BlankSketch();
            }
            doc.ClearSelection2(true);
            doc.GraphicsRedraw2();
            return n;
        }
    }
}

