// Nastaveni (volby karet, vlastni palety, ulozene barvy) v %APPDATA%\AV-Tools\modeling.txt, radky klic=hodnota.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace S4Ai
{
    public static class Settings
    {
        static readonly string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AV-Tools", "modeling.txt");
        static Dictionary<string, string> data;

        static Dictionary<string, string> Data
        {
            get
            {
                if (data != null) return data;
                data = new Dictionary<string, string>();
                try
                {
                    // Seed once from S4Ai without writing to the legacy profile.
                    string source = File.Exists(FilePath) ? FilePath : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "S4AiAddIn", "settings.txt");
                    if (File.Exists(source))
                        foreach (var line in File.ReadAllLines(source, Encoding.UTF8))
                        {
                            int i = line.IndexOf('=');
                            if (i > 0) data[line.Substring(0, i)] = Unescape(line.Substring(i + 1));
                        }
                }
                catch { }
                return data;
            }
        }

        static string Escape(string s) { return s.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\r", ""); }

        static string Unescape(string s)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length) { i++; sb.Append(s[i] == 'n' ? '\n' : s[i]); }
                else sb.Append(s[i]);
            }
            return sb.ToString();
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllLines(FilePath, Data.OrderBy(k => k.Key).Select(k => k.Key + "=" + Escape(k.Value)), Encoding.UTF8);
            }
            catch { }
        }

        public static string Get(string key, string def)
        {
            string v;
            return Data.TryGetValue(key, out v) ? v : def;
        }

        public static void Set(string key, string value)
        {
            Data[key] = value ?? "";
            Save();
        }

        public static bool GetBool(string key, bool def)
        {
            string v = Get(key, null);
            return v == null ? def : v == "1";
        }

        public static void SetBool(string key, bool v) { Set(key, v ? "1" : "0"); }

        public static double GetNum(string key, double def, double min, double max)
        {
            double v;
            return double.TryParse(Get(key, null), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= min && v <= max ? v : def;
        }

        public static void SetNum(string key, double v) { Set(key, v.ToString(CultureInfo.InvariantCulture)); }

        public static string GetChoice(string key, string def, params string[] allowed)
        {
            string v = Get(key, def);
            return allowed.Contains(v) ? v : def;
        }

        // ---- vlastni palety: "palette.custom.<nazev>" = serializovana skala ----

        public static Dictionary<string, ColorScale> CustomPalettes()
        {
            var outp = new Dictionary<string, ColorScale>();
            foreach (var kv in Data.Where(k => k.Key.StartsWith("palette.custom.")).OrderBy(k => k.Key))
            {
                var sc = ColorScale.Parse(kv.Value);
                if (sc != null) outp[kv.Key.Substring(15)] = sc;
            }
            return outp;
        }

        public static void SaveCustomPalette(string name, ColorScale sc) { Set("palette.custom." + name, sc.Serialize()); }

        public static void DeleteCustomPalette(string name)
        {
            Data.Remove("palette.custom." + name);
            Save();
        }

        // ---- ulozene barvy stetce (max 32), sdilene ----

        public const int MaxSavedColors = 32;

        public static List<string> SavedColors()
        {
            return Get("colors.saved", "").Split(',').Where(Colors.IsHex).Take(MaxSavedColors).ToList();
        }

        public static void SetSavedColors(IEnumerable<string> colors)
        {
            Set("colors.saved", string.Join(",", colors.Where(Colors.IsHex).Distinct().Take(MaxSavedColors)));
        }
    }
}
