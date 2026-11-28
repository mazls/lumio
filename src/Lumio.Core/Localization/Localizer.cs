using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Lumio.Core.Localization;

/// <summary>A language Lumio can show: built in (German, English) or a translation file the user added.</summary>
public sealed record LanguageInfo(string Code, string Name, bool IsBuiltIn, string? FilePath = null)
{
    public override string ToString() => Name;
}

/// <summary>
/// UI texts in several languages. Each language is a JSON file
/// (<c>{"language": {"code": "fr", "name": "Français"}, "strings": {"Key": "Text", ...}}</c>).
/// German and English are built in; files in <see cref="CustomFolder"/> add or override languages.
/// A missing text falls back to English, then German, then the key itself.
/// </summary>
public sealed class Localizer : INotifyPropertyChanged
{
    public const string Auto = "auto";
    private const string FallbackCode = "en";

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        // Keep umlauts and accents readable for translators
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly object _lock = new();
    private Dictionary<string, Dictionary<string, string>> _tables = new(StringComparer.OrdinalIgnoreCase);
    private List<LanguageInfo> _languages = [];
    private Dictionary<string, string> _current = new();
    private string _currentCode = FallbackCode;

    public static Localizer Instance { get; } = new();

    private Localizer()
    {
        CustomFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Lumio", "Languages");
        Reload();
        Apply(Auto);
    }

    /// <summary>Folder for user translations; files placed here are picked up at start and on import.</summary>
    public string CustomFolder { get; set; }

    /// <summary>Code of the language in use (e.g. "de").</summary>
    public string CurrentCode => _currentCode;

    /// <summary>All languages that can be selected, built-in ones first.</summary>
    public IReadOnlyList<LanguageInfo> Languages
    {
        get { lock (_lock) return _languages.ToList(); }
    }

    /// <summary>Raised after the language changed (UI code that sets texts itself refreshes them here).</summary>
    public event EventHandler? LanguageChanged;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Text for <paramref name="key"/> in the current language (bindable indexer).</summary>
    public string this[string key] => Get(key);

    public string Get(string key)
    {
        lock (_lock)
        {
            if (_current.TryGetValue(key, out var text))
                return text;
            if (_tables.TryGetValue(FallbackCode, out var en) && en.TryGetValue(key, out text))
                return text;
            if (_tables.TryGetValue("de", out var de) && de.TryGetValue(key, out text))
                return text;
        }
        return key;
    }

