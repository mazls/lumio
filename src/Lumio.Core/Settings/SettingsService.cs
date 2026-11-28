namespace Lumio.Core.Settings;

/// <summary>Holds the active settings and notifies listeners when they change.</summary>
public sealed class SettingsService
{
    private readonly SettingsStore _store;

    public SettingsService(SettingsStore store)
    {
        _store = store;
        Current = store.Load();
        Lumio.Core.Localization.Localizer.Instance.Apply(Current.Language);
        Current = WithLocalizedDefaults(Current);
    }

    /// <summary>
    /// An untouched default event name ("Mein Event", "My event", ...) follows the language; a name the user typed
    /// is never changed.
    /// </summary>
    private static BoothSettings WithLocalizedDefaults(BoothSettings settings)
    {
        const string key = "Settings.DefaultEventName";
        var localizer = Lumio.Core.Localization.Localizer.Instance;
        var wanted = localizer.Get(key);
        if (settings.EventName == wanted || !localizer.AllTranslations(key).Contains(settings.EventName))
            return settings;

        var copy = settings.Clone();
        copy.EventName = wanted;
        return copy;
    }

    public BoothSettings Current { get; private set; }

    public event EventHandler<BoothSettings>? Changed;

    public void Update(BoothSettings settings) => Update(settings, notify: true);

    /// <param name="notify">
    /// False for bookkeeping values (e.g. the event's start date) that must not make the UI reload its
    /// settings, which would e.g. reconnect the camera in the middle of a capture.
    /// </param>
    public void Update(BoothSettings settings, bool notify)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var copy = settings.Clone();
        var languageChanged = !string.Equals(Current.Language, copy.Language, StringComparison.OrdinalIgnoreCase);
        if (languageChanged)
        {
            Lumio.Core.Localization.Localizer.Instance.Apply(copy.Language);
            copy = WithLocalizedDefaults(copy);
        }
        _store.Save(copy);
        Current = copy;
        if (notify)
            Changed?.Invoke(this, copy);
    }
}
