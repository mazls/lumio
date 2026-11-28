using System;
using Lumio.Core.Localization;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Lumio.App.Avalonia.Views;

public partial class AboutDialog : UserControl
{
    private const string GitHubRepoUrl = "https://github.com/mazls/lumio";
    private const string WebsiteUrl = "https://mazls.github.io/lumio/";

    public event Action? Closed;

    public AboutDialog()
    {
        InitializeComponent();
        var edition = OperatingSystem.IsAndroid() ? L.T("About.EditionAndroid")
            : OperatingSystem.IsIOS() ? L.T("About.EditionIpad")
            : OperatingSystem.IsMacOS() ? L.T("About.EditionMac")
            : L.T("About.EditionLinux");
        VersionText.Text = L.F("About.VersionLine", Lumio.Core.Updates.UpdateChecker.CurrentVersion.ToString(3), edition);
        if (OperatingSystem.IsAndroid() || OperatingSystem.IsIOS())
        {
            DescriptionText.Text = L.T("About.DescriptionMobile");
        }
        else if (OperatingSystem.IsMacOS())
        {
            DescriptionText.Text = L.T("About.DescriptionMac");
        }
        Loaded += (s, e) => Focus();
    }

    private void OnOpenWebsiteClick(object? sender, RoutedEventArgs e) => OpenInBrowser(WebsiteUrl);

    private void OnOpenGitHubClick(object? sender, RoutedEventArgs e) => OpenInBrowser(GitHubRepoUrl);

    private async void OpenInBrowser(string url)
    {
        try
        {
            if (TopLevel.GetTopLevel(this)?.Launcher is { } launcher)
                await launcher.LaunchUriAsync(new Uri(url));
        }
        catch
        {
            // No browser available (kiosk device): nothing else to do
        }
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        Closed?.Invoke();
    }

    private void OnControlKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape || e.Key == Key.Enter)
        {
            Closed?.Invoke();
            e.Handled = true;
        }
    }
}
