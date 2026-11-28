using System.Windows.Data;
using System.Windows.Markup;
using Lumio.Core.Localization;

namespace Lumio.App;

/// <summary>
/// Translated text in XAML: <c>Text="{l:Tr Main.StartHint}"</c>. Bound to the localizer, so switching the
/// language in the admin dashboard updates every text at once.
/// </summary>
[MarkupExtensionReturnType(typeof(object))]
public sealed class TrExtension : MarkupExtension
{
    public TrExtension()
    {
    }

    public TrExtension(string key) => Key = key;

    [ConstructorArgument("key")]
    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new Binding($"[{Key}]")
        {
            Source = Localizer.Instance,
            Mode = BindingMode.OneWay,
        }.ProvideValue(serviceProvider);
}
