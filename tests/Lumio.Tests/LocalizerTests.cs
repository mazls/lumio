using System.Text;
using System.Text.Json.Nodes;
using Lumio.Core.Localization;
using Xunit;

namespace Lumio.Tests;

/// <summary>The localizer is global: these tests switch languages and must not run next to other tests.</summary>
[CollectionDefinition(nameof(LocalizerCollection), DisableParallelization = true)]
public sealed class LocalizerCollection;

[Collection(nameof(LocalizerCollection))]
public sealed class LocalizerTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "lumio-lang-" + Guid.NewGuid().ToString("N"));
    private readonly string _originalFolder;
    private readonly string _originalCode;

    public LocalizerTests()
    {
        _originalFolder = Localizer.Instance.CustomFolder;
        _originalCode = Localizer.Instance.CurrentCode;
        Localizer.Instance.CustomFolder = _folder;
        Localizer.Instance.Reload();
    }

    public void Dispose()
    {
        Localizer.Instance.CustomFolder = _originalFolder;
        Localizer.Instance.Reload();
        Localizer.Instance.Apply(_originalCode);
        try { Directory.Delete(_folder, recursive: true); } catch (DirectoryNotFoundException) { }
    }

    [Fact]
    public void BuiltInLanguages_HaveTheSameKeys()
    {
        var de = ReadStrings("de");
        var en = ReadStrings("en");

        Assert.True(de.Count > 300, $"only {de.Count} German texts");
        Assert.Empty(de.Keys.Except(en.Keys));
        Assert.Empty(en.Keys.Except(de.Keys));
    }

    [Fact]
    public void BuiltInLanguages_KeepThePlaceholders()
    {
        var de = ReadStrings("de");
        var en = ReadStrings("en");
        foreach (var (key, german) in de)
        {
            var placeholders = System.Text.RegularExpressions.Regex.Matches(german, @"\{\d+[^}]*\}").Select(m => m.Value).Order();
            var english = System.Text.RegularExpressions.Regex.Matches(en[key], @"\{\d+[^}]*\}").Select(m => m.Value).Order();
            Assert.True(placeholders.SequenceEqual(english), $"{key}: placeholders differ between de and en");
        }
    }

    [Fact]
    public void Apply_SwitchesTextsAndNotifiesBindings()
    {
        var changed = new List<string?>();
        Localizer.Instance.PropertyChanged += OnChanged;
        try
        {
            Localizer.Instance.Apply("de");
            Assert.Equal("Abbrechen", Localizer.Instance["Common.Cancel"]);

            Localizer.Instance.Apply("en");
            Assert.Equal("Cancel", Localizer.Instance["Common.Cancel"]);
            Assert.Equal("Photo 2 of 4", L.F("Capture.PhotoOf", 2, 4));
            Assert.Contains("Item[]", changed);
        }
        finally
        {
            Localizer.Instance.PropertyChanged -= OnChanged;
        }

        void OnChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => changed.Add(e.PropertyName);
    }

    [Fact]
    public void UnknownKey_ReturnsTheKey() => Assert.Equal("Does.Not.Exist", L.T("Does.Not.Exist"));

    [Fact]
    public void CustomLanguage_IsImportedAndFallsBackToEnglish()
    {
        var json = """
            { "language": { "code": "fr", "name": "Français" },
              "strings": { "Common.Cancel": "Annuler", "Capture.PhotoOf": "Photo {0} sur {1}" } }
            """;

        var language = Localizer.Instance.Import(new MemoryStream(Encoding.UTF8.GetBytes(json)));

        Assert.Equal("fr", language.Code);
        Assert.False(language.IsBuiltIn);
        Assert.True(File.Exists(Path.Combine(_folder, "fr.json")));
        Assert.Contains(Localizer.Instance.Languages, l => l.Code == "fr" && l.Name == "Français");

        Localizer.Instance.Apply("fr");
        Assert.Equal("Annuler", L.T("Common.Cancel"));
        Assert.Equal("Photo 1 sur 3", L.F("Capture.PhotoOf", 1, 3));
        Assert.Equal("Save & apply", L.T("Admin.Save")); // not translated: English
    }

    [Fact]
    public void FileInTheFolder_OverridesSingleTextsOfABuiltInLanguage()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "my-de.json"),
            """{ "language": { "code": "de", "name": "Deutsch" }, "strings": { "Common.Cancel": "Lieber nicht" } }""");

        Localizer.Instance.Reload();
        Localizer.Instance.Apply("de");

        Assert.Equal("Lieber nicht", L.T("Common.Cancel"));
        Assert.Equal("Speichern & Übernehmen", L.T("Admin.Save"));
        Assert.Single(Localizer.Instance.Languages, l => l.Code == "de");
    }

    [Fact]
    public void Import_RejectsFilesThatAreNoTranslation()
    {
        Assert.Throws<InvalidDataException>(() => Localizer.Instance.Import(new MemoryStream(Encoding.UTF8.GetBytes("""{ "hello": 1 }"""))));
        Assert.Throws<InvalidDataException>(() => Localizer.Instance.Import(new MemoryStream(Encoding.UTF8.GetBytes("not json"))));
    }

    [Fact]
    public void BrokenPlaceholderInATranslation_DoesNotThrow()
    {
        Localizer.Instance.Import(new MemoryStream(Encoding.UTF8.GetBytes(
            """{ "language": { "code": "xx", "name": "Test" }, "strings": { "Capture.PhotoOf": "Foto {0 von {1}" } }""")));
        Localizer.Instance.Apply("xx");

        Assert.Equal("Foto {0 von {1}", L.F("Capture.PhotoOf", 1, 2));
    }

    [Fact]
    public void ExportTemplate_ContainsEveryKeyAndCanBeImportedAgain()
    {
        using var stream = new MemoryStream();
        Localizer.Instance.ExportTemplate(stream);
        var root = JsonNode.Parse(stream.ToArray())!;

        Assert.Equal(ReadStrings("en").Count, root["strings"]!.AsObject().Count);
        Assert.Equal("Cancel", root["strings"]!["Common.Cancel"]!.GetValue<string>());

        root["language"]!["code"] = "es";
        root["language"]!["name"] = "Español";
        var language = Localizer.Instance.Import(new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString())));
        Assert.Equal("es", language.Code);
    }

    [Fact]
    public void Remove_DeletesTheFileAndFallsBackToTheSystemLanguage()
    {
        var language = Localizer.Instance.Import(new MemoryStream(Encoding.UTF8.GetBytes(
            """{ "language": { "code": "it", "name": "Italiano" }, "strings": { "Common.Cancel": "Annulla" } }""")));
        Localizer.Instance.Apply("it");

        Localizer.Instance.Remove(language);

        Assert.DoesNotContain(Localizer.Instance.Languages, l => l.Code == "it");
        Assert.NotEqual("it", Localizer.Instance.CurrentCode);
        Assert.False(File.Exists(language.FilePath));
    }

    [Fact]
    public void UntouchedDefaultEventName_FollowsTheLanguage_ButATypedNameStays()
    {
        var file = Path.Combine(_folder, "settings.json");
        Localizer.Instance.Apply("de");
        var service = new Lumio.Core.Settings.SettingsService(new Lumio.Core.Settings.SettingsStore(file));
        var settings = service.Current.Clone();
        settings.Language = "de";
        settings.EventName = "Mein Event";
        service.Update(settings);

        var english = service.Current.Clone();
        english.Language = "en";
        service.Update(english);
        Assert.Equal("My event", service.Current.EventName);

        var named = service.Current.Clone();
        named.EventName = "Hochzeit Anna & Tom";
        named.Language = "de";
        service.Update(named);
        Assert.Equal("Hochzeit Anna & Tom", service.Current.EventName);
    }

    [Fact]
    public void SavedBuiltInLayouts_ShowTheirNameInTheCurrentLanguage()
    {
        Localizer.Instance.Apply("de");
        var store = new Lumio.Imaging.TemplateStore(Path.Combine(_folder, "templates"));
        Assert.Contains(store.GetAllTemplates(), t => t.Name == "10x15 Collage (4er Raster)");

        Localizer.Instance.Apply("en");
        Assert.Contains(store.GetAllTemplates(), t => t.Name == "4x6 collage (2x2 grid)");
    }

    private static Dictionary<string, string> ReadStrings(string code)
    {
        using var stream = typeof(Localizer).Assembly.GetManifestResourceStream($"Lumio.Core.Localization.{code}.json")!;
        var root = JsonNode.Parse(stream)!;
        return root["strings"]!.AsObject().ToDictionary(p => p.Key, p => p.Value!.GetValue<string>());
    }
}
