using Lumio.Core.Camera;
using CapturedPhoto = Lumio.Core.Camera.CapturedPhoto;

#if WINDOWS || NET10_0_WINDOWS10_0_19041_0
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Devices.Enumeration;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Media.MediaProperties;

namespace Lumio.Camera;

/// <summary>Webcam via Windows.Media.Capture (Media Foundation). Works on x64 and ARM64.</summary>
public sealed class WebcamCamera : ICameraService
{
    private const int MaxPreviewWidth = 1920;
    private static readonly TimeSpan FrameTimeout = TimeSpan.FromSeconds(5);

    private readonly string? _requestedDeviceId;
    private readonly object _frameLock = new();
    private MediaCapture? _capture;
    private MediaFrameReader? _reader;
    private TaskCompletionSource<LiveViewFrame>? _nextFrame;
    private bool _liveViewRunning;
    private int _isProcessingFrame;
    private CameraStatus _status;

    public WebcamCamera(string? deviceId)
    {
        _requestedDeviceId = deviceId;
    }

    public string DisplayName { get; private set; } = "Webcam";

    public CameraStatus Status
    {
        get => _status;
        private set
        {
            if (_status == value)
                return;
            _status = value;
            StatusChanged?.Invoke(this, value);
        }
    }

    public event EventHandler<CameraStatus>? StatusChanged;
    public event EventHandler<LiveViewFrame>? FrameReady;

    public static async Task<IReadOnlyList<CameraDeviceInfo>> FindDevicesAsync()
    {
        var devices = await DeviceInformation.FindAllAsync(DeviceClass.VideoCapture);
        return devices.Select(d =>
        {
            var name = d.Name;
            var panel = d.EnclosureLocation?.Panel;
            if (panel == Windows.Devices.Enumeration.Panel.Front && !name.Contains("Front", StringComparison.OrdinalIgnoreCase))
                name += Lumio.Core.Localization.L.T("Camera.FrontSuffix");
            else if (panel == Windows.Devices.Enumeration.Panel.Back && !name.Contains("Back", StringComparison.OrdinalIgnoreCase) && !name.Contains("Rear", StringComparison.OrdinalIgnoreCase))
                name += Lumio.Core.Localization.L.T("Camera.BackSuffix");

            return new CameraDeviceInfo(d.Id, name);
        })
        .OrderByDescending(d => d.Name.Contains("Nikon", StringComparison.OrdinalIgnoreCase) ||
                                d.Name.Contains("Z 50", StringComparison.OrdinalIgnoreCase) ||
                                d.Name.Contains("Z50", StringComparison.OrdinalIgnoreCase) ||
                                d.Name.Contains("Canon", StringComparison.OrdinalIgnoreCase) ||
                                d.Name.Contains("EOS", StringComparison.OrdinalIgnoreCase) ||
                                d.Name.Contains("Sony", StringComparison.OrdinalIgnoreCase) ||
                                d.Name.Contains("Webcam Utility", StringComparison.OrdinalIgnoreCase))
        .ThenByDescending(d => d.Name.Contains("Anker", StringComparison.OrdinalIgnoreCase) || d.Name.Contains("USB", StringComparison.OrdinalIgnoreCase) || d.Name.Contains("Webcam", StringComparison.OrdinalIgnoreCase))
        .ThenByDescending(d => d.Name.Contains("Front", StringComparison.OrdinalIgnoreCase))
        .ThenBy(d => d.Name.Contains("Rear", StringComparison.OrdinalIgnoreCase) || d.Name.Contains("Rück", StringComparison.OrdinalIgnoreCase))
        .ToList();
    }

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (Status == CameraStatus.Connected)
            return;

        await CleanupAsync();
        Status = CameraStatus.Connecting;

