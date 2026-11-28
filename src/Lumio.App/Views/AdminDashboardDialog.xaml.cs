using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Lumio.Camera;
using Lumio.Core.Camera;
using Lumio.Core.Localization;
using Lumio.Core.Settings;
using Lumio.Core.Storage;
using Lumio.Core.Updates;
using Lumio.Imaging;
using Lumio.Printing;
using SkiaSharp;

namespace Lumio.App.Views;

public sealed record CameraOptionItem(string DisplayName, CameraBackend Backend, string? DeviceId)
{
    public override string ToString() => DisplayName;
}

public sealed record PrinterOptionItem(string DisplayName, string Name)
{
    public override string ToString() => DisplayName;
}

public sealed record TemplateOptionItem(string DisplayName, string Id)
{
    public override string ToString() => DisplayName;
}

/// <summary>Entry of the language list; <see cref="Code"/> is stored ("auto" = system language).</summary>
public sealed record LanguageOptionItem(string DisplayName, string Code, LanguageInfo? Language)
{
    public override string ToString() => DisplayName;
}

public sealed record LogoPositionOption(string DisplayName, string Id)
{
    public override string ToString() => DisplayName;
}

public sealed record EventTextFormatOption(string DisplayName, string Id)
{
    public override string ToString() => DisplayName;
}

public partial class AdminDashboardDialog : Window
{
    private readonly SettingsService _settingsService;
    private readonly EventStorage _storage;
    private readonly TemplateStore _templateStore;
    private readonly SelphyPrintService _printService;
    private readonly CameraManager? _cameraManager;
    private TextBox? _currentFocusedTextBox;
    private System.Windows.Threading.DispatcherTimer? _hardwareScanTimer;
    private int _isScanningHardware;

    public bool ExitRequested { get; private set; }

    public AdminDashboardDialog(
        SettingsService settingsService,
        EventStorage storage,
        TemplateStore? templateStore = null,
        SelphyPrintService? printService = null,
        CameraManager? cameraManager = null)
    {
        InitializeComponent();
        _settingsService = settingsService;
        _storage = storage;
        _templateStore = templateStore ?? new TemplateStore();
        _printService = printService ?? new SelphyPrintService();
        _cameraManager = cameraManager;

        LoadCurrentSettings();
        _ = ShowVersionInfoAsync();
        PopulateInitialDropdowns();
        PopulateDslrOptions();
        PopulateTemplateOptions();
        PopulateBrandingOptions();

        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private void PopulateInitialDropdowns()
    {
        // 1. Instant camera options
        var initialCams = new List<CameraOptionItem>
        {
            new(L.T("Camera.TestCamera"), CameraBackend.Simulated, null),
            new(L.T("Camera.DslrOptionWindows"), CameraBackend.Dslr, null),
        };
        CameraSelectionComboBox.ItemsSource = initialCams;
        CameraSelectionComboBox.SelectedItem = _settingsService.Current.CameraBackend == CameraBackend.Simulated
            ? initialCams[0]
            : initialCams[1];

        // 2. Instant printer placeholder
        var currentPrinter = _settingsService.Current.SelectedPrinter;
        var initialPrinterText = !string.IsNullOrWhiteSpace(currentPrinter)
            ? $"🖨️ {currentPrinter}"
            : L.T("Printer.Searching");
        PrinterSelectionComboBox.ItemsSource = new List<PrinterOptionItem> { new(initialPrinterText, currentPrinter ?? string.Empty) };
        PrinterSelectionComboBox.SelectedIndex = 0;

        // 3. Instant USB placeholder
        UsbDrivesComboBox.ItemsSource = new List<string> { L.T("Admin.UsbSearching") };
        UsbDrivesComboBox.SelectedIndex = 0;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _ = ScanHardwareAsync();

        // Auto-refresh USB, Camera, Printer and DSLR every 3 seconds while Admin menu is open
        _hardwareScanTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(3)
        };
        _hardwareScanTimer.Tick += async (_, _) => await ScanHardwareAsync();
        _hardwareScanTimer.Start();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _hardwareScanTimer?.Stop();
        _hardwareScanTimer = null;
    }

    private async void OnRefreshHardwareClick(object sender, RoutedEventArgs e)
    {
        await ScanHardwareAsync();
    }

    private async Task ScanHardwareAsync()
    {
        if (Interlocked.CompareExchange(ref _isScanningHardware, 1, 0) != 0)
            return;

        try
        {
            await PopulateUsbDrivesAsync();
            await PopulateCameraOptionsAsync();
            await PopulatePrinterOptionsAsync();
            await CheckDigiCamStatusAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Hardware scan error: {ex.Message}");
        }
        finally
        {
            Volatile.Write(ref _isScanningHardware, 0);
        }
    }

