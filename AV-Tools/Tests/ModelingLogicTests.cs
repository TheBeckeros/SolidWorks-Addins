// Testy ciste logiky (bez SolidWorks). Spusteni: .\build.ps1 -Tests
using System;
using System.Collections.Generic;
using System.Linq;
using S4Ai;

static class LogicTests
{
    static int failed, passed;

    static void Eq<T>(T actual, T expected, string what)
    {
        if (EqualityComparer<T>.Default.Equals(actual, expected)) passed++;
        else { failed++; Console.WriteLine("FAIL " + what + ": " + actual + " != " + expected); }
    }

    static void True(bool c, string what) { Eq(c, true, what); }

    static int Main()
    {
        // Fmt
        Eq(Fmt.Num(2.50), "2,5", "num 2.5");
        Eq(Fmt.Num(-0.001), "0", "num -0");
        Eq(Fmt.Num(1234.5678, 1), "1234,6", "num dec1");
        Eq(Fmt.Liters(0.00077), "0,8 ml", "liters ml");
        Eq(Fmt.Liters(2.2), "2,2 l", "liters l");
        Eq(Fmt.Plural(1, "a", "b", "c") + Fmt.Plural(3, "a", "b", "c") + Fmt.Plural(5, "a", "b", "c"), "abc", "plural");

        // Skala: predvolba vrati presne svoje barvy (OKLab tam a zpet)
        foreach (var p in Colors.Palettes)
        {
            var sc = ColorScale.FromPreset(p.Value.Item2);
            var got = sc.Generate();
            for (int i = 0; i < got.Count; i++)
            {
                var a = Colors.HexToRgb(got[i]); var b = Colors.HexToRgb(p.Value.Item2[i]);
                True(Math.Abs(a[0] - b[0]) <= 1 && Math.Abs(a[1] - b[1]) <= 1 && Math.Abs(a[2] - b[2]) <= 1, "preset " + p.Key + " " + i + " " + got[i]);
            }
        }
        var s2 = new ColorScale { Anchors = new List<string> { "#000000", "#FFFFFF" }, Count = 3, Spread = 0, Sat = 100 };
        var g2 = s2.Generate();
        Eq(g2.Count, 3, "scale count");
        Eq(g2[0], "#000000", "scale first");
        Eq(g2[2], "#F5F5F5", "scale last (svetlost max 0,97 jako v originalu)");
        Eq(ColorScale.Parse(s2.Serialize()).Serialize(), s2.Serialize(), "scale roundtrip");
        Eq(ColorScale.Parse("bad"), null, "scale parse bad");
        Eq(Colors.Cycle(new[] { "#000000", "#FFFFFF" }, 5, new Random(1)).Count, 5, "cycle n");

        // Skupiny dilu
        var parts = new List<PartInfo>
        {
            new PartInfo { Id = "a-1", File = "a", Config = "c", Top = "a-1" },
            new PartInfo { Id = "a-2", File = "a", Config = "c", Top = "a-2" },
            new PartInfo { Id = "b-1", File = "b", Config = "c", Top = "sub-1" },
            new PartInfo { Id = "p-1", File = "p", Config = "c", Top = "p-1", Instance = true },
            new PartInfo { Id = "p-2", File = "p", Config = "c", Top = "p-2" },
        };
        var none = new HashSet<string>();
        Eq(Grouping.GroupParts(parts, false, true, true, false, none).Count, 3, "same parts");
        Eq(Grouping.GroupParts(parts, false, true, false, false, none).Count, 4, "patterns only");
        Eq(Grouping.GroupParts(parts, false, false, false, false, none).Count, 5, "each comp");
        Eq(Grouping.GroupParts(parts, false, false, true, true, none).Count, 3, "by subasm");
        Eq(Grouping.GroupParts(parts, true, false, false, true, none).Count, 3, "part level forces same parts");

        var bodies = new List<Tuple<string, double, double, int>>
        {
            Tuple.Create("T1", 1e-6, 6e-4, 6), Tuple.Create("T2", 1.00000001e-6, 6e-4, 6), Tuple.Create("T3", 2e-6, 8e-4, 6)
        };
        Eq(Grouping.GroupBodies(bodies, true).Count, 2, "same bodies");
        Eq(Grouping.GroupBodies(bodies, false).Count, 3, "each body");

        // Zavrit ostatni
        List<string> close; List<Tuple<string, string>> skip;
        ToolsLogic.ClosePlan(new[] { Tuple.Create("ASM", "c:\\x\\asm.sldasm"), Tuple.Create("P1", "C:\\X\\P1.SLDPRT"), Tuple.Create("P2", "c:\\x\\p2.sldprt") }.ToList(),
            "ASM", new[] { "c:\\x\\p1.sldprt" }, false, out close, out skip);
        Eq(string.Join(",", close), "P2", "close plan");
        Eq(skip.Count, 1, "close skip");
        ToolsLogic.ClosePlan(new[] { Tuple.Create("ASM", ""), Tuple.Create("P1", "c:\\x\\p1.sldprt") }.ToList(), "ASM", new[] { "c:\\x\\p1.sldprt" }, true, out close, out skip);
        Eq(close.Count, 1, "close refs");

        // Barva
        double l; int cans;
        ToolsLogic.PaintEstimate(8, 8, 2, 10, 1, out l, out cans);
        True(Math.Abs(l - 2.2) < 1e-9, "liters");
        Eq(cans, 3, "cans");
        ToolsLogic.PaintEstimate(4, 8, 2, 0, 1, out l, out cans);
        Eq(cans, 1, "cans exact");
        True(ToolsLogic.IsSmallHole(true, true, 0.005, 6), "small hole");
        True(!ToolsLogic.IsSmallHole(true, false, 0.005, 6), "pin is not hole");
        True(!ToolsLogic.IsSmallHole(true, true, 0.005, 0), "limit 0");

        // Vazby
        string why;
        Eq(Rel.Single("horizontal", "line"), Rel.HORIZONTAL, "single h");
        Eq(Rel.Single("horizontal", "pt"), -1, "single h pt");
        Eq(Rel.Pair("horizontal", "pt", "pt", out why), Rel.HORIZPOINTS, "pair h pts");
        Eq(Rel.Pair("coincident", "pt", "pt", out why), Rel.MERGEPOINTS, "merge");
        Eq(Rel.Pair("coincident", "pt", "arc", out why), Rel.COINCIDENT, "coincident pt arc");
        Eq(Rel.Pair("tangent", "line", "arc", out why), Rel.TANGENT, "tangent");
        Eq(Rel.Pair("tangent", "line", "line", out why), -1, "tangent lines");
        Eq(Rel.Pair("concentric", "pt", "arc", out why), Rel.CONCENTRIC, "concentric");
        Eq(Rel.Pair("equal", "line", "arc", out why), -1, "equal mixed");
        foreach (var k in Rel.Keys)
            foreach (var kinds in new[] { new[] { "line", "line" }, new[] { "pt", "pt" }, new[] { "pt", "line" }, new[] { "line", "arc" }, new[] { "arc", "arc" }, new[] { "pt", "arc" } })
            {
                int code = Rel.Pair(k, kinds[0], kinds[1], out why);
                True(code < 0 || Rel.SgName(code) != null, "sg name " + k + " " + kinds[0] + "-" + kinds[1]);
            }
        True(Rel.SgName(Rel.HORIZONTAL) == "sgHORIZONTAL2D" && Rel.SgName(Rel.FIXED) == "sgFIXED" && Rel.SgName(Rel.SYMMETRIC) == "sgSYMMETRIC", "sg single");

        var pr = new RelationPairer("parallel", "single");
        Eq(pr.Mode, "pairs", "single -> pairs");
        Eq(pr.Feed("a", "line").Count, 0, "pairs first");
        var act = pr.Feed("b", "line");
        Eq(act[0].Kind + act[0].A + act[0].B, "pairab", "pairs second");
        Eq(pr.Feed("c", "line").Count, 0, "pairs restart");

        pr = new RelationPairer("parallel", "chain");
        pr.Feed("a", "line"); pr.Feed("b", "line");
        act = pr.Feed("c", "line");
        Eq(act[0].A + act[0].B, "bc", "chain");

        pr = new RelationPairer("parallel", "anchor");
        pr.Feed("a", "line"); pr.Feed("b", "line");
        act = pr.Feed("c", "line");
        Eq(act[0].A + act[0].B, "ac", "anchor");

        pr = new RelationPairer("symmetric", "pairs");
        Eq(pr.Feed("p", "pt")[0].Kind, "error", "sym axis must be line");
        Eq(pr.Feed("ax", "line")[0].Kind, "axis", "sym axis");
        pr.Feed("a", "pt");
        act = pr.Feed("b", "pt");
        Eq(act[0].Kind + act[0].A + act[0].B + act[0].Axis, "symabax", "sym pair");

        pr = new RelationPairer("horizontal", "pairs");
        Eq(pr.Feed("l", "line")[0].Kind, "single", "h line single in pairs");
        string hint;
        var slots = pr.Stage(k => "pt", out hint);
        Eq(slots.Count, 2, "stage slots");

        Eq(string.Join(",", Rel.SelectionDelta(new[] { "a", "b" }, new[] { "a", "b", "c" })), "c", "delta");

        Console.WriteLine("Testy: " + passed + " OK, " + failed + " chyb.");
        return failed == 0 ? 0 : 1;
    }
}