        try
        {
            var devices = await FindDevicesAsync();
            var device = (!string.IsNullOrEmpty(_requestedDeviceId)
                ? devices.FirstOrDefault(d => d.Id == _requestedDeviceId)
                : null) ?? devices.FirstOrDefault();

            DisplayName = device?.Name ?? "Webcam";

            var capture = new MediaCapture();
            capture.Failed += OnCaptureFailed;

            var initSettings = new MediaCaptureInitializationSettings
            {
                StreamingCaptureMode = StreamingCaptureMode.Video,
                MemoryPreference = MediaCaptureMemoryPreference.Cpu,
                SharingMode = MediaCaptureSharingMode.ExclusiveControl,
            };

            if (device is not null)
            {
                initSettings.VideoDeviceId = device.Id;
            }

            try
            {
                await capture.InitializeAsync(initSettings).AsTask(cancellationToken);
            }
            catch (Exception)
            {
                // 1. Fallback: try SharedReadOnly mode (needed if Windows Hello / another process holds a handle)
                try
                {
                    initSettings.SharingMode = MediaCaptureSharingMode.SharedReadOnly;
                    capture.Dispose();
                    capture = new MediaCapture();
                    capture.Failed += OnCaptureFailed;
                    await capture.InitializeAsync(initSettings).AsTask(cancellationToken);
                }
                catch (Exception)
                {
                    // 2. Fallback: try default device without specific device ID
                    if (initSettings.VideoDeviceId is not null)
                    {
                        initSettings.VideoDeviceId = null;
                        capture.Dispose();
                        capture = new MediaCapture();
                        capture.Failed += OnCaptureFailed;
                        await capture.InitializeAsync(initSettings).AsTask(cancellationToken);
                    }
                    else
                    {
                        throw;
                    }
                }
            }

            var source = SelectColorSource(capture);
            var format = SelectFormat(source);
            if (format is not null)
            {
                try
                {
                    await source.SetFormatAsync(format).AsTask(cancellationToken);
                }
                catch
                {
                    // Continue with default format if setting format is not supported by driver
                }
            }

            MediaFrameReader reader;
            try
            {
                reader = await capture.CreateFrameReaderAsync(source, MediaEncodingSubtypes.Bgra8).AsTask(cancellationToken);
            }
            catch
            {
                // Surface ISP driver fallback: acquire native format (NV12 / MJPG)
                reader = await capture.CreateFrameReaderAsync(source).AsTask(cancellationToken);
            }

            reader.AcquisitionMode = MediaFrameReaderAcquisitionMode.Realtime;
            reader.FrameArrived += OnFrameArrived;

            _capture = capture;
            _reader = reader;

            Status = CameraStatus.Connected;
        }
        catch (CameraException)
        {
            await CleanupAsync();
            Status = CameraStatus.Error;
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await CleanupAsync();
            Status = CameraStatus.Error;
            throw new CameraException(Lumio.Core.Localization.L.F("Camera.WebcamInitFailed", ex.Message.Trim()), ex);
        }
    }

    public async Task StartLiveViewAsync(CancellationToken cancellationToken = default)
    {
        if (Status != CameraStatus.Connected)
            throw new CameraException(Lumio.Core.Localization.L.T("Camera.NotConnected"));

        if (_reader is null || _liveViewRunning)
            return;

        var status = await _reader.StartAsync().AsTask(cancellationToken);
        if (status != MediaFrameReaderStartStatus.Success)
            throw new CameraException(Lumio.Core.Localization.L.F("Camera.LiveViewFailed", status));

        _liveViewRunning = true;
    }

    public async Task StopLiveViewAsync()
    {
        if (_reader is null || !_liveViewRunning)
            return;

        _liveViewRunning = false;
        try
        {
            await _reader.StopAsync();
        }
        catch (Exception)
        {
            // Ignore errors during stop
        }
    }

    public async Task<CapturedPhoto> CapturePhotoAsync(CancellationToken cancellationToken = default)
    {
        if (Status != CameraStatus.Connected)
            throw new CameraException(Lumio.Core.Localization.L.T("Camera.NotConnected"));

        var wasRunning = _liveViewRunning;
        if (!wasRunning)
            await StartLiveViewAsync(cancellationToken);

        TaskCompletionSource<LiveViewFrame> tcs;
        lock (_frameLock)
        {
            _nextFrame = new TaskCompletionSource<LiveViewFrame>(TaskCreationOptions.RunContinuationsAsynchronously);
            tcs = _nextFrame;
        }

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(FrameTimeout);

        try
        {
            var frame = await tcs.Task.WaitAsync(cts.Token);
            var jpeg = await Task.Run(() => JpegEncoder.EncodeBgra(frame, 95), cancellationToken);
            return new CapturedPhoto(jpeg, DateTimeOffset.Now);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new CameraException(Lumio.Core.Localization.L.T("Camera.FrameTimeout"));
        }
        finally
        {
            if (!wasRunning)
                await StopLiveViewAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await CleanupAsync();
        Status = CameraStatus.Disconnected;
    }

    public Task ApplySettingsAsync(Lumio.Core.Settings.DslrCameraSettings settings, CancellationToken cancellationToken = default)
    {
        if (_capture?.VideoDeviceController is null)
            return Task.CompletedTask;

        try
        {
            var controller = _capture.VideoDeviceController;

            // Exposure / Belichtung
            if (controller.Exposure.Capabilities.Supported)
            {
                if (settings.ShutterSpeed.StartsWith("Auto", StringComparison.OrdinalIgnoreCase) || settings.ExposureCompensation.StartsWith("0", StringComparison.OrdinalIgnoreCase))
                {
                    controller.Exposure.TrySetAuto(true);
                }
                else
                {
                    var step = controller.Exposure.Capabilities.Step;
                    var min = controller.Exposure.Capabilities.Min;
                    var max = controller.Exposure.Capabilities.Max;
                    var factor = settings.ExposureCompensation.Contains("+") ? 1.0 : (settings.ExposureCompensation.Contains("-") ? -1.0 : 0.0);
                    controller.Exposure.TrySetValue(Math.Clamp(factor * step * 2, min, max));
                }
            }

            // White Balance / Weißabgleich
            if (controller.WhiteBalance.Capabilities.Supported)
            {
                if (settings.WhiteBalance.StartsWith("Auto", StringComparison.OrdinalIgnoreCase))
                {
                    controller.WhiteBalance.TrySetAuto(true);
                }
                else
                {
                    uint temp = DslrOptions.NormalizeWhiteBalance(settings.WhiteBalance) switch
                    {
                        "Tungsten" => 3200,
                        "Fluorescent" => 4000,
                        "Daylight" => 5400,
                        "Flash" => 5600,
                        "Cloudy" => 6500,
                        "Shade" => 7500,
                        _ => 5400
                    };
                    controller.WhiteBalance.TrySetValue(temp);
                }
            }
        }
        catch
        {
            // Ignore devices without manual controller support
        }

        return Task.CompletedTask;
    }

    private static MediaFrameSource SelectColorSource(MediaCapture capture)
    {
        var colorSources = capture.FrameSources.Values
            .Where(s => s.Info.SourceKind == MediaFrameSourceKind.Color)
            .ToList();

        if (colorSources.Count > 0)
        {
            return colorSources.FirstOrDefault(s => s.Info.MediaStreamType == MediaStreamType.VideoRecord)
                   ?? colorSources.FirstOrDefault(s => s.Info.MediaStreamType == MediaStreamType.VideoPreview)
                   ?? colorSources.First();
        }

        // Avoid Infrared sources (Surface Hello IR sensor)
        var nonIr = capture.FrameSources.Values.FirstOrDefault(s => s.Info.SourceKind != MediaFrameSourceKind.Infrared);
        if (nonIr is not null)
            return nonIr;

        return capture.FrameSources.Values.FirstOrDefault()
               ?? throw new CameraException(Lumio.Core.Localization.L.T("Camera.NoVideoSource"));
    }

    private static MediaFrameFormat? SelectFormat(MediaFrameSource source) =>
        source.SupportedFormats
            .Where(f => f.VideoFormat.Width <= MaxPreviewWidth && FrameRate(f) >= 15)
            .OrderByDescending(f => (long)f.VideoFormat.Width * f.VideoFormat.Height)
            .ThenByDescending(FrameRate)
            .FirstOrDefault()
        ?? source.SupportedFormats.FirstOrDefault();

    private static double FrameRate(MediaFrameFormat format) =>
        format.FrameRate.Denominator == 0 ? 0 : (double)format.FrameRate.Numerator / format.FrameRate.Denominator;

    private async void OnFrameArrived(MediaFrameReader sender, MediaFrameArrivedEventArgs args)
    {
        if (Interlocked.CompareExchange(ref _isProcessingFrame, 1, 0) != 0)
            return;

        try
        {
            using var frame = sender.TryAcquireLatestFrame();
            var videoFrame = frame?.VideoMediaFrame;
            if (videoFrame is null)
                return;

            SoftwareBitmap? softwareBitmap = videoFrame.SoftwareBitmap;
            bool ownsSoftwareBitmap = false;

            if (softwareBitmap is null && videoFrame.Direct3DSurface is not null)
            {
                try
                {
                    softwareBitmap = await SoftwareBitmap.CreateCopyFromSurfaceAsync(videoFrame.Direct3DSurface, BitmapAlphaMode.Premultiplied).AsTask();
                    ownsSoftwareBitmap = true;
                }
                catch
                {
                    return;
                }
            }

            if (softwareBitmap is null)
                return;

            SoftwareBitmap? converted = null;
            try
            {
                var target = (softwareBitmap.BitmapPixelFormat == BitmapPixelFormat.Bgra8 &&
                              softwareBitmap.BitmapAlphaMode == BitmapAlphaMode.Premultiplied)
                    ? softwareBitmap
                    : (converted = SoftwareBitmap.Convert(
                        softwareBitmap,
                        BitmapPixelFormat.Bgra8,
                        BitmapAlphaMode.Premultiplied));

                var width = target.PixelWidth;
                var height = target.PixelHeight;

                var pixels = new byte[width * height * 4];
                target.CopyToBuffer(pixels.AsBuffer());

                // Ensure all pixels have alpha = 255 (opaque), avoiding black screen if driver delivers alpha = 0
                for (var i = 3; i < pixels.Length; i += 4)
                {
                    pixels[i] = 255;
                }

                var liveFrame = new LiveViewFrame(pixels, FrameFormat.Bgra32, width, height, width * 4);

                TaskCompletionSource<LiveViewFrame>? pending;
                lock (_frameLock)
                {
                    pending = _nextFrame;
                    _nextFrame = null;
                }

                pending?.TrySetResult(liveFrame);
                FrameReady?.Invoke(this, liveFrame);
            }
            finally
            {
                converted?.Dispose();
                if (ownsSoftwareBitmap)
                {
                    softwareBitmap.Dispose();
                }
            }
        }
        catch
        {
            // Drop damaged frame
        }
        finally
        {
            Interlocked.Exchange(ref _isProcessingFrame, 0);
        }
    }

    private async void OnCaptureFailed(MediaCapture sender, MediaCaptureFailedEventArgs errorEventArgs)
    {
        Status = CameraStatus.Error;
        _liveViewRunning = false;
        try
        {
            await CleanupAsync();
        }
        catch { }
        StatusChanged?.Invoke(this, CameraStatus.Error);
    }

    private async Task CleanupAsync()
    {
        if (_reader is not null)
        {
            _reader.FrameArrived -= OnFrameArrived;
            if (_liveViewRunning)
            {
                _liveViewRunning = false;
                try
                {
                    await _reader.StopAsync();
                }
                catch { }
            }

            _reader.Dispose();
            _reader = null;
        }

        if (_capture is not null)
        {
            _capture.Failed -= OnCaptureFailed;
            _capture.Dispose();
            _capture = null;
        }
    }
}
#else
using System.Diagnostics;
using System.IO;
using Lumio.Core.Settings;

