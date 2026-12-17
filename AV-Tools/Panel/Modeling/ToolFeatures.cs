// Plocha pro lakovani a Zavrit vse krome aktivniho (port z f_tools.py).
using System;
using System.Collections.Generic;
using System.Linq;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace S4Ai
{
    public static class ToolFeatures
    {
        const int CmdClose = 588; // swCommands_e.swCommands_Close

        // ------------------------------------------------------------ plocha pro lakovani

        public static string PaintArea(SldWorks sw, PaintOpts o)
        {
            var doc = SwUtil.ActiveDoc(sw, SwUtil.DocPart);
            var faces = SwUtil.Selection(doc, new[] { (int)swSelectType_e.swSelFACES }).Select(s => (Face2)s.Obj).ToList();
            bool whole = faces.Count == 0;
            if (whole)
            {
                if (o.Empty != "whole")
                    throw new UserError("Vyber v dílu plochy, které se budou lakovat (nebo v možnostech zvol, že se bez výběru spočítá celý díl).");
                foreach (Body2 b in SwUtil.Arr((object)((PartDoc)doc).GetBodies2((int)swBodyType_e.swSolidBody, true)))
                    faces.AddRange(SwUtil.Arr((object)b.GetFaces()).Cast<Face2>());
            }
            double total = 0;
            int used = 0, holes = 0, zero = 0;
            foreach (var f in faces)
            {
                double a = f.GetArea();
                if (a <= 1e-12) { zero++; continue; }
                if (o.HolesMm > 0)
                {
                    var s = f.GetSurface() as Surface;
                    if (s != null && s.IsCylinder())
                    {
                        var p = s.CylinderParams as double[]; // [pocatek xyz, osa xyz, polomer]
                        if (p != null && ToolsLogic.IsSmallHole(true, !f.FaceInSurfaceSense(), p[6] * 2, o.HolesMm)) { holes++; continue; }
                    }
                }
                total += a;
                used++;
            }
            double m2 = total;
            string msg = "Plocha " + (whole ? "celého dílu" : "výběru") + ": " + Fmt.Num(m2 * 1e6, 1) + " mm² (" + Fmt.Num(m2, 4) + " m²) z " +
                         used + " " + Fmt.Plural(used, "plochy", "ploch", "ploch") + ".";
            if (holes > 0)
                msg += " Nepočítá se " + holes + " " + Fmt.Plural(holes, "díra", "díry", "děr") + " pod Ø " + Fmt.Num(o.HolesMm) + " mm.";
            if (zero > 0)
                msg += " Přeskočeno " + zero + " " + Fmt.Plural(zero, "plocha", "plochy", "ploch") + " s nulovou plochou (chyba geometrie).";
            if (o.Estimate)
            {
                double liters; int cans;
                ToolsLogic.PaintEstimate(m2, o.Coverage, o.Layers, o.Reserve, o.Can, out liters, out cans);
                msg += " Barva: " + Fmt.Liters(liters) + " (" + Fmt.Num(o.Layers, 0) + " " + Fmt.Plural((int)o.Layers, "vrstva", "vrstvy", "vrstev") +
                       ", rezerva " + Fmt.Num(o.Reserve, 0) + " %), to je " + cans + " " + Fmt.Plural(cans, "nádoba", "nádoby", "nádob") +
                       " po " + Fmt.Num(o.Can) + " l.";
            }
            if (o.SaveProp)
            {
                var mgr = doc.Extension.get_CustomPropertyManager("");
                int res = mgr.Add3(o.PropName, (int)swCustomInfoType_e.swCustomInfoText, Fmt.Num(m2, 4) + " m²",
                    (int)swCustomPropertyAddOption_e.swCustomPropertyReplaceValue);
                msg += res == 0 ? " Uloženo do vlastnosti „" + o.PropName + "“ (změna zatím není uložená)."
                                : " Vlastnost „" + o.PropName + "“ se nepodařilo zapsat (kód " + res + ").";
            }
            return msg;
        }

        // ------------------------------------------------------------ zavrit vse krome aktivniho

        public static string CloseOthers(SldWorks sw, bool closeRefs)
        {
            var act = SwUtil.ActiveDoc(sw);
            string title = act.GetTitle();
            var referenced = new List<string>();
            if (act.GetType() == SwUtil.DocAsm)
                foreach (Component2 c in SwUtil.Arr((object)((AssemblyDoc)act).GetComponents(false))) referenced.Add(c.GetPathName());

            // neviditelne dokumenty = jen nactene reference, ne okna
            var docs = new Dictionary<string, ModelDoc2>();
            foreach (var d in SwUtil.OpenDocs(sw).Where(d => d.Visible)) docs[d.GetTitle()] = d;
            List<string> close;
            List<Tuple<string, string>> skip;
            ToolsLogic.ClosePlan(docs.Select(kv => Tuple.Create(kv.Key, kv.Value.GetPathName())).ToList(), title, referenced, closeRefs, out close, out skip);

            int closed = 0, err = 0;
            string keptOpen = null;
            foreach (var t in close)
            {
                var d = docs[t];
                if (!d.GetSaveFlag() && !string.IsNullOrEmpty(d.GetPathName()))
                {
                    sw.CloseDoc(t); // bez neulozenych zmen se nic neztrati
                    closed++;
                    continue;
                }
                // Neulozene zmeny: zavrit prikazem Zavrit, aby se SolidWorks sam zeptal na ulozeni. CloseDoc by je zahodil.
                sw.ActivateDoc3(t, false, (int)swRebuildOnActivation_e.swDontRebuildActiveDoc, ref err);
                if (err != 0 || SwUtil.ActiveDoc(sw).GetTitle() != t) { keptOpen = t; break; }
                sw.RunCommand(CmdClose, "");
                if (SwUtil.OpenDocs(sw).Any(x => x.Visible && x.GetTitle() == t))
                {
                    keptOpen = t; // uzivatel dal Zrusit (nebo prikaz neprobehl): dal nezavirame
                    break;
                }
                closed++;
            }
            sw.ActivateDoc3(title, false, (int)swRebuildOnActivation_e.swDontRebuildActiveDoc, ref err);
            string msg = "Zavřeno " + closed + " " + Fmt.Plural(closed, "okno", "okna", "oken") + ", aktivní zůstává " + title + ".";
            if (keptOpen != null) msg += " Zavírání se zastavilo u " + keptOpen + " (zrušeno v dotazu na uložení).";
            if (skip.Count > 0) msg += " Ponecháno: " + string.Join("; ", skip.Select(s => s.Item1 + " (" + s.Item2 + ")")) + ".";
            return msg;
        }
    }
}

