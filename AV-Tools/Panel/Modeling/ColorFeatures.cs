// Barvy dilu z palety (random_colors) a Obarvit telesa dilu (color_bodies), port z automations.py.
using System;
using System.Collections.Generic;
using System.Linq;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace S4Ai
{
    public static class ColorFeatures
    {
        static readonly Random Rnd = new Random();
        const int ThisCfg = (int)swInConfigurationOpts_e.swThisConfiguration;
        const int SpecCfg = (int)swInConfigurationOpts_e.swSpecifyConfiguration;

        /// <summary>Aktivni sestava, nebo jedina otevrena sestava (tu aktivuje).</summary>
        static ModelDoc2 OpenAssembly(SldWorks sw)
        {
            var doc = sw.ActiveDoc as ModelDoc2;
            if (doc != null && doc.GetType() == SwUtil.DocAsm) return doc;
            var asm = SwUtil.OpenDocs(sw).Where(d => d.GetType() == SwUtil.DocAsm).ToList();
            if (asm.Count != 1)
                throw new UserError(asm.Count == 0 ? "Otevři sestavu a udělej z ní aktivní okno."
                                                   : "Je otevřeno více sestav, aktivuj tu, kterou chceš obarvit.");
            int err = 0;
            sw.ActivateDoc3(asm[0].GetTitle(), false, (int)swRebuildOnActivation_e.swDontRebuildActiveDoc, ref err);
            return asm[0];
        }

        /// <summary>Soubor zrcadlove (opacne) verze dilu -> soubor originalu, z prvku Zrcadlit soucasti.</summary>
        static Dictionary<string, string> OppositeHand(ModelDoc2 doc)
        {
            var outp = new Dictionary<string, string>();
            foreach (var f in SwUtil.FeatureTree(doc.FirstFeature() as Feature, false))
            {
                if (f.GetTypeName2() != "MirrorCompFeat") continue;
                try
                {
                    var d = f.GetDefinition() as MirrorComponentFeatureData;
                    if (d == null) continue;
                    var comps = SwUtil.Arr((object)d.OppositeHandComponents);
                    var names = d.MirroredComponentFilenames as string[] ?? SwUtil.Arr((object)d.MirroredComponentFilenames).Select(x => x as string).ToArray();
                    if (comps.Length != names.Length) continue;
                    for (int i = 0; i < comps.Length; i++)
                    {
                        var c = comps[i] as Component2;
                        if (c != null && names[i] != null) outp[names[i].ToLowerInvariant()] = c.GetPathName().ToLowerInvariant();
                    }
                }
                catch { } // neovereno na skutecnem zrcadleni s opacnou verzi; kdyz API nevrati pary, dily se jen neslouci
            }
            return outp;
        }

        /// <summary>Jmena soucasti vybranych v SW (ve stromu, nebo jejich plocha ci hrana v grafice).</summary>
        public static HashSet<string> SelectedComponentNames(ModelDoc2 doc, int limit = 500)
        {
            var sel = (SelectionMgr)doc.SelectionManager;
            var names = new HashSet<string>();
            int n = Math.Min(sel.GetSelectedObjectCount2(-1), limit);
            for (int i = 1; i <= n; i++)
            {
                var c = sel.GetSelectedObjectsComponent4(i, -1) as Component2;
                if (c != null) names.Add(c.Name2);
            }
            return names;
        }

        static List<string> PickColors(PaletteOpts pal, int n)
        {
            return Colors.Cycle(pal.Scale.Generate(), n, Rnd).Select(c => Colors.RgbToHex(c[0], c[1], c[2])).ToList();
        }

        // ------------------------------------------------------------ Barvy dilu z palety

        public static string RandomColors(SldWorks sw, PaletteOpts pal, ColorOpts o)
        {
            var doc = OpenAssembly(sw);
            bool partLevel = o.Level == "part";
            var selected = SelectedComponentNames(doc);
            var mirror = o.Patterns ? OppositeHand(doc) : new Dictionary<string, string>();
            var skipped = new Dictionary<string, int>();
            var comps = new Dictionary<string, Component2>();
            var models = new Dictionary<string, ModelDoc2>();
            var parts = new List<PartInfo>();

            foreach (Component2 c in SwUtil.Arr((object)((AssemblyDoc)doc).GetComponents(false))) // false = i vnorene dily
            {
                var chain = new List<Component2> { c };
                for (var p = c.GetParent(); p != null; p = p.GetParent()) chain.Add(p);
                if (selected.Count > 0 && !chain.Any(x => selected.Contains(x.Name2))) continue;

                var model = c.IsSuppressed() ? null : c.GetModelDoc2() as ModelDoc2;
                string why = model == null ? "potlačené"
                    : model.GetType() != SwUtil.DocPart ? "podsestavy"
                    : o.SkipHidden && c.IsHidden(true) ? "skryté"
                    : o.SkipToolbox && model.Extension.ToolboxPartType != 0 ? "Toolbox" : null;
                if (why != null)
                {
                    int k; skipped.TryGetValue(why, out k); skipped[why] = k + 1;
                    continue;
                }
                string path = (c.GetPathName() ?? "").ToLowerInvariant();
                string file;
                if (!mirror.TryGetValue(path, out file)) file = path;
                comps[c.Name2] = c;
                models[c.Name2] = model;
                parts.Add(new PartInfo
                {
                    Id = c.Name2, File = file, Config = c.ReferencedConfiguration, Top = chain[chain.Count - 1].Name2,
                    Instance = c.IsPatternInstance() || c.IsMirrored()
                });
            }

            var groups = Grouping.GroupParts(parts, partLevel, o.Patterns, o.SameParts, o.BySubasm, new HashSet<string>(mirror.Values));
            var colors = PickColors(pal, groups.Count);
            int done = 0, kept = 0;
            for (int gi = 0; gi < groups.Count; gi++)
            {
                var members = groups[gi].Select(id => comps[id]).ToList();
                var rgb = Colors.HexToRgb(colors[gi]);
                int d, k;
                if (partLevel) PaintPart(members, models, rgb, o.OnlyUncolored, out d, out k);
                else PaintAsm(members, rgb, o.OnlyUncolored, out d, out k);
                done += d; kept += k;
            }
            doc.GraphicsRedraw2();

            string scope = selected.Count > 0 ? "jen výběr: " + selected.Count + " součástí" : "celá sestava";
            string source = "paleta " + pal.Title + ", " + pal.Scale.Count + " odstínů";
            string msg = partLevel
                ? doc.GetTitle() + ": barva zapsána do " + done + " dílů (" + scope + ", " + source + "). Soubory dílů nejsou uložené, uloží se s uložením sestavy."
                : doc.GetTitle() + ": obarveno " + done + " součástí v " + groups.Count + " skupinách (" + scope + ", " + source + ").";
            if (kept > 0) msg += " " + kept + " už barvu mělo, nechány.";
            if (skipped.Count > 0) msg += " Přeskočeno: " + string.Join(", ", skipped.Select(kv => kv.Key + " " + kv.Value)) + ".";
            return msg;
        }

        /// <summary>Barva soucasti v sestave.</summary>
        static void PaintAsm(List<Component2> members, int[] rgb, bool onlyUncolored, out int done, out int kept)
        {
            var has = new HashSet<int>();
            if (onlyUncolored)
                for (int i = 0; i < members.Count; i++) if (members[i].HasMaterialPropertyValues()) has.Add(i);
            if (has.Count > 0)
            {
                var vals = members[has.First()].GetMaterialPropertyValues2(ThisCfg, null) as double[];
                if (vals != null) rgb = Colors.RgbOf(vals); // doplni barvu, kterou uz skupina ma
            }
            done = 0;
            for (int i = 0; i < members.Count; i++)
            {
                if (has.Contains(i)) continue;
                members[i].SetMaterialPropertyValues2(Colors.MaterialValues(rgb), ThisCfg, null);
                done++;
            }
            kept = has.Count;
        }

        /// <summary>Barva primo v dokumentu dilu (v konfiguraci, kterou sestava pouziva).</summary>
        static void PaintPart(List<Component2> members, Dictionary<string, ModelDoc2> models, int[] rgb, bool onlyUncolored, out int done, out int kept)
        {
            done = kept = 0;
            foreach (var g in members.GroupBy(c => (c.GetPathName() ?? "").ToLowerInvariant() + "|" + c.ReferencedConfiguration))
            {
                var insts = g.ToList();
                var ext = models[insts[0].Name2].Extension;
                if (onlyUncolored && (ext.HasMaterialPropertyValues() || insts.Any(c => c.HasMaterialPropertyValues())))
                {
                    kept++;
                    continue;
                }
                ext.SetMaterialPropertyValues(Colors.MaterialValues(rgb), SpecCfg, new[] { insts[0].ReferencedConfiguration });
                foreach (var c in insts) c.RemoveMaterialProperty2(ThisCfg, null); // barva soucasti v sestave by barvu dilu prebila
                done++;
            }
        }

        // ------------------------------------------------------------ Obarvit telesa dilu

        public static string ColorBodies(SldWorks sw, PaletteOpts pal, BodyOpts o)
        {
            var doc = SwUtil.ActiveDoc(sw, SwUtil.DocPart);
            int btype = o.BodyType == "solid" ? (int)swBodyType_e.swSolidBody : (int)swBodyType_e.swSheetBody;
            string what = o.BodyType == "solid" ? "objemových těles" : "plošných těles";
            var bodies = new Dictionary<string, Body2>();
            foreach (Body2 b in SwUtil.Arr((object)((PartDoc)doc).GetBodies2(btype, false))) bodies[b.Name] = b;
            if (bodies.Count == 0)
                throw new UserError("Díl nemá žádné z " + what + "." + (o.BodyType == "solid" ? " Zkus přepnout na plochy (plošná tělesa)." : ""));

            // vyber: telesa vybrana primo nebo pres jejich plochu; prazdny vyber = vsechna telesa
            var picked = new HashSet<string>();
            var types = new[] { (int)swSelectType_e.swSelSOLIDBODIES, (int)swSelectType_e.swSelSURFACEBODIES, (int)swSelectType_e.swSelFACES };
            foreach (var s in SwUtil.Selection(doc, types))
            {
                var b = s.Type == (int)swSelectType_e.swSelFACES ? ((Face2)s.Obj).GetBody() as Body2 : s.Obj as Body2;
                if (b != null) picked.Add(b.Name);
            }

            var todo = new List<Body2>();
            var skipped = new Dictionary<string, int>();
            foreach (var kv in bodies)
            {
                if (picked.Count > 0 && !picked.Contains(kv.Key)) continue;
                if (o.SkipHidden && !kv.Value.Visible) { int k; skipped.TryGetValue("skrytá", out k); skipped["skrytá"] = k + 1; continue; }
                todo.Add(kv.Value);
            }

            var data = new List<Tuple<string, double, double, int>>();
            foreach (var b in todo)
            {
                var mp = b.GetMassProperties(1.0) as double[]; // [tezistex, y, z, objem, povrch, ...]
                int faces = SwUtil.Arr((object)b.GetFaces()).Length;
                data.Add(Tuple.Create(b.Name, mp != null ? mp[3] : 0, mp != null ? mp[4] : 0, faces));
            }
            var groups = Grouping.GroupBodies(data, o.SameBodies);
            var colors = PickColors(pal, groups.Count);
            int done = 0, kept = 0;
            for (int gi = 0; gi < groups.Count; gi++)
            {
                var members = groups[gi].Select(id => bodies[id]).ToList();
                var rgb = Colors.HexToRgb(colors[gi]);
                var has = new HashSet<int>();
                if (o.OnlyUncolored)
                    for (int i = 0; i < members.Count; i++) if (members[i].HasMaterialPropertyValues()) has.Add(i);
                if (has.Count > 0)
                {
                    var vals = members[has.First()].MaterialPropertyValues2 as double[];
                    if (vals != null) rgb = Colors.RgbOf(vals); // skupina drzi barvu, kterou uz nektere teleso ma
                }
                for (int i = 0; i < members.Count; i++)
                {
                    if (has.Contains(i)) { kept++; continue; }
                    members[i].MaterialPropertyValues2 = Colors.MaterialValues(rgb);
                    done++;
                }
            }
            doc.GraphicsRedraw2();
            string scope = picked.Count > 0 ? "jen výběr: " + picked.Count : "celý díl";
            string msg = doc.GetTitle() + ": obarveno " + done + " " + Fmt.Plural(done, "těleso", "tělesa", "těles") + " v " + groups.Count +
                         " skupinách (" + scope + ", paleta " + pal.Title + ").";
            if (kept > 0) msg += " " + kept + " už barvu mělo, nechána.";
            if (skipped.Count > 0) msg += " Přeskočeno: " + string.Join(", ", skipped.Select(kv => kv.Key + " " + kv.Value)) + ".";
            return msg + " Změny zatím nejsou uložené.";
        }
    }
}