namespace Lumio.Camera;

/// <summary>
/// Linux / Raspberry Pi (v4l2 via ffmpeg / libcamera) and macOS (AVFoundation via ffmpeg) camera implementation,
/// with the simulated camera as fallback.
/// </summary>
public sealed class WebcamCamera : ICameraService
{
    private readonly string? _requestedDeviceId;
    private CameraStatus _status = CameraStatus.Disconnected;
    private readonly SimulatedCamera _fallback = new();

    private Process? _ffmpegProc;
    private CancellationTokenSource? _liveCts;
    private Task? _liveTask;
    private byte[]? _latestJpeg;
    private readonly object _frameLock = new();
    private bool _useFfmpeg;
    private string _activeDevice = "/dev/video0";

    public WebcamCamera(string? deviceId)
    {
        _requestedDeviceId = deviceId;
        _fallback.FrameReady += (s, f) =>
        {
            if (!_useFfmpeg)
                FrameReady?.Invoke(this, f);
        };
    }

    public string DisplayName { get; private set; } = Lumio.Core.Localization.L.T("Camera.UsbWebcam");

    public CameraStatus Status
    {
        get => _status;
        private set
        {
            if (_status == value)
                return;
            _status = value;
            StatusChanged?.Invoke(this, value);
        }
    }