    private void LoadCurrentSettings()
    {
        var current = _settingsService.Current;
        EventNameTextBox.Text = current.EventName;
        ShowEventFolderInfo();
        OutputFolderTextBox.Text = current.OutputRoot;
        CountdownTextBox.Text = current.CountdownSeconds.ToString();
        MultiShotPauseTextBox.Text = current.MultiShotPauseSeconds.ToString();
        ReviewTextBox.Text = current.ReviewSeconds.ToString();
        EnableVideoMessagesCheckBox.IsChecked = current.EnableVideoMessages;
        VideoDurationTextBox.Text = current.VideoMessageDurationSeconds.ToString();
        MirrorLiveViewCheckBox.IsChecked = current.MirrorLiveView;
        LiveViewPowerSavingCheckBox.IsChecked = current.LiveViewOnlyDuringCapture;
        GuestLooksCheckBox.IsChecked = current.GuestLooksEnabled;
        BeautyFilterComboBox.ItemsSource = BeautyFilterLevels;
        BeautyFilterComboBox.SelectedIndex = Math.Clamp(current.BeautyFilterStrength, 0, BeautyFilterLevels.Length - 1);
        PopulateLanguageOptions(current.Language);
        AdminPinTextBox.Text = current.AdminPin;
        DeletePinTextBox.Text = current.DeletePin ?? string.Empty;
        AutoPrintCheckBox.IsChecked = current.AutoPrint;
        BorderlessPrintCheckBox.IsChecked = current.BorderlessPrint;
        OnScreenKeyboardCheckBox.IsChecked = current.OnScreenKeyboardEnabled;
    }

    private async Task PopulateCameraOptionsAsync()
    {
        try
        {
            var webcams = await WebcamCamera.FindDevicesAsync();
            var options = new List<CameraOptionItem>
            {
                new(L.T("Camera.TestCamera"), CameraBackend.Simulated, null),
                new(L.T("Camera.DslrOptionWindows"), CameraBackend.Dslr, null),
            };

            foreach (var cam in webcams)
            {
                options.Add(new($"🎥 {cam.Name}", CameraBackend.Webcam, cam.Id));
            }

            var currentOptions = CameraSelectionComboBox.ItemsSource as IReadOnlyList<CameraOptionItem>
                                 ?? (CameraSelectionComboBox.ItemsSource as List<CameraOptionItem>);

            bool changed = currentOptions is null || currentOptions.Count != options.Count;
            if (!changed && currentOptions is not null)
            {
                for (var i = 0; i < options.Count; i++)
                {
                    if (currentOptions[i].Backend != options[i].Backend || currentOptions[i].DeviceId != options[i].DeviceId)
                    {
                        changed = true;
                        break;
                    }
                }
            }

            if (!changed && CameraSelectionComboBox.SelectedItem is CameraOptionItem)
            {
                return;
            }

            var selectedItem = CameraSelectionComboBox.SelectedItem as CameraOptionItem;
            CameraSelectionComboBox.ItemsSource = options;

            var current = _settingsService.Current;
            CameraOptionItem? matching = null;
            if (selectedItem is not null)
            {
                matching = options.FirstOrDefault(o => o.Backend == selectedItem.Backend && o.DeviceId == selectedItem.DeviceId);
            }
            if (matching is null && current.CameraBackend == CameraBackend.Webcam && current.WebcamDeviceId is not null)
            {
                matching = options.FirstOrDefault(o => o.Backend == CameraBackend.Webcam && o.DeviceId == current.WebcamDeviceId);
            }
            matching ??= options.FirstOrDefault(o => o.Backend == current.CameraBackend);
            if (matching is null && (current.CameraBackend == CameraBackend.Nikon || current.CameraBackend == CameraBackend.Dslr))
            {
                matching = options.FirstOrDefault(o => o.Backend == CameraBackend.Dslr);
            }
            matching ??= options.FirstOrDefault();

            CameraSelectionComboBox.SelectedItem = matching;
            CameraDetectionStatusText.Text = L.F("Admin.CameraSourcesCount", options.Count - 1);
        }
        catch (Exception ex)
        {
            CameraDetectionStatusText.Text = L.F("Admin.CameraDetectionError", ex.Message);
        }
    }