    /// <summary>The text of <paramref name="key"/> in every loaded language (e.g. to recognize an untouched default).</summary>
    public IReadOnlyCollection<string> AllTranslations(string key)
    {
        lock (_lock)
            return _tables.Values.Select(t => t.GetValueOrDefault(key)).OfType<string>().ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>Formatted text, e.g. <c>Format("Status.CameraReady", name)</c> for "{0} bereit".</summary>
    public string Format(string key, params object?[] args)
    {
        var pattern = Get(key);
        try
        {
            return string.Format(CultureInfo.CurrentCulture, pattern, args);
        }
        catch (FormatException)
        {
            // A broken placeholder in a user translation must not crash the booth
            return pattern;
        }
    }

    /// <summary>Switches the language; <see cref="Auto"/> picks the system language (German, otherwise English).</summary>
    public void Apply(string? code)
    {
        var resolved = Resolve(code);
        lock (_lock)
        {
            _currentCode = resolved;
            _current = _tables.TryGetValue(resolved, out var table) ? table : new Dictionary<string, string>();
        }

        try
        {
            var culture = CultureInfo.GetCultureInfo(resolved);
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }
        catch (CultureNotFoundException)
        {
            // Custom language code without a .NET culture: texts still work
        }

        // "Item[]" is how WPF and Avalonia learn that every indexer binding changed
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentCode)));
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    private string Resolve(string? code)
    {
        lock (_lock)
        {
            if (!string.IsNullOrWhiteSpace(code) && !string.Equals(code, Auto, StringComparison.OrdinalIgnoreCase)
                && _tables.ContainsKey(code))
                return _tables.Keys.First(k => string.Equals(k, code, StringComparison.OrdinalIgnoreCase));

            // System language when Lumio has it (built-in or a user translation), otherwise English
            var system = CultureInfo.InstalledUICulture.TwoLetterISOLanguageName;
            var current = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            foreach (var candidate in new[] { current, system })
            {
                var match = _tables.Keys.FirstOrDefault(k => string.Equals(k, candidate, StringComparison.OrdinalIgnoreCase));
                if (match is not null)
                    return match;
            }
            return FallbackCode;
        }
    }

    /// <summary>Loads the built-in languages and all translation files of <see cref="CustomFolder"/>.</summary>
    public void Reload()
    {
        var tables = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var languages = new List<LanguageInfo>();

        var assembly = typeof(Localizer).Assembly;
        foreach (var resource in assembly.GetManifestResourceNames().Where(n => n.EndsWith(".json", StringComparison.Ordinal) && n.Contains(".Localization.", StringComparison.Ordinal)).OrderBy(n => n))
        {
            using var stream = assembly.GetManifestResourceStream(resource);
            if (stream is not null && TryParse(stream, out var code, out var name, out var strings))
            {
                tables[code] = strings;
                languages.Add(new LanguageInfo(code, name, IsBuiltIn: true));
            }
        }

        try
        {
            if (Directory.Exists(CustomFolder))
            {
                foreach (var file in Directory.EnumerateFiles(CustomFolder, "*.json").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
                {
                    try
                    {
                        using var stream = File.OpenRead(file);
                        if (!TryParse(stream, out var code, out var name, out var strings))
                            continue;

                        if (tables.TryGetValue(code, out var existing))
                        {
                            // A user file for a built-in language only overrides the texts it contains
                            foreach (var (key, value) in strings)
                                existing[key] = value;
                            continue;
                        }

                        tables[code] = strings;
                        languages.RemoveAll(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase));
                        languages.Add(new LanguageInfo(code, name, IsBuiltIn: false, file));
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
                    {
                        // Broken file: skip it, the others still load
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Folder not readable
        }

        lock (_lock)
        {
            _tables = tables;
            _languages = languages
                .OrderByDescending(l => l.IsBuiltIn)
                .ThenBy(l => l.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            _current = _tables.TryGetValue(_currentCode, out var table) ? table : new Dictionary<string, string>();
        }
    }

    /// <summary>
    /// Copies a translation file into <see cref="CustomFolder"/> and loads it.
    /// Returns the imported language; throws <see cref="InvalidDataException"/> for files that are no Lumio translation.
    /// </summary>
    public LanguageInfo Import(Stream source)
    {
        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        buffer.Position = 0;
        if (!TryParse(buffer, out var code, out var name, out _))
            throw new InvalidDataException(Get("Language.ImportInvalid"));

        Directory.CreateDirectory(CustomFolder);
        var target = Path.Combine(CustomFolder, SafeFileName(code) + ".json");
        File.WriteAllBytes(target, buffer.ToArray());
        Reload();
        return Languages.FirstOrDefault(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase))
               ?? new LanguageInfo(code, name, false, target);
    }

    /// <summary>
    /// Writes a translation template: every key with the English text, plus the current translation where the
    /// language already has one, so translators only fill in what is missing.
    /// </summary>
    public void ExportTemplate(Stream target, string? baseCode = null)
    {
        Dictionary<string, string> english, existing;
        lock (_lock)
        {
            english = _tables.TryGetValue(FallbackCode, out var en) ? en : new Dictionary<string, string>();
            existing = baseCode is not null && _tables.TryGetValue(baseCode, out var b) ? b : new Dictionary<string, string>();
        }

        var strings = new JsonObject();
        foreach (var key in english.Keys.OrderBy(k => k, StringComparer.Ordinal))
            strings[key] = existing.TryGetValue(key, out var text) ? text : english[key];

        var root = new JsonObject
        {
            ["language"] = new JsonObject
            {
                ["code"] = baseCode is null || string.Equals(baseCode, FallbackCode, StringComparison.OrdinalIgnoreCase) ? "xx" : baseCode,
                ["name"] = baseCode is null || string.Equals(baseCode, FallbackCode, StringComparison.OrdinalIgnoreCase) ? "My language" : Languages.FirstOrDefault(l => l.Code == baseCode)?.Name ?? baseCode,
            },
            ["_help"] = "Translate the texts on the right. Keep {0}, {1} ... placeholders and \\n line breaks. " +
                        "Set language.code (e.g. \"fr\") and language.name (e.g. \"Français\"), then import the file in Lumio: Admin > Language.",
            ["strings"] = strings,
        };
        using var writer = new Utf8JsonWriter(target, new JsonWriterOptions { Indented = true, Encoder = WriteOptions.Encoder });
        root.WriteTo(writer);
    }

    /// <summary>Removes a user translation (built-in languages cannot be removed).</summary>
    public void Remove(LanguageInfo language)
    {
        if (language.IsBuiltIn || language.FilePath is null)
            return;
        try
        {
            File.Delete(language.FilePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }
        Reload();
        if (string.Equals(_currentCode, language.Code, StringComparison.OrdinalIgnoreCase))
            Apply(Auto);
    }

    internal static bool TryParse(Stream stream, out string code, out string name, out Dictionary<string, string> strings)
    {
        code = string.Empty;
        name = string.Empty;
        strings = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            var root = JsonNode.Parse(stream, documentOptions: new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            var language = root?["language"];
            code = language?["code"]?.GetValue<string>()?.Trim() ?? string.Empty;
            name = language?["name"]?.GetValue<string>()?.Trim() ?? string.Empty;
            if (code.Length is 0 or > 16 || root?["strings"] is not JsonObject table)
                return false;
            if (name.Length == 0)
                name = code;

            foreach (var (key, value) in table)
            {
                if (value is JsonValue v && v.TryGetValue<string>(out var text) && !string.IsNullOrEmpty(text))
                    strings[key] = text;
            }
            return true;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            return false;
        }
    }

    private static string SafeFileName(string code)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return new string(code.Select(c => invalid.Contains(c) || c is ':' or '/' or '\\' ? '_' : c).ToArray());
    }
}

/// <summary>Short access for code: <c>L.T("Key")</c>, <c>L.F("Key", arg)</c>.</summary>
public static class L
{
    public static string T(string key) => Localizer.Instance.Get(key);

    public static string F(string key, params object?[] args) => Localizer.Instance.Format(key, args);
}
