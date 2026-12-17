using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using AvTools;

internal static class AvPreferences
{
    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string Roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    static readonly string Folder = Path.Combine(Local, "AV Tools");
    static readonly string FilePath = Path.Combine(Folder, "preferences.xml");
    static readonly string PendingPath = Path.Combine(Folder, "pending-import.xml");
    static XmlDocument preferences;
    static bool initialized;
    internal static string ImportError { get; private set; }
    static string PendingWheelPath { get { return Path.Combine(Local, "AV-SW", "pending-wheel.txt"); } }

    // Apply the package at process startup, before modeling and navigation load their own cached options.
    internal static void Initialize()
    {
        if (initialized) return;
        initialized = true;
        if (File.Exists(PendingPath))
        {
            try
            {
                ApplyPackage(ReadPackage(PendingPath));
                File.Delete(PendingPath);
            }
            catch (Exception exception) { ImportError = exception.Message; }
        }
        try
        {
            preferences = File.Exists(FilePath) ? ReadXml(FilePath) : NewXml("preferences");
            if (preferences.DocumentElement.Name != "preferences")
                throw new InvalidDataException("Neplatný formát předvoleb AV Tools.");
        }
        catch (Exception exception)
        {
            ImportError = exception.Message;
            preferences = NewXml("preferences");
        }
    }

    static XmlDocument ReadXml(string path)
    {
        using (var stream = File.OpenRead(path)) return ReadXml(stream);
    }