    private void PopulateDslrOptions()
    {
        CameraIsoComboBox.ItemsSource = DslrOptions.Iso;
        CameraShutterComboBox.ItemsSource = DslrOptions.ShutterSpeeds;
        CameraApertureComboBox.ItemsSource = DslrOptions.Apertures;
        CameraWhiteBalanceComboBox.ItemsSource = DslrOptions.WhiteBalances;
        CameraExposureCompComboBox.ItemsSource = DslrOptions.ExposureCompensations;

        var dslr = _settingsService.Current.CameraControl;

        CameraIsoComboBox.SelectedItem = DslrOptions.Find(DslrOptions.Iso, dslr.Iso);
        CameraShutterComboBox.SelectedItem = DslrOptions.Find(DslrOptions.ShutterSpeeds, dslr.ShutterSpeed);
        CameraApertureComboBox.SelectedItem = DslrOptions.Find(DslrOptions.Apertures, dslr.Aperture);
        CameraWhiteBalanceComboBox.SelectedItem = DslrOptions.Find(DslrOptions.WhiteBalances, dslr.WhiteBalance);
        CameraExposureCompComboBox.SelectedItem = DslrOptions.Find(DslrOptions.ExposureCompensations, dslr.ExposureCompensation);
    }

    private async Task PopulatePrinterOptionsAsync()
    {
        try
        {
            var installed = await Task.Run(() => SelphyPrintService.GetInstalledPrinters());
            var options = new List<PrinterOptionItem>();

            foreach (var p in installed)
            {
                var label = p.IsSelphy ? $"🖨️ {p.Name}{L.T("Printer.SelphySuffix")}" : $"🖨️ {p.Name}";
                if (p.IsDefault) label += L.T("Printer.DefaultSuffix");
                options.Add(new PrinterOptionItem(label, p.Name));
            }

            if (options.Count == 0)
            {
                options.Add(new PrinterOptionItem(L.T("Printer.NoneInstalledWindows"), string.Empty));
            }

            var currentOptions = PrinterSelectionComboBox.ItemsSource as IReadOnlyList<PrinterOptionItem>
                                 ?? (PrinterSelectionComboBox.ItemsSource as List<PrinterOptionItem>);

            bool changed = currentOptions is null || currentOptions.Count != options.Count;
            if (!changed && currentOptions is not null)
            {
                for (var i = 0; i < options.Count; i++)
                {
                    if (currentOptions[i].Name != options[i].Name)
                    {
                        changed = true;
                        break;
                    }
                }
            }

            if (!changed && PrinterSelectionComboBox.SelectedItem is PrinterOptionItem)
            {
                return;
            }

            var selectedItem = PrinterSelectionComboBox.SelectedItem as PrinterOptionItem;
            PrinterSelectionComboBox.ItemsSource = options;

            var current = _settingsService.Current;
            var selected = (selectedItem is not null ? options.FirstOrDefault(o => o.Name == selectedItem.Name) : null)
                           ?? options.FirstOrDefault(o => o.Name == current.SelectedPrinter)
                           ?? options.FirstOrDefault(o => o.DisplayName.Contains("Selphy", StringComparison.OrdinalIgnoreCase))
                           ?? options.FirstOrDefault();

            PrinterSelectionComboBox.SelectedItem = selected;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Printer enumeration error: {ex.Message}");
        }
    }

    private void PopulateTemplateOptions()
    {
        try
        {
            var templates = _templateStore.GetAllTemplates();
            var options = templates.Select(t => new TemplateOptionItem(L.F("Admin.TemplateOption", t.Name, t.RequiredPhotosCount), t.Id)).ToList();

            TemplateSelectionComboBox.ItemsSource = options;

            var current = _settingsService.Current;
            var selected = options.FirstOrDefault(o => o.Id == current.SelectedTemplateId)
                           ?? options.FirstOrDefault();

            TemplateSelectionComboBox.SelectedItem = selected;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Template enumeration error: {ex.Message}");
        }
    }

