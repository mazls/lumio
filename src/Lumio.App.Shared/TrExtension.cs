using Avalonia.Data;
using Avalonia.Markup.Xaml;
using Lumio.Core.Localization;

namespace Lumio.App.Avalonia;

/// <summary>
/// Translated text in XAML: <c>Text="{l:Tr Main.StartHint}"</c>. Bound to the localizer, so switching the
/// language in the admin menu updates every text at once.
/// </summary>
public sealed class TrExtension : MarkupExtension
{
    public TrExtension()
    {
    }

    public TrExtension(string key) => Key = key;

    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new ReflectionBinding($"[{Key}]")
        {
            Source = Localizer.Instance,
            Mode = BindingMode.OneWay,
        };
}