    public event EventHandler<CameraStatus>? StatusChanged;
    public event EventHandler<LiveViewFrame>? FrameReady;

    public static Task<IReadOnlyList<CameraDeviceInfo>> FindDevicesAsync()
    {
        var list = new List<CameraDeviceInfo>();
        if (OperatingSystem.IsMacOS())
        {
            list.AddRange(FindMacDevices());
            if (list.Count == 0)
                list.Add(new CameraDeviceInfo("simulated", Lumio.Core.Localization.L.T("Camera.Virtual")));
            return Task.FromResult<IReadOnlyList<CameraDeviceInfo>>(list);
        }

        try
        {
            // Scan /sys/class/video4linux to get accurate camera names (e.g. "Anker PowerConf C200")
            if (Directory.Exists("/sys/class/video4linux"))
            {
                var dirs = Directory.GetDirectories("/sys/class/video4linux");
                foreach (var dir in dirs.OrderBy(d => d))
                {
                    var node = Path.GetFileName(dir); // e.g. "video0"
                    var devPath = $"/dev/{node}";
                    if (!File.Exists(devPath))
                        continue;

                    var nameFile = Path.Combine(dir, "name");
                    var name = File.Exists(nameFile) ? File.ReadAllText(nameFile).Trim() : Lumio.Core.Localization.L.F("Camera.UsbWebcamNode", node);
                    list.Add(new CameraDeviceInfo(devPath, name));
                }
            }
            else
            {
                // Fallback /dev/video*
                foreach (var dev in Directory.GetFiles("/dev", "video*").OrderBy(d => d))
                {
                    list.Add(new CameraDeviceInfo(dev, Lumio.Core.Localization.L.F("Camera.UsbWebcamNode", Path.GetFileName(dev))));
                }
            }

            // Check for Raspberry Pi camera module via rpicam-still / libcamera-still
            if (File.Exists("/usr/bin/rpicam-still") || File.Exists("/usr/bin/libcamera-still"))
            {
                list.Insert(0, new CameraDeviceInfo("rpicam", Lumio.Core.Localization.L.T("Camera.RaspberryPiModule")));
            }
        }
        catch { }

        if (list.Count == 0)
        {
            list.Add(new CameraDeviceInfo("simulated", Lumio.Core.Localization.L.T("Camera.Virtual")));
        }

        return Task.FromResult<IReadOnlyList<CameraDeviceInfo>>(list);
    }