    private void PopulateBrandingOptions()
    {
        var logoPositions = new List<LogoPositionOption>
        {
            new(L.T("Admin.LogoBottomRight"), "BottomRight"),
            new(L.T("Admin.LogoBottomLeft"), "BottomLeft"),
            new(L.T("Admin.LogoTopRight"), "TopRight"),
            new(L.T("Admin.LogoTopLeft"), "TopLeft"),
            new(L.T("Admin.LogoNone"), "None"),
        };
        LogoPositionComboBox.ItemsSource = logoPositions;

        var textFormats = new List<EventTextFormatOption>
        {
            new(L.T("Admin.TextEventYear"), "EventAndYear"),
            new(L.T("Admin.TextEventDate"), "EventAndDate"),
            new(L.T("Admin.TextEventOnly"), "EventOnly"),
            new(L.T("Admin.TextNone"), "None"),
        };
        EventTextFormatComboBox.ItemsSource = textFormats;

        var current = _settingsService.Current;
        ShowLogoCheckBox.IsChecked = current.EmbedLogoOnPhotos;
        LogoPositionComboBox.SelectedItem = logoPositions.FirstOrDefault(o => o.Id.Equals(current.LogoPosition, StringComparison.OrdinalIgnoreCase)) ?? logoPositions[0];

        ShowEventTextCheckBox.IsChecked = current.EmbedEventTextOnPhotos;
        EventTextFormatComboBox.SelectedItem = textFormats.FirstOrDefault(o => o.Id.Equals(current.EventTextFormat, StringComparison.OrdinalIgnoreCase)) ?? textFormats[0];
    }

    private async Task PopulateUsbDrivesAsync()
    {
        try
        {
            var drives = await Task.Run(() => UsbDriveDetector.DetectDrives());

            var existingDrives = UsbDrivesComboBox.ItemsSource as IReadOnlyList<UsbDriveInfo>
                                 ?? (UsbDrivesComboBox.ItemsSource as List<UsbDriveInfo>);

            bool changed = existingDrives is null || existingDrives.Count != drives.Count;
            if (!changed && existingDrives is not null)
            {
                for (var i = 0; i < drives.Count; i++)
                {
                    if (existingDrives[i].RootPath != drives[i].RootPath)
                    {
                        changed = true;
                        break;
                    }
                }
            }

            if (!changed && UsbDrivesComboBox.SelectedItem is UsbDriveInfo)
            {
                return;
            }

            if (drives.Count > 0)
            {
                var previousRoot = (UsbDrivesComboBox.SelectedItem as UsbDriveInfo)?.RootPath;
                UsbDrivesComboBox.ItemsSource = drives;
                var currentRoot = _settingsService.Current.OutputRoot;
                var matched = (previousRoot is not null ? drives.FirstOrDefault(d => string.Equals(d.RootPath, previousRoot, StringComparison.OrdinalIgnoreCase)) : null)
                              ?? drives.FirstOrDefault(d => currentRoot.StartsWith(d.RootPath, StringComparison.OrdinalIgnoreCase))
                              ?? drives[0];

                UsbDrivesComboBox.SelectedItem = matched;
                SelectUsbButton.IsEnabled = true;
                UsbStatusText.Text = L.F("Admin.UsbFound", drives.Count);
            }
            else
            {
                UsbDrivesComboBox.ItemsSource = new List<string> { L.T("Admin.UsbNone") };
                UsbDrivesComboBox.SelectedIndex = 0;
                SelectUsbButton.IsEnabled = false;
                UsbStatusText.Text = L.T("Admin.UsbHint");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"USB enumeration error: {ex.Message}");
        }
    }

    private System.Windows.Media.Brush GetThemeBrush(string key, System.Windows.Media.Brush fallback)
    {
        return TryFindResource(key) as System.Windows.Media.Brush ?? fallback;
    }

    private async Task CheckDigiCamStatusAsync()
    {
        try
        {
            var dslrDevices = await DslrCamera.FindConnectedDevicesAsync();
            if (dslrDevices.Count > 0)
            {
                var successBrush = GetThemeBrush("SuccessBrush", System.Windows.Media.Brushes.LightGreen);
                DigiCamStatusIndicator.Fill = successBrush;
                DigiCamStatusText.Text = L.F("Admin.DslrConnected", dslrDevices[0].Name);
                DigiCamStatusText.Foreground = successBrush;
                return;
            }
        }
        catch { }

        var mutedBrush = GetThemeBrush("TextMutedBrush", System.Windows.Media.Brushes.Gray);
        DigiCamStatusIndicator.Fill = mutedBrush;
        DigiCamStatusText.Text = L.T("Admin.DslrDriverReady");
        DigiCamStatusText.Foreground = mutedBrush;
    }

    private async void OnCheckDigiCamStatusClick(object sender, RoutedEventArgs e)
    {
        await CheckDigiCamStatusAsync();
    }

    private void OnSelectUsbDriveClick(object sender, RoutedEventArgs e)
    {
        if (UsbDrivesComboBox.SelectedItem is UsbDriveInfo drive)
        {
            OutputFolderTextBox.Text = drive.RootPath;
            UsbStatusText.Text = L.F("Admin.UsbSelected", drive.Name);
        }
    }

