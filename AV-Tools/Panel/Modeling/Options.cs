// Volby funkci. Kazda trida se umi nacist a ulozit do Settings, takze panel i tlacitka na pasu karet pouzivaji totez.
namespace S4Ai
{
    /// <summary>Spolecna paleta pro Barvy dilu z palety a Obarvit telesa.</summary>
    public class PaletteOpts
    {
        public string Key = "zeme";       // klic predvolby, nebo "custom:<nazev>"
        public ColorScale Scale;

        public static PaletteOpts Load()
        {
            var o = new PaletteOpts { Key = Settings.Get("palette.key", "zeme") };
            o.Scale = ColorScale.Parse(Settings.Get("palette.scale", null));
            if (o.Scale == null)
            {
                ColorScale custom;
                if (o.Key.StartsWith("custom:") && Settings.CustomPalettes().TryGetValue(o.Key.Substring(7), out custom)) o.Scale = custom;
                else { o.Key = "zeme"; o.Scale = ColorScale.FromPreset(Colors.PaletteColors("zeme")); }
            }
            return o;
        }

        public void Save()
        {
            Settings.Set("palette.key", Key);
            Settings.Set("palette.scale", Scale.Serialize());
        }

        public string Title
        {
            get { return Key.StartsWith("custom:") ? "★ " + Key.Substring(7) : Colors.PaletteTitle(Key); }
        }
    }

    public class ColorOpts
    {
        public string Level = "asm";      // asm = do sestavy (soucast), part = do dilu (plati vsude)
        public bool OnlyUncolored, SameParts = true, Patterns = true, BySubasm, SkipToolbox = true, SkipHidden = true;

        public static ColorOpts Load()
        {
            return new ColorOpts
            {
                Level = Settings.GetChoice("rc.level", "asm", "asm", "part"),
                OnlyUncolored = Settings.GetBool("rc.only_uncolored", false),
                SameParts = Settings.GetBool("rc.same_parts", true),
                Patterns = Settings.GetBool("rc.patterns", true),
                BySubasm = Settings.GetBool("rc.by_subasm", false),
                SkipToolbox = Settings.GetBool("rc.skip_toolbox", true),
                SkipHidden = Settings.GetBool("rc.skip_hidden", true),
            };
        }

        public void Save()
        {
            Settings.Set("rc.level", Level);
            Settings.SetBool("rc.only_uncolored", OnlyUncolored);
            Settings.SetBool("rc.same_parts", SameParts);
            Settings.SetBool("rc.patterns", Patterns);
            Settings.SetBool("rc.by_subasm", BySubasm);
            Settings.SetBool("rc.skip_toolbox", SkipToolbox);
            Settings.SetBool("rc.skip_hidden", SkipHidden);
        }
    }

    public class BodyOpts
    {
        public string BodyType = "solid"; // solid / surface
        public bool OnlyUncolored, SameBodies = true, SkipHidden = true;

        public static BodyOpts Load()
        {
            return new BodyOpts
            {
                BodyType = Settings.GetChoice("cb.body_type", "solid", "solid", "surface"),
                OnlyUncolored = Settings.GetBool("cb.only_uncolored", false),
                SameBodies = Settings.GetBool("cb.same_bodies", true),
                SkipHidden = Settings.GetBool("cb.skip_hidden", true),
            };
        }

        public void Save()
        {
            Settings.Set("cb.body_type", BodyType);
            Settings.SetBool("cb.only_uncolored", OnlyUncolored);
            Settings.SetBool("cb.same_bodies", SameBodies);
            Settings.SetBool("cb.skip_hidden", SkipHidden);
        }
    }

    public class BrushOpts
    {
        public string Target = "face";    // face / part / component
        public string FaceLevel = "part"; // part / asm (jen v sestave)
        public string Color = "#D97757";

        public static BrushOpts Load()
        {
            string c = Settings.Get("brush.color", "#D97757");
            return new BrushOpts
            {
                Target = Settings.GetChoice("brush.target", "face", "face", "part", "component"),
                FaceLevel = Settings.GetChoice("brush.face_level", "part", "part", "asm"),
                Color = Colors.IsHex(c) ? c.ToUpperInvariant() : "#D97757",
            };
        }

        public void Save()
        {
            Settings.Set("brush.target", Target);
            Settings.Set("brush.face_level", FaceLevel);
            Settings.Set("brush.color", Color);
        }

        public BrushOpts Clone() { return (BrushOpts)MemberwiseClone(); }
    }

    public class PaintOpts
    {
        public string Empty = "msg";      // msg = upozornit, whole = cely dil
        public double HolesMm = 0;
        public bool SaveProp = true;
        public string PropName = "Plocha pro lakování";
        public bool Estimate;
        public double Coverage = 8, Layers = 2, Reserve = 10, Can = 1;

        public static PaintOpts Load()
        {
            string name = Settings.Get("pa.prop_name", "Plocha pro lakování");
            return new PaintOpts
            {
                Empty = Settings.GetChoice("pa.empty", "msg", "msg", "whole"),
                HolesMm = Settings.GetNum("pa.holes_mm", 0, 0, 10000),
                SaveProp = Settings.GetBool("pa.save_prop", true),
                PropName = string.IsNullOrWhiteSpace(name) || name.Length > 60 ? "Plocha pro lakování" : name,
                Estimate = Settings.GetBool("pa.estimate", false),
                Coverage = Settings.GetNum("pa.coverage", 8, 0.1, 1000),
                Layers = Settings.GetNum("pa.layers", 2, 1, 20),
                Reserve = Settings.GetNum("pa.reserve", 10, 0, 300),
                Can = Settings.GetNum("pa.can", 1, 0.05, 1000),
            };
        }

        public void Save()
        {
            Settings.Set("pa.empty", Empty);
            Settings.SetNum("pa.holes_mm", HolesMm);
            Settings.SetBool("pa.save_prop", SaveProp);
            Settings.Set("pa.prop_name", PropName);
            Settings.SetBool("pa.estimate", Estimate);
            Settings.SetNum("pa.coverage", Coverage);
            Settings.SetNum("pa.layers", Layers);
            Settings.SetNum("pa.reserve", Reserve);
            Settings.SetNum("pa.can", Can);
        }
    }

    public class RelOpts
    {
        public string Relation = "horizontal";
        public string Pairing = "single";

        public static RelOpts Load()
        {
            return new RelOpts
            {
                Relation = Settings.GetChoice("rel.relation", "horizontal", Rel.Keys),
                Pairing = Settings.GetChoice("rel.pairing", "single", Rel.Modes),
            };
        }

        public void Save()
        {
            Settings.Set("rel.relation", Relation);
            Settings.Set("rel.pairing", Pairing);
        }
    }
}