    static XmlDocument ReadXml(Stream stream)
    {
        var document = new XmlDocument { XmlResolver = null };
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 64 * 1024 * 1024
        };
        using (var reader = XmlReader.Create(stream, settings)) document.Load(reader);
        return document;
    }

    static XmlDocument NewXml(string name)
    {
        var document = new XmlDocument();
        document.AppendChild(document.CreateElement(name));
        return document;
    }

    static XmlElement Find(string kind, string key)
    {
        Initialize();
        return preferences.DocumentElement.ChildNodes.OfType<XmlElement>()
            .FirstOrDefault(element => element.Name == kind && element.GetAttribute("key") == key);
    }

    static XmlElement Set(string kind, string key)
    {
        var element = Find(kind, key);
        if (element != null) return element;
        element = preferences.CreateElement(kind);
        element.SetAttribute("key", key);
        preferences.DocumentElement.AppendChild(element);
        return element;
    }

    static string Value(string key, string fallback)
    {
        var element = Find("option", key);
        return element == null ? fallback : element.InnerText;
    }

    internal static bool DefaultCaps { get { return Value("caps", "0") == "1"; } }
    internal static bool JumpToSelection { get { return Value("jumpToSelection", "1") == "1"; } }

    internal static string TitleDefault(string key)
    {
        return Value("title." + key, key == "Vyhotovil" ? "Albert Vychodil" : "");
    }

    internal static void SaveDefaults(bool caps, bool jump, IDictionary<string, string> title)
    {
        Set("option", "caps").InnerText = caps ? "1" : "0";
        Set("option", "jumpToSelection").InnerText = jump ? "1" : "0";
        foreach (var field in title)
            Set("option", "title." + field.Key).InnerText = field.Value.Trim();
        SaveXml(preferences, FilePath);
    }

    internal static string[] RecipeDefaults(Recipe recipe)
    {
        var element = Find("recipe", recipe.Category + "|" + recipe.Name);
        if (element == null || element.GetAttribute("pattern") != recipe.Pattern) return null;
        var values = element.ChildNodes.OfType<XmlElement>().Select(x => x.InnerText).ToArray();
        return values.Length == recipe.Fields.Length && recipe.Validate(values) == null ? values : null;
    }

    internal static void SaveRecipeDefaults(Recipe recipe, string[] values)
    {
        if (values.Length != recipe.Fields.Length || recipe.Validate(values) != null)
            throw new ArgumentException("Před uložením doplň platné hodnoty předpisu.");
        var element = Set("recipe", recipe.Category + "|" + recipe.Name);
        element.RemoveAll();
        element.SetAttribute("key", recipe.Category + "|" + recipe.Name);
        element.SetAttribute("pattern", recipe.Pattern);
        foreach (string value in values)
        {
            var field = preferences.CreateElement("value");
            field.InnerText = value;
            element.AppendChild(field);
        }
        SaveXml(preferences, FilePath);
    }

    static void SaveXml(XmlDocument document, string path)
    {
        using (var stream = new MemoryStream())
        {
            document.Save(stream);
            WriteAtomic(path, stream.ToArray());
        }
    }

    static void WriteAtomic(string path, byte[] contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temporary, contents);
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    // Only application-owned preference files are eligible, never arbitrary paths from the package.
    static readonly string[] FixedFiles = {
        "drawing/preferences.xml", "drawing/generator-v1.txt", "drawing/favorites.txt",
        "drawing/AutoDrawingProfile.txt", "modeling/modeling.txt", "navigation/navigation.ini"
    };

    static string Destination(string name)
    {
        if (name == "navigation/reverse-wheel.txt") return PendingWheelPath;
        if (FixedFiles.Contains(name, StringComparer.Ordinal))
        {
            string file = name.Substring(name.IndexOf('/') + 1);
            if (name.StartsWith("drawing/")) return Path.Combine(Folder, file);
            if (name.StartsWith("modeling/")) return Path.Combine(Roaming, "AV-Tools", file);
            return Path.Combine(Local, "AV-SW", file);
        }
        const string prefix = "drawing/FavoriteSets/";
        if (name.StartsWith(prefix, StringComparison.Ordinal))
        {
            string file = name.Substring(prefix.Length);
            if (file.Length > 0 && file.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
                file.EndsWith(".avset", StringComparison.OrdinalIgnoreCase) && Path.GetFileName(file) == file)
                return Path.Combine(Folder, "FavoriteSets", file);
        }
        return null;
    }

    static void AppendFile(XmlDocument document, string name, byte[] content)
    {
        var element = document.CreateElement("file");
        element.SetAttribute("name", name);
        element.InnerText = Convert.ToBase64String(content);
        document.DocumentElement.AppendChild(element);
    }

    internal static void Export(string path, bool? reverseWheel = null)
    {
        Initialize();
        var package = NewXml("av-tools-settings");
        package.DocumentElement.SetAttribute("version", "1");
        if (reverseWheel.HasValue)
            AppendFile(package, "navigation/reverse-wheel.txt", Encoding.UTF8.GetBytes(reverseWheel.Value ? "1" : "0"));
        foreach (string name in FixedFiles)
        {
            if (name == "navigation/navigation.ini")
            {
                var settings = NavigationSettings.Load();
                AppendFile(package, name, Encoding.UTF8.GetBytes(String.Join(Environment.NewLine, new[] {
                    "Enabled=" + settings.Enabled,
                    "Sensitivity=" + settings.Sensitivity,
                    "ClickTolerance=" + settings.ClickTolerance
                })));
                continue;
            }
            string source = Destination(name);
            if (name.StartsWith("modeling/") && !File.Exists(source))
                source = Path.Combine(Roaming, "S4AiAddIn", "settings.txt");
            if (File.Exists(source)) AppendFile(package, name, File.ReadAllBytes(source));
            else if (name == "drawing/preferences.xml")
            {
                using (var stream = new MemoryStream())
                {
                    preferences.Save(stream);
                    AppendFile(package, name, stream.ToArray());
                }
            }
            else if (name == "drawing/AutoDrawingProfile.txt")
                AppendFile(package, name, Encoding.UTF8.GetBytes("0"));
        }
        var sets = Path.Combine(Folder, "FavoriteSets");
        if (Directory.Exists(sets))
            foreach (string source in Directory.GetFiles(sets, "*.avset"))
                AppendFile(package, "drawing/FavoriteSets/" + Path.GetFileName(source), File.ReadAllBytes(source));
        SaveXml(package, path);
    }

    static Dictionary<string, byte[]> ReadPackage(string path)
    {
        var document = ReadXml(path);
        if (document.DocumentElement.Name != "av-tools-settings" || document.DocumentElement.GetAttribute("version") != "1")
            throw new InvalidDataException("Tento soubor není podporovaná záloha AV Tools.");
        var result = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        foreach (XmlNode node in document.DocumentElement.ChildNodes)
        {
            var element = node as XmlElement;
            if (element == null) continue;
            string name = element.GetAttribute("name");
            string target = Destination(name);
            if (element.Name != "file" || target == null || result.ContainsKey(target))
                throw new InvalidDataException("Neplatný soubor předvoleb v záloze.");
            byte[] content = Convert.FromBase64String(element.InnerText);
            if (content.Length > 16 * 1024 * 1024)
                throw new InvalidDataException("Soubor předvoleb je příliš velký.");
            if (target == FilePath)
            {
                using (var stream = new MemoryStream(content))
                    if (ReadXml(stream).DocumentElement.Name != "preferences")
                        throw new InvalidDataException("Neplatné předvolby AV Tools.");
            }
            if (target == PendingWheelPath && Encoding.UTF8.GetString(content) != "1" && Encoding.UTF8.GetString(content) != "0")
                throw new InvalidDataException("Neplatné nastavení kolečka myši.");
            result.Add(target, content);
        }
        if (result.Count == 0) throw new InvalidDataException("Záloha neobsahuje žádné předvolby.");
        return result;
    }

    internal static void ScheduleImport(string path)
    {
        Initialize();
        ReadPackage(path);
        WriteAtomic(PendingPath, File.ReadAllBytes(path));
    }

    internal static bool? ImportedReverseWheel()
    {
        return File.Exists(PendingWheelPath) ? (bool?)(File.ReadAllText(PendingWheelPath) == "1") : null;
    }

    internal static void ConfirmReverseWheel()
    {
        if (File.Exists(PendingWheelPath)) File.Delete(PendingWheelPath);
    }

    static void ApplyPackage(Dictionary<string, byte[]> files)
    {
        var backups = new Dictionary<string, byte[]>();
        foreach (var file in files)
            backups.Add(file.Key, File.Exists(file.Key) ? File.ReadAllBytes(file.Key) : null);
        var changed = new List<string>();
        try
        {
            foreach (var file in files)
            {
                WriteAtomic(file.Key, file.Value);
                changed.Add(file.Key);
            }
        }
        catch
        {
            foreach (string file in changed)
            {
                if (backups[file] == null) File.Delete(file);
                else WriteAtomic(file, backups[file]);
            }
            throw;
        }
    }
}