    private void OnBrowseOutputFolderClick(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = L.T("Admin.PickFolderTitle"),
            InitialDirectory = Directory.Exists(OutputFolderTextBox.Text) ? OutputFolderTextBox.Text : null,
        };

        if (dialog.ShowDialog(this) == true)
        {
            OutputFolderTextBox.Text = dialog.FolderName;
        }
    }

    #region On-Screen Keyboard Handling

    private void OnInputGotFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox tb)
        {
            _currentFocusedTextBox = tb;
            if (OnScreenKeyboardCheckBox.IsChecked == true)
            {
                OnScreenKeyboardBorder.Visibility = Visibility.Visible;
            }
        }
    }

    private void OnKeyboardToggleClick(object sender, RoutedEventArgs e)
    {
        if (OnScreenKeyboardCheckBox.IsChecked == true)
        {
            OnScreenKeyboardBorder.Visibility = Visibility.Visible;
            if (_currentFocusedTextBox is null)
                _currentFocusedTextBox = EventNameTextBox;
        }
        else
        {
            OnScreenKeyboardBorder.Visibility = Visibility.Collapsed;
        }
    }

    private void OnCloseKeyboardClick(object sender, RoutedEventArgs e)
    {
        OnScreenKeyboardBorder.Visibility = Visibility.Collapsed;
    }

    private void OnKeyClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string key && _currentFocusedTextBox is not null)
        {
            var tb = _currentFocusedTextBox;
            var caret = tb.SelectionStart;
            tb.Text = tb.Text.Insert(caret, key);
            tb.SelectionStart = caret + key.Length;
            tb.Focus();
        }
    }

    private void OnBackspaceClick(object sender, RoutedEventArgs e)
    {
        if (_currentFocusedTextBox is not null)
        {
            var tb = _currentFocusedTextBox;
            var caret = tb.SelectionStart;
            if (tb.SelectionLength > 0)
            {
                tb.Text = tb.Text.Remove(caret, tb.SelectionLength);
                tb.SelectionStart = caret;
            }
            else if (caret > 0)
            {
                tb.Text = tb.Text.Remove(caret - 1, 1);
                tb.SelectionStart = caret - 1;
            }
            tb.Focus();
        }
    }

    #endregion

    private async void OnTestPrintClick(object sender, RoutedEventArgs e)
    {
        if (PrinterSelectionComboBox.SelectedItem is not PrinterOptionItem printerOption || string.IsNullOrEmpty(printerOption.Name))
        {
            MessageBox.Show(this, L.T("Print.SelectFirst"), L.T("Print.Title"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var templateId = (TemplateSelectionComboBox.SelectedItem as TemplateOptionItem)?.Id ?? "single-10x15";
            var template = _templateStore.GetById(templateId) ?? BuiltInTemplates.CreateSinglePhotoPostcard();

            var samplePhotos = new List<byte[]>();
            for (var i = 0; i < template.RequiredPhotosCount; i++)
            {
                using var bmp = new SKBitmap(1200, 800);
                using var canvas = new SKCanvas(bmp);
                canvas.Clear(i % 2 == 0 ? new SKColor(30, 41, 59) : new SKColor(71, 85, 105));
                using var font = new SKFont(SKTypeface.Default, 48);
                using var paint = new SKPaint { Color = SKColors.White, IsAntialias = true };
                canvas.DrawText(L.F("Print.TestPhoto", i + 1), 400, 420, SKTextAlign.Center, font, paint);
                using var img = SKImage.FromBitmap(bmp);
                using var encoded = img.Encode(SKEncodedImageFormat.Jpeg, 90);
                samplePhotos.Add(encoded.ToArray());
            }

            var metadata = new Dictionary<string, string>
            {
                ["EventName"] = EventNameTextBox.Text.Trim(),
                ["Date"] = DateTime.Now.ToString(L.T("Format.Date")),
            };

            var renderer = new CollageRenderer();
            var testJpeg = renderer.Render(template, samplePhotos, metadata, jpegQuality: 98, renderScale: 2.0f);

            await _printService.PrintPhotoAsync(testJpeg, printerOption.Name, copies: 1, borderless: BorderlessPrintCheckBox.IsChecked ?? true);

            MessageBox.Show(this,
                L.F("Print.TestSent", printerOption.Name),
                L.T("Print.JobSentTitle"),
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                L.F("Print.TestFailed", ex.Message),
                L.T("Print.ErrorTitle"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void OnOpenTemplatesFolderClick(object sender, RoutedEventArgs e)
    {
        var folder = _templateStore.TemplatesDirectory;
        Directory.CreateDirectory(folder);
        Process.Start(new ProcessStartInfo
        {
            FileName = folder,
            UseShellExecute = true,
        });
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var updated = _settingsService.Current.Clone();

        updated.EventName = EventNameTextBox.Text.Trim();
        // A new event (or a renamed one) gets its own folder, dated with its first photo
        if (_startNewEvent || updated.EventName != _settingsService.Current.EventName)
            updated.EventStartDate = null;
        updated.OutputRoot = OutputFolderTextBox.Text.Trim();
        updated.OnScreenKeyboardEnabled = OnScreenKeyboardCheckBox.IsChecked ?? false;

        if (int.TryParse(CountdownTextBox.Text, out var countdown))
            updated.CountdownSeconds = countdown;

        if (int.TryParse(MultiShotPauseTextBox.Text, out var pause))
            updated.MultiShotPauseSeconds = pause;

        if (int.TryParse(ReviewTextBox.Text, out var review))
            updated.ReviewSeconds = review;

        updated.EnableVideoMessages = EnableVideoMessagesCheckBox.IsChecked ?? true;
        if (int.TryParse(VideoDurationTextBox.Text, out var vidDur))
            updated.VideoMessageDurationSeconds = vidDur;

        updated.MirrorLiveView = MirrorLiveViewCheckBox.IsChecked ?? false;
        updated.Language = (LanguageComboBox.SelectedItem as LanguageOptionItem)?.Code ?? Localizer.Auto;
        updated.LiveViewOnlyDuringCapture = LiveViewPowerSavingCheckBox.IsChecked ?? true;
        updated.GuestLooksEnabled = GuestLooksCheckBox.IsChecked ?? true;
        updated.BeautyFilterStrength = Math.Max(0, BeautyFilterComboBox.SelectedIndex);
        updated.AutoPrint = AutoPrintCheckBox.IsChecked ?? false;
        updated.BorderlessPrint = BorderlessPrintCheckBox.IsChecked ?? true;

        var pin = AdminPinTextBox.Text.Trim();
        if (pin.Length >= 4 && pin.All(char.IsAsciiDigit))
            updated.AdminPin = pin;
        var deletePin = DeletePinTextBox.Text.Trim();
        updated.DeletePin = deletePin.Length >= 4 && deletePin.All(char.IsAsciiDigit) ? deletePin : null;

        if (CameraSelectionComboBox.SelectedItem is CameraOptionItem selectedCam)
        {
            updated.CameraBackend = selectedCam.Backend;
            updated.WebcamDeviceId = selectedCam.DeviceId;
        }

        if (PrinterSelectionComboBox.SelectedItem is PrinterOptionItem selectedPrinter && !string.IsNullOrEmpty(selectedPrinter.Name))
        {
            updated.SelectedPrinter = selectedPrinter.Name;
        }

        if (TemplateSelectionComboBox.SelectedItem is TemplateOptionItem selectedTemplate)
        {
            updated.SelectedTemplateId = selectedTemplate.Id;
        }

        updated.EmbedLogoOnPhotos = ShowLogoCheckBox.IsChecked ?? true;
        if (LogoPositionComboBox.SelectedItem is LogoPositionOption selectedLogoPos)
        {
            updated.LogoPosition = selectedLogoPos.Id;
        }

        updated.EmbedEventTextOnPhotos = ShowEventTextCheckBox.IsChecked ?? true;
        if (EventTextFormatComboBox.SelectedItem is EventTextFormatOption selectedTextFmt)
        {
            updated.EventTextFormat = selectedTextFmt.Id;
        }

        if (CameraIsoComboBox.SelectedItem is DslrOption iso) updated.CameraControl.Iso = iso.Value;
        if (CameraShutterComboBox.SelectedItem is DslrOption shutter) updated.CameraControl.ShutterSpeed = shutter.Value;
        if (CameraApertureComboBox.SelectedItem is DslrOption aperture) updated.CameraControl.Aperture = aperture.Value;
        if (CameraWhiteBalanceComboBox.SelectedItem is DslrOption wb) updated.CameraControl.WhiteBalance = wb.Value;
        if (CameraExposureCompComboBox.SelectedItem is DslrOption ev) updated.CameraControl.ExposureCompensation = ev.Value;

        _settingsService.Update(updated);

        MessageBox.Show(this, L.T("Admin.SettingsSaved"), "Lumio", MessageBoxButton.OK, MessageBoxImage.Information);
        Close();
    }

    private void OnOpenFolderClick(object sender, RoutedEventArgs e)
    {
        var folder = _storage.GetEventFolder();
        Directory.CreateDirectory(folder);
        Process.Start(new ProcessStartInfo
        {
            FileName = folder,
            UseShellExecute = true,
        });
    }

    /// <summary>Shows the running version and, if GitHub has a newer release, a download hint (checked again on open).</summary>
    private async Task ShowVersionInfoAsync()
    {
        CurrentVersionText.Text = $"Lumio {UpdateChecker.CurrentVersion.ToString(3)}";
        ShowUpdate(UpdateChecker.AvailableUpdate);
        ShowUpdate(await UpdateChecker.CheckAsync() ?? UpdateChecker.AvailableUpdate);
    }

    private void ShowUpdate(ReleaseInfo? release)
    {
        UpdateAvailablePanel.Visibility = release is not null ? Visibility.Visible : Visibility.Collapsed;
        if (release is not null)
            UpdateAvailableText.Text = L.F("Admin.NewVersionIcon", release.DisplayVersion);
    }

    private void OnOpenReleaseClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = UpdateChecker.AvailableUpdate?.Url ?? UpdateChecker.ReleasesPage,
                UseShellExecute = true,
            });
        }
        catch { }
    }

    private bool _startNewEvent;

    // ==================== LANGUAGE ====================
    private void PopulateLanguageOptions(string? selectedCode)
    {
        var options = new List<LanguageOptionItem> { new(L.T("Admin.LanguageAuto"), Localizer.Auto, null) };
        options.AddRange(Localizer.Instance.Languages.Select(language =>
            new LanguageOptionItem(language.IsBuiltIn ? language.Name : language.Name + L.T("Admin.LanguageCustomSuffix"), language.Code, language)));
        LanguageComboBox.ItemsSource = options;
        LanguageComboBox.SelectedItem = options.FirstOrDefault(o => string.Equals(o.Code, selectedCode, StringComparison.OrdinalIgnoreCase))
                                        ?? options[0];
        UpdateRemoveLanguageButton();
        LanguageFolderText.Text = L.F("Admin.LanguageFolderHint", Localizer.Instance.CustomFolder);
    }

    private void OnLanguageSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateRemoveLanguageButton();

    private void UpdateRemoveLanguageButton()
    {
        if (RemoveLanguageButton is not null)
            RemoveLanguageButton.IsEnabled = LanguageComboBox.SelectedItem is LanguageOptionItem { Language.IsBuiltIn: false };
    }

    private void ShowLanguageStatus(string text)
    {
        LanguageStatusText.Text = text;
        LanguageStatusText.Visibility = Visibility.Visible;
    }

    private void OnImportLanguageClick(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = L.T("Admin.LanguageImportTitle"),
            Filter = $"{L.T("Admin.LanguageFileType")} (*.json)|*.json",
        };
        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            using var stream = File.OpenRead(dialog.FileName);
            var language = Localizer.Instance.Import(stream);
            PopulateLanguageOptions(language.Code);
            ShowLanguageStatus(L.F("Admin.LanguageImported", language.Name));
        }
        catch (Exception ex)
        {
            ShowLanguageStatus(L.F("Admin.LanguageImportFailed", ex.Message));
        }
    }

    private void OnExportLanguageClick(object sender, RoutedEventArgs e)
    {
        // A selected custom language is exported with its texts, so it can be completed later
        var baseCode = LanguageComboBox.SelectedItem is LanguageOptionItem { Language: { IsBuiltIn: false } custom } ? custom.Code : null;
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = L.T("Admin.LanguageExportTitle"),
            FileName = baseCode is null ? "lumio-translation.json" : $"lumio-{baseCode}.json",
            DefaultExt = ".json",
            Filter = $"{L.T("Admin.LanguageFileType")} (*.json)|*.json",
        };
        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            using (var stream = File.Create(dialog.FileName))
                Localizer.Instance.ExportTemplate(stream, baseCode);
            ShowLanguageStatus(L.F("Admin.LanguageExported", dialog.FileName));
        }
        catch (Exception ex)
        {
            ShowLanguageStatus(L.F("Admin.LanguageExportFailed", ex.Message));
        }
    }

    private void OnRemoveLanguageClick(object sender, RoutedEventArgs e)
    {
        if (LanguageComboBox.SelectedItem is not LanguageOptionItem { Language: { IsBuiltIn: false } language })
            return;

        Localizer.Instance.Remove(language);
        PopulateLanguageOptions(Localizer.Auto);
        ShowLanguageStatus(L.F("Admin.LanguageRemoved", language.Name));
    }

    private static string[] BeautyFilterLevels => [L.T("Beauty.Off"), L.T("Beauty.Light"), L.T("Beauty.Medium"), L.T("Beauty.Strong")];

    private void ShowEventFolderInfo()
    {
        EventFolderInfoText.Text = _settingsService.Current.EventStartDate is { } started
                                   && DateOnly.TryParse(started, System.Globalization.CultureInfo.InvariantCulture, out var date)
            ? L.F("Admin.EventRunningSince", _storage.GetEventFolderName(), date.ToString(L.T("Format.Date")))
            : L.F("Admin.EventStartsWithFirst", _storage.GetEventFolderName());
    }

    private void OnStartNewEventClick(object sender, RoutedEventArgs e)
    {
        _startNewEvent = true;
        EventFolderInfoText.Text = L.T("Admin.NewEventPendingIcon");
    }

    private void OnAboutClick(object sender, RoutedEventArgs e)
    {
        var aboutDialog = new AboutDialog { Owner = this };
        aboutDialog.ShowDialog();
    }

    private void OnExitAppClick(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(this,
            L.T("Admin.QuitConfirm"),
            L.T("Admin.QuitConfirmTitle"),
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            ExitRequested = true;
            Close();
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private async void OnTakeTestPhotoClick(object sender, RoutedEventArgs e)
    {
        TakeTestPhotoButton.IsEnabled = false;
        TakeTestPhotoButton.Content = L.T("Admin.TestPhotoRunning");

        try
        {
            if (CameraSelectionComboBox.SelectedItem is not CameraOptionItem selectedCam)
            {
                MessageBox.Show(this, L.T("Admin.SelectCameraFirst"), L.T("Admin.TestPhotoTitle"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dslrSettings = new DslrCameraSettings();
            if (CameraIsoComboBox.SelectedItem is DslrOption iso) dslrSettings.Iso = iso.Value;
            if (CameraShutterComboBox.SelectedItem is DslrOption shutter) dslrSettings.ShutterSpeed = shutter.Value;
            if (CameraApertureComboBox.SelectedItem is DslrOption aperture) dslrSettings.Aperture = aperture.Value;
            if (CameraWhiteBalanceComboBox.SelectedItem is DslrOption wb) dslrSettings.WhiteBalance = wb.Value;
            if (CameraExposureCompComboBox.SelectedItem is DslrOption ev) dslrSettings.ExposureCompensation = ev.Value;

            var tempSettings = _settingsService.Current.Clone();
            tempSettings.CameraBackend = selectedCam.Backend;
            tempSettings.WebcamDeviceId = selectedCam.DeviceId;
            tempSettings.CameraControl = dslrSettings;

            ICameraService? camera = null;
            bool shouldDispose = false;

            if (_cameraManager != null)
            {
                camera = await _cameraManager.GetCameraAsync(tempSettings);
            }
            else
            {
                camera = tempSettings.CameraBackend switch
                {
                    CameraBackend.Webcam => new WebcamCamera(tempSettings.WebcamDeviceId),
                    CameraBackend.Dslr or CameraBackend.Nikon => new DslrCamera(tempSettings),
                    _ => new SimulatedCamera()
                };
                shouldDispose = true;
                await camera.ConnectAsync();
            }

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(25));
            var photo = await camera.CapturePhotoAsync(cts.Token);

            if (photo.JpegData is { Length: > 100 })
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.StreamSource = new MemoryStream(photo.JpegData);
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.EndInit();
                bi.Freeze();

                TestPhotoImage.Source = bi;
                TestPhotoStatusText.Text = L.F("Admin.TestPhotoInfo", bi.PixelWidth, bi.PixelHeight, photo.JpegData.Length / 1024, DateTime.Now);
                TestPhotoOverlay.Visibility = Visibility.Visible;
            }
            else
            {
                MessageBox.Show(this, L.T("Admin.TestPhotoNoData"), L.T("Admin.TestPhotoTitle"), MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            if (shouldDispose && camera != null)
            {
                await camera.DisposeAsync();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, L.F("Admin.TestPhotoFailed", ex.Message), L.T("Admin.TestPhotoErrorTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            TakeTestPhotoButton.IsEnabled = true;
            TakeTestPhotoButton.Content = L.T("Admin.TestPhotoButton");
        }
    }

    private void OnCloseTestPhotoClick(object sender, RoutedEventArgs e)
    {
        TestPhotoOverlay.Visibility = Visibility.Collapsed;
        TestPhotoImage.Source = null;
    }
}
