// Cista logika bez SolidWorks a bez COM (port z SOLIDWROKS4Ai: logic.py, automations.py, index.html).
// Da se testovat samostatne (tests\LogicTests.cs).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace S4Ai
{
    /// <summary>Chyba s hlaskou pro uzivatele (ne programova chyba).</summary>
    public class UserError : Exception
    {
        public UserError(string msg) : base(msg) { }
    }

    public static class Fmt
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>Cislo cesky: desetinna carka, bez zbytecnych nul. Num(2.50) -> "2,5".</summary>
        public static string Num(double x, int dec = 2)
        {
            string s = x.ToString("F" + dec, Inv);
            if (s.Contains(".")) s = s.TrimEnd('0').TrimEnd('.');
            if (s == "-0") s = "0";
            return s.Replace(".", ",");
        }

        /// <summary>Objem barvy: pod 0,1 l v mililitrech (male dily by jinak ukazaly 0 l).</summary>
        public static string Liters(double l)
        {
            return l > 0 && l < 0.1 ? Num(l * 1000, 1) + " ml" : Num(l, 2) + " l";
        }

        public static string Plural(int n, string one, string few, string many)
        {
            return n == 1 ? one : (n >= 2 && n <= 4) ? few : many;
        }
    }

    // ------------------------------------------------------------------ barvy

    public static class Colors
    {
        /// <summary>Ladici palety: kazda je par odstinu, ktere k sobe sedi.</summary>
        public static readonly List<KeyValuePair<string, Tuple<string, string[]>>> Palettes = new List<KeyValuePair<string, Tuple<string, string[]>>>
        {
            P("zeme", "Zemitá", "#B2A78A", "#796D58", "#2E210B", "#685454", "#EED57A", "#EFEAE1"),
            P("technicka", "Technická šedá", "#2B3440", "#4A5868", "#7D8B99", "#B8C2CC", "#E3E7EB", "#E07B39"),
            P("nord", "Severská", "#2E3440", "#4C566A", "#5E81AC", "#88C0D0", "#D8DEE9", "#EBCB8B"),
            P("terakota", "Terakota", "#3D405B", "#81B29A", "#F2CC8F", "#E07A5F", "#F4F1DE", "#6B705C"),
        };

        static KeyValuePair<string, Tuple<string, string[]>> P(string key, string title, params string[] colors)
        {
            return new KeyValuePair<string, Tuple<string, string[]>>(key, Tuple.Create(title, colors));
        }

        public static string[] PaletteColors(string key)
        {
            foreach (var p in Palettes) if (p.Key == key) return p.Value.Item2;
            return Palettes[0].Value.Item2;
        }

        public static string PaletteTitle(string key)
        {
            foreach (var p in Palettes) if (p.Key == key) return p.Value.Item1;
            return key;
        }

        public static bool IsHex(string h)
        {
            if (h == null || h.Length != 7 || h[0] != '#') return false;
            for (int i = 1; i < 7; i++) if (!Uri.IsHexDigit(h[i])) return false;
            return true;
        }

        public static int[] HexToRgb(string h)
        {
            return new[] { Convert.ToInt32(h.Substring(1, 2), 16), Convert.ToInt32(h.Substring(3, 2), 16), Convert.ToInt32(h.Substring(5, 2), 16) };
        }

        public static string RgbToHex(int r, int g, int b)
        {
            return "#" + r.ToString("X2") + g.ToString("X2") + b.ToString("X2");
        }

        /// <summary>Hodnoty materialu pro SolidWorks: R, G, B, ambient, diffuse, specular, shininess, transparency, emission.</summary>
        public static double[] MaterialValues(int[] rgb)
        {
            return new double[] { rgb[0] / 255.0, rgb[1] / 255.0, rgb[2] / 255.0, 1, 1, .5, .4, 0, 0 };
        }

        public static int[] RgbOf(double[] values)
        {
            return new[] { (int)Math.Round(values[0] * 255), (int)Math.Round(values[1] * 255), (int)Math.Round(values[2] * 255) };
        }

        /// <summary>n barev: zamichane a cyklene, sousedni skupiny se lisi.</summary>
        public static List<int[]> Cycle(IList<string> hex, int n, Random rnd)
        {
            var list = hex.Select(HexToRgb).ToList();
            for (int i = list.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); var t = list[i]; list[i] = list[j]; list[j] = t; }
            var outp = new List<int[]>();
            for (int i = 0; i < n; i++) outp.Add(list[i % list.Count]);
            return outp;
        }

        // ---- OKLab (stejne jako scaleColors v index.html) ----

        static double ToLin(double c) { c /= 255; return c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4); }

        static int ToSrgb(double c)
        {
            double v = c <= .0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1 / 2.4) - .055;
            return (int)Math.Round(255 * Math.Min(1, Math.Max(0, v)), MidpointRounding.AwayFromZero);
        }

        static double Cbrt(double x) { return x < 0 ? -Math.Pow(-x, 1 / 3.0) : Math.Pow(x, 1 / 3.0); }

        public static double[] HexToLab(string h)
        {
            var rgb = HexToRgb(h);
            double r = ToLin(rgb[0]), g = ToLin(rgb[1]), b = ToLin(rgb[2]);
            double l = Cbrt(.4122214708 * r + .5363325363 * g + .0514459929 * b);
            double m = Cbrt(.2119034982 * r + .6806995451 * g + .1073969566 * b);
            double s = Cbrt(.0883024619 * r + .2817188376 * g + .6299787005 * b);
            return new[] { .2104542553 * l + .7936177850 * m - .0040720468 * s, 1.9779984951 * l - 2.4285922050 * m + .4505937099 * s,
                           .0259040371 * l + .7827717662 * m - .8086757660 * s };
        }

        public static string LabToHex(double[] lab)
        {
            double L = lab[0], A = lab[1], B = lab[2];
            double l = Math.Pow(L + .3963377774 * A + .2158037573 * B, 3);
            double m = Math.Pow(L - .1055613458 * A - .0638541728 * B, 3);
            double s = Math.Pow(L - .0894841775 * A - 1.2914855480 * B, 3);
            return RgbToHex(ToSrgb(4.0767416621 * l - 3.3077115913 * m + .2309699292 * s),
                            ToSrgb(-1.2684380046 * l + 2.6097574011 * m - .3413193965 * s),
                            ToSrgb(-.0041960863 * l - .7034186147 * m + 1.7076147010 * s));
        }

        /// <summary>Barva uprostred dvou barev (v OKLab), pro pridani kotvy doprostred prechodu.</summary>
        public static string Mid(string a, string b)
        {
            var x = HexToLab(a); var y = HexToLab(b);
            return LabToHex(new[] { (x[0] + y[0]) / 2, (x[1] + y[1]) / 2, (x[2] + y[2]) / 2 });
        }
    }

    /// <summary>Skala barev: prechod pres kotevni barvy v OKLab (plynuly, bez sedeho stredu).</summary>
    public class ColorScale
    {
        public const int MaxAnchors = 8;
        public List<string> Anchors = new List<string>();
        public int Count = 6;    // pocet odstinu 3..16
        public int Spread = 0;   // rozptyl svetlosti 0..30 %
        public int Sat = 100;    // sytost 30..130 %

        /// <summary>Predvolba jako skala: kotvy = barvy palety, pocet = jejich pocet, takze nahled je presne ta paleta.</summary>
        public static ColorScale FromPreset(string[] colors)
        {
            return new ColorScale { Anchors = colors.ToList(), Count = colors.Length, Spread = 0, Sat = 100 };
        }

        public ColorScale Clone()
        {
            return new ColorScale { Anchors = Anchors.ToList(), Count = Count, Spread = Spread, Sat = Sat };
        }

        public bool IsValid()
        {
            return Anchors != null && Anchors.Count >= 2 && Anchors.Count <= MaxAnchors && Anchors.All(Colors.IsHex)
                && Count >= 1 && Count <= 64 && Spread >= 0 && Spread <= 100 && Sat >= 0 && Sat <= 300;
        }

        /// <summary>Count barev rovnomerne po prechodu; sytost se nasobi, svetlost se strida 0 / + / -.</summary>
        public List<string> Generate()
        {
            var labs = Anchors.Select(Colors.HexToLab).ToList();
            int n = labs.Count - 1;
            var outp = new List<string>();
            int[] shift = { 0, 1, -1 };
            for (int i = 0; i < Count; i++)
            {
                double t = Count == 1 ? 0 : (double)i / (Count - 1) * n;
                int k = Math.Min(n - 1, (int)Math.Floor(t));
                double f = t - k;
                double[] lab = new double[3];
                for (int j = 0; j < 3; j++) lab[j] = labs[k][j] + (labs[k + 1][j] - labs[k][j]) * f;
                double L = Math.Min(.97, Math.Max(.05, lab[0] + shift[i % 3] * Spread / 100.0));
                outp.Add(Colors.LabToHex(new[] { L, lab[1] * Sat / 100.0, lab[2] * Sat / 100.0 }));
            }
            return outp;
        }

        /// <summary>Text pro ulozeni: "#A,#B,...|count|spread|sat".</summary>
        public string Serialize()
        {
            return string.Join(",", Anchors) + "|" + Count + "|" + Spread + "|" + Sat;
        }

        public static ColorScale Parse(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            var p = s.Split('|');
            if (p.Length != 4) return null;
            try
            {
                var sc = new ColorScale
                {
                    Anchors = p[0].Split(',').ToList(),
                    Count = int.Parse(p[1], CultureInfo.InvariantCulture),
                    Spread = int.Parse(p[2], CultureInfo.InvariantCulture),
                    Sat = int.Parse(p[3], CultureInfo.InvariantCulture)
                };
                return sc.IsValid() ? sc : null;
            }
            catch { return null; }
        }
    }

    // ------------------------------------------------------------------ skupiny pro barveni

    public class PartInfo
    {
        public string Id, File, Config, Top;
        public bool Instance; // instance pole nebo zrcadleni
    }

    public static class Grouping
    {
        /// <summary>Soucasti -> skupiny se stejnou barvou (port _group z automations.py).</summary>
        public static List<List<string>> GroupParts(IList<PartInfo> parts, bool partLevel, bool patterns, bool sameParts,
            bool bySubasm, ISet<string> mirrorFiles)
        {
            if (partLevel) { sameParts = true; bySubasm = false; } // jeden soubor dilu muze mit jen jednu barvu
            var patterned = new HashSet<string>();
            foreach (var p in parts)
            {
                if ((patterns && p.Instance) || mirrorFiles.Contains(p.File)) patterned.Add(p.File + "|" + p.Config);
            }
            var groups = new Dictionary<string, List<string>>();
            var order = new List<string>();
            foreach (var p in parts)
            {
                string key;
                if (bySubasm && p.Top != p.Id) key = "sub|" + p.Top;
                else if (sameParts || patterned.Contains(p.File + "|" + p.Config)) key = "file|" + p.File + "|" + p.Config;
                else key = "comp|" + p.Id;
                List<string> g;
                if (!groups.TryGetValue(key, out g)) { g = new List<string>(); groups[key] = g; order.Add(key); }
                g.Add(p.Id);
            }
            return order.Select(k => groups[k]).ToList();
        }

        /// <summary>Klic pro shodna telesa: objem, povrch a pocet ploch zaokrouhlene (instance pole a zrcadleni je maji stejne).</summary>
        public static string BodyKey(double volume, double area, int faces)
        {
            return Math.Round(volume * 1e9, 1).ToString(CultureInfo.InvariantCulture) + "|" +
                   Math.Round(area * 1e6, 2).ToString(CultureInfo.InvariantCulture) + "|" + faces;
        }

        /// <summary>bodies = (id, objem m3, povrch m2, pocet ploch) -> skupiny id v poradi prvniho vyskytu.</summary>
        public static List<List<string>> GroupBodies(IList<Tuple<string, double, double, int>> bodies, bool same)
        {
            var groups = new Dictionary<string, List<string>>();
            var order = new List<string>();
            foreach (var b in bodies)
            {
                string key = same ? "same|" + BodyKey(b.Item2, b.Item3, b.Item4) : "body|" + b.Item1;
                List<string> g;
                if (!groups.TryGetValue(key, out g)) { g = new List<string>(); groups[key] = g; order.Add(key); }
                g.Add(b.Item1);
            }
            return order.Select(k => groups[k]).ToList();
        }
    }

    // ------------------------------------------------------------------ nastroje

    public static class ToolsLogic
    {
        /// <summary>docs = (nazev, cesta); vrati (zavrit, preskocit (nazev, duvod)).</summary>
        public static void ClosePlan(IList<Tuple<string, string>> docs, string active, IEnumerable<string> referenced, bool closeRefs,
            out List<string> close, out List<Tuple<string, string>> skip)
        {
            close = new List<string>();
            skip = new List<Tuple<string, string>>();
            var refs = new HashSet<string>(referenced.Where(r => r != null).Select(r => r.ToLowerInvariant()));
            foreach (var d in docs)
            {
                if (d.Item1 == active) continue;
                if (!closeRefs && !string.IsNullOrEmpty(d.Item2) && refs.Contains(d.Item2.ToLowerInvariant()))
                    skip.Add(Tuple.Create(d.Item1, "používá ho aktivní sestava"));
                else close.Add(d.Item1);
            }
        }

        /// <summary>Litry = plocha x vrstvy / vyteznost x (1 + rezerva); nadoby zaokrouhlene nahoru.</summary>
        public static void PaintEstimate(double areaM2, double coverage, double layers, double reservePct, double canL,
            out double liters, out int cans)
        {
            if (coverage <= 0 || canL <= 0) throw new UserError("Výtěžnost i velikost nádoby musí být kladné.");
            liters = areaM2 * layers / coverage * (1 + reservePct / 100);
            cans = liters > 0 ? (int)Math.Ceiling(liters / canL - 1e-9) : 0;
        }

        /// <summary>Valcova plocha s normalou dovnitr (dira, ne cep) a prumerem pod limitem.</summary>
        public static bool IsSmallHole(bool isCylinder, bool inward, double diameterM, double limitMm)
        {
            return limitMm > 0 && isCylinder && inward && diameterM * 1000 < limitMm;
        }
    }

    // ------------------------------------------------------------------ vazby ve skici

    public static class Rel
    {
        public static readonly string[] Keys =
            { "horizontal", "vertical", "coincident", "midpoint", "parallel", "perpendicular", "collinear", "tangent", "equal", "concentric", "symmetric", "fixed" };

        public static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "horizontal", "Vodorovně" }, { "vertical", "Svisle" }, { "coincident", "Sjednotit / shodně" }, { "midpoint", "Ve středu" },
            { "parallel", "Rovnoběžně" }, { "perpendicular", "Kolmo" }, { "collinear", "Kolineárně" }, { "tangent", "Tečně" },
            { "equal", "Stejná délka / poloměr" }, { "concentric", "Soustředně" }, { "symmetric", "Symetricky" }, { "fixed", "Pevně" },
        };

        public static readonly Dictionary<string, string> Tips = new Dictionary<string, string>
        {
            { "horizontal", "Vodorovně: jedna čára = vodorovná. Dva body = ve stejné výšce." },
            { "vertical", "Svisle: jedna čára = svislá. Dva body = nad sebou." },
            { "coincident", "Sjednotit / shodně: dva body do jednoho, nebo bod na čáru či oblouk." },
            { "midpoint", "Ve středu: bod do středu čáry (klikni bod a čáru)." },
            { "parallel", "Rovnoběžně: dvě čáry." },
            { "perpendicular", "Kolmo: dvě čáry." },
            { "collinear", "Kolineárně: dvě čáry na jedné přímce." },
            { "tangent", "Tečně: oblouk a čára, nebo dva oblouky." },
            { "equal", "Stejně: dvě čáry stejně dlouhé, nebo dva oblouky se stejným poloměrem." },
            { "concentric", "Soustředně: oblouky (kružnice) se stejným středem, nebo oblouk a bod." },
            { "symmetric", "Symetricky: první kliknutá čára je osa, pak klikej dvojice entit." },
            { "fixed", "Pevně: entita se už nepohne (stačí kliknout jednu)." },
        };

        public static readonly string[] Modes = { "single", "pairs", "chain", "anchor" };

        public static readonly Dictionary<string, string> ModeNames = new Dictionary<string, string>
        {
            { "single", "Samostatně" }, { "pairs", "Po dvojicích" }, { "chain", "Neomezeně, řetězec" }, { "anchor", "Neomezeně, k prvnímu" },
        };

        public static readonly Dictionary<string, string> ModeTips = new Dictionary<string, string>
        {
            { "single", "Samostatně: každá kliknutá entita dostane vazbu sama (např. každá čára vodorovná)." },
            { "pairs", "Po dvojicích: A+B, pak C+D… Po každé dvojici se začíná znovu." },
            { "chain", "Řetězec: A+B, B+C, C+D… (třeba víc bodů vodorovně za sebou)." },
            { "anchor", "K prvnímu: A+B, A+C, A+D… (všechno k jedné entitě)." },
        };

        public static readonly Dictionary<string, string> KindCz = new Dictionary<string, string>
        {
            { "pt", "bod" }, { "line", "čára" }, { "arc", "oblouk" }, { "curve", "křivka" },
        };

        // swConstraintType_e (overeno v typove knihovne)
        public const int HORIZONTAL = 4, VERTICAL = 5, TANGENT = 6, PARALLEL = 7, PERPENDICULAR = 8, COINCIDENT = 9,
            CONCENTRIC = 10, SYMMETRIC = 11, ATMIDDLE = 12, SAMELENGTH = 14, FIXED = 17, HORIZPOINTS = 25, VERTPOINTS = 26,
            COLINEAR = 27, MERGEPOINTS = 42;

        /// <summary>Nazev pro ModelDoc2.SketchAddConstraints (vazba na vybrane entity, SolidWorks ji overi
        /// a hned vyresi jako v UI).</summary>
        public static string SgName(int code)
        {
            switch (code)
            {
                case HORIZONTAL: return "sgHORIZONTAL2D";
                case VERTICAL: return "sgVERTICAL2D";
                case TANGENT: return "sgTANGENT";
                case PARALLEL: return "sgPARALLEL";
                case PERPENDICULAR: return "sgPERPENDICULAR";
                case COINCIDENT: return "sgCOINCIDENT";
                case CONCENTRIC: return "sgCONCENTRIC";
                case SYMMETRIC: return "sgSYMMETRIC";
                case ATMIDDLE: return "sgATMIDDLE";
                case SAMELENGTH: return "sgSAMELENGTH";
                case FIXED: return "sgFIXED";
                case HORIZPOINTS: return "sgHORIZONTALPOINTS2D";
                case VERTPOINTS: return "sgVERTICALPOINTS2D";
                case COLINEAR: return "sgCOLINEAR";
                case MERGEPOINTS: return "sgMERGEPOINTS";
                default: return null;
            }
        }

        public static readonly HashSet<string> SingleOk =new HashSet<string> { "horizontal", "vertical", "fixed" };

        /// <summary>Vazba na jednu entitu (vodorovna cara, pevny prvek). -> konstanta nebo -1.</summary>
        public static int Single(string rel, string kind)
        {
            if ((rel == "horizontal" || rel == "vertical") && kind == "line") return rel == "horizontal" ? HORIZONTAL : VERTICAL;
            if (rel == "fixed") return FIXED;
            return -1;
        }

        /// <summary>Vazba mezi dvema entitami. -> konstanta, nebo -1 a duvod.</summary>
        public static int Pair(string rel, string k1, string k2, out string why)
        {
            why = null;
            bool pts = k1 == "pt" && k2 == "pt";
            bool hasPt = k1 == "pt" || k2 == "pt";
            bool hasArc = k1 == "arc" || k2 == "arc";
            switch (rel)
            {
                case "horizontal":
                case "vertical":
                    if (pts) return rel == "horizontal" ? HORIZPOINTS : VERTPOINTS;
                    why = "vodorovně/svisle spojí dva body; čáru vyber samotnou"; return -1;
                case "coincident":
                    if (pts) return MERGEPOINTS;
                    if (hasPt) return COINCIDENT;
                    why = "shodně potřebuje aspoň jeden bod"; return -1;
                case "midpoint":
                    if ((k1 == "pt" && k2 == "line") || (k1 == "line" && k2 == "pt")) return ATMIDDLE;
                    why = "ve středu = bod a čára"; return -1;
                case "parallel":
                case "perpendicular":
                case "collinear":
                    if (k1 == "line" && k2 == "line") return rel == "parallel" ? PARALLEL : rel == "perpendicular" ? PERPENDICULAR : COLINEAR;
                    why = "potřebuje dvě čáry"; return -1;
                case "tangent":
                    if (hasArc && !hasPt) return TANGENT;
                    why = "tečně = oblouk a čára nebo dva oblouky"; return -1;
                case "equal":
                    if (k1 == k2 && (k1 == "line" || k1 == "arc")) return SAMELENGTH;
                    why = "stejně = dvě čáry nebo dva oblouky"; return -1;
                case "concentric":
                    if (hasArc && (k1 == "arc" || k1 == "pt") && (k2 == "arc" || k2 == "pt")) return CONCENTRIC;
                    why = "soustředně = oblouky nebo oblouk a bod"; return -1;
                case "fixed":
                    why = "pevně se dává na jednu entitu"; return -1;
            }
            why = "neznámá vazba";
            return -1;
        }

        /// <summary>Nove vybrane klice (v poradi vyberu), ktere v predchozim snimku vyberu nebyly.</summary>
        public static List<string> SelectionDelta(IList<string> before, IList<string> now)
        {
            var old = new HashSet<string>(before);
            return now.Where(k => !old.Contains(k)).ToList();
        }
    }

    /// <summary>Akce parovani: single (k), pair (k1, k2), sym (k1, k2, osa), axis (k), error (k, duvod).</summary>
    public class RelAction
    {
        public string Kind, A, B, Axis, Why;
    }

    public class Slot
    {
        public string Label, What;
        public bool Anchor;
    }

    /// <summary>Rozhoduje, co spojit, kdyz uzivatel postupne klika na entity skici.
    /// single: kazda entita sama; pairs: A+B, C+D; chain: A+B, B+C; anchor: A+B, A+C. U symmetric je prvni entita osa.</summary>
    public class RelationPairer
    {
        public readonly string RelKey, Mode;
        string prevKey, prevKind, firstKey, axis;

        public RelationPairer(string rel, string mode)
        {
            RelKey = rel;
            // Samostatne jde jen vodorovne, svisle a pevne. Ostatni vazby potrebuji dve entity: prepnout na dvojice.
            Mode = mode == "single" && !Rel.SingleOk.Contains(rel) ? "pairs" : mode;
        }

        public List<RelAction> Feed(string key, string kind)
        {
            var r = new List<RelAction>();
            if (Mode == "single")
            {
                if (Rel.Single(RelKey, kind) >= 0) r.Add(new RelAction { Kind = "single", A = key });
                else r.Add(new RelAction { Kind = "error", A = key, Why = "samostatně jde jen vodorovně a svisle u čáry a pevně; tahle vazba potřebuje dvě entity" });
                return r;
            }
            if (RelKey == "symmetric")
            {
                if (axis == null)
                {
                    if (kind != "line") { r.Add(new RelAction { Kind = "error", A = key, Why = "osa symetrie musí být čára" }); return r; }
                    axis = key;
                    r.Add(new RelAction { Kind = "axis", A = key });
                    return r;
                }
                if (prevKey == null) { prevKey = key; prevKind = kind; return r; }
                string a = prevKey;
                prevKey = prevKind = null;
                r.Add(new RelAction { Kind = "sym", A = a, B = key, Axis = axis });
                return r;
            }
            if (Rel.Single(RelKey, kind) >= 0) { r.Add(new RelAction { Kind = "single", A = key }); return r; }
            if (prevKey == null) { prevKey = firstKey = key; prevKind = kind; return r; }
            if (key == prevKey) return r;
            if (Mode == "anchor") { r.Add(new RelAction { Kind = "pair", A = firstKey, B = key }); return r; }
            string p = prevKey;
            if (Mode == "chain") { prevKey = key; prevKind = kind; } else { prevKey = prevKind = null; }
            r.Add(new RelAction { Kind = "pair", A = p, B = key });
            return r;
        }

        public void Reset() { prevKey = prevKind = firstKey = axis = null; }

        /// <summary>Stav vyberu pro ukazatel: sloty A, B (u symetrie i osa) a co se ceka.</summary>
        public List<Slot> Stage(Func<string, string> kindOf, out string hint)
        {
            Func<string, string> name = k =>
            {
                string kd = k == null ? null : kindOf(k);
                string cz;
                return kd != null && Rel.KindCz.TryGetValue(kd, out cz) ? cz : "entita";
            };
            var s = new List<Slot>();
            if (RelKey == "symmetric")
            {
                s.Add(new Slot { Label = "osa", What = axis != null ? name(axis) : null });
                if (axis == null)
                {
                    s.Add(new Slot { Label = "A" }); s.Add(new Slot { Label = "B" });
                    hint = "Klikni na čáru, která bude osa symetrie.";
                    return s;
                }
                s.Add(new Slot { Label = "A", What = prevKey != null ? name(prevKey) : null });
                s.Add(new Slot { Label = "B" });
                hint = prevKey != null ? "Klikni na druhou entitu dvojice." : "Klikni na první entitu dvojice.";
                return s;
            }
            if (Mode == "single")
            {
                s.Add(new Slot { Label = "A" });
                hint = "Klikni na entitu, vazba se přidá hned.";
                return s;
            }
            if (Mode == "anchor" && firstKey != null)
            {
                s.Add(new Slot { Label = "A", What = name(firstKey), Anchor = true }); s.Add(new Slot { Label = "B" });
                hint = "První entita drží. Klikej na další, každá se spojí s ní.";
                return s;
            }
            if (prevKey != null)
            {
                s.Add(new Slot { Label = "A", What = name(prevKey) }); s.Add(new Slot { Label = "B" });
                hint = Mode == "chain" ? "Klikni na další entitu, řetěz pokračuje od poslední." : "Klikni na druhou entitu.";
                return s;
            }
            s.Add(new Slot { Label = "A" }); s.Add(new Slot { Label = "B" });
            hint = "Klikni na první entitu.";
            return s;
        }
    }
}