    private const string MacDevicePrefix = "avf:";

    private static bool IsFfmpegDevice(string id) =>
        id.StartsWith("/dev/video", StringComparison.Ordinal) || id.StartsWith(MacDevicePrefix, StringComparison.Ordinal);

    /// <summary>ffmpeg input options for a v4l2 node (Linux) or an AVFoundation camera name (macOS).</summary>
    private static string InputArguments(string device, int width, int height)
    {
        if (device.StartsWith(MacDevicePrefix, StringComparison.Ordinal))
        {
            // AVFoundation rejects ffmpeg's default 29.97 fps on most cameras; "name:none" = video without audio
            var name = device[MacDevicePrefix.Length..].Replace("\"", "\\\"");
            return $"-f avfoundation -framerate 30 -pixel_format nv12 -video_size {width}x{height} -i \"{name}:none\"";
        }
        return $"-f v4l2 -video_size {width}x{height} -i \"{device}\"";
    }

    /// <summary>Cameras macOS offers through AVFoundation (built-in FaceTime camera, USB webcams, iPhone Continuity Camera).</summary>
    private static List<CameraDeviceInfo> FindMacDevices()
    {
        var list = new List<CameraDeviceInfo>();
        var ffmpeg = Lumio.Core.ExternalTools.Find("ffmpeg");
        if (ffmpeg is null)
            return list;

        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = ffmpeg,
                Arguments = "-hide_banner -f avfoundation -list_devices true -i \"\"",
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            if (proc is null)
                return list;

            // [AVFoundation indev @ 0x...] AVFoundation video devices:
            // [AVFoundation indev @ 0x...] [0] FaceTime HD Camera
            // [AVFoundation indev @ 0x...] [1] Capture screen 0
            // [AVFoundation indev @ 0x...] AVFoundation audio devices:
            var output = proc.StandardError.ReadToEnd();
            proc.WaitForExit(3000);

            var inVideo = false;
            foreach (var raw in output.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Contains("video devices:", StringComparison.OrdinalIgnoreCase)) { inVideo = true; continue; }
                if (line.Contains("audio devices:", StringComparison.OrdinalIgnoreCase)) { inVideo = false; continue; }
                if (!inVideo)
                    continue;

                var match = System.Text.RegularExpressions.Regex.Match(line, @"\]\s*\[(\d+)\]\s+(.+?)(?:\s+\[uid:[^\]]*\])?$");
                if (!match.Success)
                    continue;
                var name = match.Groups[2].Value.Trim();
                if (name.StartsWith("Capture screen", StringComparison.OrdinalIgnoreCase))
                    continue;
                list.Add(new CameraDeviceInfo(MacDevicePrefix + name, name));
            }
        }
        catch
        {
            // ffmpeg missing or not runnable
        }
        return list;
    }

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        Status = CameraStatus.Connecting;

        var devices = await FindDevicesAsync();
        var selected = (!string.IsNullOrEmpty(_requestedDeviceId)
            ? devices.FirstOrDefault(d => d.Id == _requestedDeviceId)
            : null)
            ?? devices.FirstOrDefault(d => IsFfmpegDevice(d.Id))
            ?? devices.FirstOrDefault();

        if (selected is not null && IsFfmpegDevice(selected.Id))
        {
            _activeDevice = selected.Id;
            DisplayName = selected.Name;
            _useFfmpeg = true;
            Status = CameraStatus.Connected;
            return;
        }

        _useFfmpeg = false;
        await _fallback.ConnectAsync(cancellationToken);
        DisplayName = _fallback.DisplayName;
        Status = CameraStatus.Connected;
    }

    public async Task StartLiveViewAsync(CancellationToken cancellationToken = default)
    {
        if (!_useFfmpeg)
        {
            await _fallback.StartLiveViewAsync(cancellationToken);
            return;
        }

        if (_ffmpegProc is not null)
            return;

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = Lumio.Core.ExternalTools.Resolve("ffmpeg"),
                Arguments = $"-hide_banner -loglevel error {InputArguments(_activeDevice, 1280, 720)} -r 25 -f image2pipe -vcodec mjpeg -q:v 3 pipe:1",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            var proc = Process.Start(psi);
            if (proc is null)
                throw new InvalidOperationException(Lumio.Core.Localization.L.T("Camera.FfmpegFailed"));

            _ffmpegProc = proc;
            _liveCts = new CancellationTokenSource();
            var token = _liveCts.Token;

            _liveTask = Task.Run(() => ReadFfmpegStreamAsync(proc.StandardOutput.BaseStream, token), CancellationToken.None);
        }
        catch (Exception)
        {
            // If ffmpeg fails, seamlessly fall back to simulated camera
            _useFfmpeg = false;
            await _fallback.ConnectAsync(cancellationToken);
            await _fallback.StartLiveViewAsync(cancellationToken);
        }
    }

    private async Task ReadFfmpegStreamAsync(Stream stream, CancellationToken token)
    {
        using var buffered = new BufferedStream(stream, 65536);
        using var ms = new MemoryStream();
        int b;
        int prev = -1;

        try
        {
            while (!token.IsCancellationRequested && (b = buffered.ReadByte()) != -1)
            {
                if (prev == 0xFF && b == 0xD8)
                {
                    ms.SetLength(0);
                    ms.WriteByte(0xFF);
                    ms.WriteByte(0xD8);
                }
                else if (ms.Length > 0)
                {
                    ms.WriteByte((byte)b);
                    if (prev == 0xFF && b == 0xD9)
                    {
                        var jpeg = ms.ToArray();
                        lock (_frameLock)
                        {
                            _latestJpeg = jpeg;
                        }
                        FrameReady?.Invoke(this, new LiveViewFrame(jpeg, FrameFormat.Jpeg, 1280, 720, 0));
                    }
                }
                prev = b;
            }
        }
        catch (OperationCanceledException) { }
        catch { }
    }

    public async Task StopLiveViewAsync()
    {
        if (!_useFfmpeg)
        {
            await _fallback.StopLiveViewAsync();
            return;
        }

        _liveCts?.Cancel();
        if (_ffmpegProc is not null)
        {
            try
            {
                if (!_ffmpegProc.HasExited)
                    _ffmpegProc.Kill();
            }
            catch { }
            _ffmpegProc.Dispose();
            _ffmpegProc = null;
        }

        if (_liveTask is not null)
        {
            try { await _liveTask.ConfigureAwait(false); } catch { }
            _liveTask = null;
        }

        _liveCts?.Dispose();
        _liveCts = null;
    }

    public async Task<CapturedPhoto> CapturePhotoAsync(CancellationToken cancellationToken = default)
    {
        if (_useFfmpeg)
        {
            byte[]? copy = null;
            lock (_frameLock)
            {
                copy = _latestJpeg;
            }

            if (copy is not null && copy.Length > 0)
            {
                return new CapturedPhoto(copy, DateTimeOffset.Now);
            }

            // If not in live view, capture single frame via ffmpeg
            try
            {
                var tempFile = Path.Combine(Path.GetTempPath(), $"webcam_{Guid.NewGuid():N}.jpg");
                using var proc = Process.Start(new ProcessStartInfo
                {
                    FileName = Lumio.Core.ExternalTools.Resolve("ffmpeg"),
                    Arguments = $"-y -hide_banner -loglevel error {InputArguments(_activeDevice, 1920, 1080)} -vframes 1 \"{tempFile}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                });
                if (proc is not null)
                {
                    await proc.WaitForExitAsync(cancellationToken);
                    if (File.Exists(tempFile))
                    {
                        var bytes = await File.ReadAllBytesAsync(tempFile, cancellationToken);
                        try { File.Delete(tempFile); } catch { }
                        return new CapturedPhoto(bytes, DateTimeOffset.Now);
                    }
                }
            }
            catch { }
        }

        // Try Raspberry Pi Camera tool (rpicam-still or libcamera-still)
        var cmd = File.Exists("/usr/bin/rpicam-still") ? "rpicam-still" : (File.Exists("/usr/bin/libcamera-still") ? "libcamera-still" : null);
        if (cmd is not null)
        {
            var tempFile = Path.Combine(Path.GetTempPath(), $"rpicam_{Guid.NewGuid():N}.jpg");
            try
            {
                using var proc = Process.Start(new ProcessStartInfo
                {
                    FileName = cmd,
                    Arguments = $"-t 500 -o \"{tempFile}\" --width 1920 --height 1080 -n",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                });
                if (proc is not null)
                {
                    await proc.WaitForExitAsync(cancellationToken);
                    if (File.Exists(tempFile))
                    {
                        var bytes = await File.ReadAllBytesAsync(tempFile, cancellationToken);
                        return new CapturedPhoto(bytes, DateTimeOffset.Now);
                    }
                }
            }
            catch { }
            finally
            {
                try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }
            }
        }

        return await _fallback.CapturePhotoAsync(cancellationToken);
    }

    public Task ApplySettingsAsync(DslrCameraSettings settings, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        await StopLiveViewAsync();
        await _fallback.DisposeAsync();
        Status = CameraStatus.Disconnected;
    }
}
#endif
