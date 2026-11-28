using AVFoundation;
using CoreFoundation;
using CoreMedia;
using CoreVideo;
using Foundation;
using Lumio.Core.Camera;
using Lumio.Core.Settings;
using SkiaSharp;
using UIKit;

namespace Lumio.App.iOS;

/// <summary>
/// iPad camera through AVFoundation: the built-in front/back cameras and, from iPadOS 17, USB-C webcams (UVC).
/// Live view frames arrive as BGRA; a photo is the latest full 1080p frame, encoded as JPEG (never mirrored).
/// </summary>
internal sealed class IosCameraService : ICameraService
{
    private const string IdPrefix = "ios:";
    private const long LiveFrameIntervalMs = 66; // ~15 fps, the UI renders no faster

    private readonly BoothSettings _settings;
    private readonly DispatchQueue _queue = new("io.github.mazls.lumio.camera");
    private readonly object _frameLock = new();

    private AVCaptureSession? _session;
    private AVCaptureDevice? _device;
    private AVCaptureVideoDataOutput? _output;
    private FrameDelegate? _delegate;
    private NSObject? _orientationObserver;
    private CameraStatus _status = CameraStatus.Disconnected;
    private volatile bool _liveView;
    private long _lastLiveFrameTicks;

    private byte[]? _latestPixels;
    private int _latestWidth, _latestHeight, _latestStride;

    public IosCameraService(BoothSettings settings) => _settings = settings;

    public string DisplayName { get; private set; } = Lumio.Core.Localization.L.T("Ios.CameraDefaultName");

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

    public static IReadOnlyList<CameraDeviceInfo> FindConnectedDevices() =>
        DiscoverDevices().Select(d => new CameraDeviceInfo(IdPrefix + d.UniqueID, DeviceName(d))).ToList();

    private static AVCaptureDevice[] DiscoverDevices()
    {
        var types = new List<AVCaptureDeviceType> { AVCaptureDeviceType.BuiltInWideAngleCamera };
        if (OperatingSystem.IsIOSVersionAtLeast(17))
            types.Add(AVCaptureDeviceType.External);

        try
        {
            using var discovery = AVCaptureDeviceDiscoverySession.Create(
                types.ToArray(), AVMediaTypes.Video, AVCaptureDevicePosition.Unspecified);
            return discovery.Devices;
        }
        catch
        {
            return [];
        }
    }

    private static bool IsExternal(AVCaptureDevice device) =>
        OperatingSystem.IsIOSVersionAtLeast(17) && device.DeviceType == AVCaptureDeviceType.External;

    private static string DeviceName(AVCaptureDevice device) =>
        (IsExternal(device) ? "🎥 " : "📱 ") + PlainName(device);

    private static string PlainName(AVCaptureDevice device) =>
        IsExternal(device) ? $"{device.LocalizedName} (USB)"
        : device.Position == AVCaptureDevicePosition.Front ? Lumio.Core.Localization.L.T("Ios.FrontName")
        : Lumio.Core.Localization.L.T("Ios.BackName");

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (Status == CameraStatus.Connected)
            return;
        Status = CameraStatus.Connecting;

        if (!await AVCaptureDevice.RequestAccessForMediaTypeAsync(AVAuthorizationMediaType.Video).ConfigureAwait(false))
        {
            Status = CameraStatus.Error;
            throw new CameraException(Lumio.Core.Localization.L.T("Ios.CameraDenied"));
        }

        var device = SelectDevice();
        if (device is null)
        {
            Status = CameraStatus.Error;
            throw new CameraException(Lumio.Core.Localization.L.T("Ios.NoCamera"));
        }

        try
        {
            var session = new AVCaptureSession();
            session.BeginConfiguration();
            session.SessionPreset = session.CanSetSessionPreset(AVCaptureSession.Preset1920x1080)
                ? AVCaptureSession.Preset1920x1080
                : AVCaptureSession.Preset1280x720;

            var input = AVCaptureDeviceInput.FromDevice(device, out var error);
            if (input is null || !session.CanAddInput(input))
                throw new CameraException(Lumio.Core.Localization.L.F("Ios.OpenFailed", error?.LocalizedDescription));
            session.AddInput(input);

            var output = new AVCaptureVideoDataOutput
            {
                AlwaysDiscardsLateVideoFrames = true,
                WeakVideoSettings = new CVPixelBufferAttributes { PixelFormatType = CVPixelFormatType.CV32BGRA }.Dictionary,
            };
            _delegate = new FrameDelegate(this);
            output.SetSampleBufferDelegate(_delegate, _queue);
            if (!session.CanAddOutput(output))
                throw new CameraException(Lumio.Core.Localization.L.T("Ios.FrameUnreadable"));
            session.AddOutput(output);
            session.CommitConfiguration();

            _session = session;
            _device = device;
            _output = output;
            DisplayName = PlainName(device);

            ConfigureConnection();
            _orientationObserver = UIDevice.Notifications.ObserveOrientationDidChange((_, _) => ConfigureConnection());

            await Task.Run(session.StartRunning, cancellationToken).ConfigureAwait(false);
            Status = CameraStatus.Connected;
        }
        catch (Exception ex) when (ex is not CameraException)
        {
            Status = CameraStatus.Error;
            throw new CameraException(Lumio.Core.Localization.L.F("Ios.OpenError", ex.Message), ex);
        }
    }

    private AVCaptureDevice? SelectDevice()
    {
        var devices = DiscoverDevices();
        var requested = _settings.WebcamDeviceId;
        if (requested?.StartsWith(IdPrefix, StringComparison.Ordinal) == true)
        {
            var id = requested[IdPrefix.Length..];
            if (devices.FirstOrDefault(d => d.UniqueID == id) is { } chosen)
                return chosen;
        }

        // A plugged-in USB camera wins, then the selfie camera (guests see themselves), then the back camera
        return devices.FirstOrDefault(IsExternal)
               ?? devices.FirstOrDefault(d => d.Position == AVCaptureDevicePosition.Front)
               ?? devices.FirstOrDefault();
    }

    /// <summary>Frames of the built-in cameras are turned upright for the current screen orientation; saved photos are never mirrored.</summary>
    private void ConfigureConnection()
    {
        UIApplication.SharedApplication.InvokeOnMainThread(() =>
        {
            var connection = _output?.ConnectionFromMediaType(AVMediaTypes.Video.GetConstant()!);
            if (connection is null || _device is null)
                return;

            if (connection.SupportsVideoMirroring)
            {
                connection.AutomaticallyAdjustsVideoMirroring = false;
                connection.VideoMirrored = false;
            }

            if (IsExternal(_device))
                return; // USB cameras do not turn with the iPad

            var interfaceOrientation = UIApplication.SharedApplication.ConnectedScenes
                .OfType<UIWindowScene>()
                .FirstOrDefault()?.InterfaceOrientation ?? UIInterfaceOrientation.LandscapeRight;

#pragma warning disable CA1422 // VideoOrientation is superseded by VideoRotationAngle on iOS 17, still works there
            if (connection.SupportsVideoOrientation)
            {
                connection.VideoOrientation = interfaceOrientation switch
                {
                    UIInterfaceOrientation.Portrait => AVCaptureVideoOrientation.Portrait,
                    UIInterfaceOrientation.PortraitUpsideDown => AVCaptureVideoOrientation.PortraitUpsideDown,
                    UIInterfaceOrientation.LandscapeLeft => AVCaptureVideoOrientation.LandscapeLeft,
                    _ => AVCaptureVideoOrientation.LandscapeRight,
                };
            }
#pragma warning restore CA1422
        });
    }

    private void OnFrame(CVPixelBuffer pixelBuffer)
    {
        var now = Environment.TickCount64;
        var deliver = _liveView && now - _lastLiveFrameTicks >= LiveFrameIntervalMs;
        // Without live view, keep a fresh frame for the photo a few times per second only
        if (!deliver && now - _lastLiveFrameTicks < 250)
            return;
        _lastLiveFrameTicks = now;

        pixelBuffer.Lock(CVPixelBufferLock.ReadOnly);
        byte[] pixels;
        int width, height, stride;
        try
        {
            width = (int)pixelBuffer.Width;
            height = (int)pixelBuffer.Height;
            stride = (int)pixelBuffer.BytesPerRow;
            pixels = new byte[stride * height];
            System.Runtime.InteropServices.Marshal.Copy(pixelBuffer.BaseAddress, pixels, 0, pixels.Length);
        }
        finally
        {
            pixelBuffer.Unlock(CVPixelBufferLock.ReadOnly);
        }

        lock (_frameLock)
        {
            _latestPixels = pixels;
            _latestWidth = width;
            _latestHeight = height;
            _latestStride = stride;
        }

        if (deliver)
            FrameReady?.Invoke(this, new LiveViewFrame(pixels, FrameFormat.Bgra32, width, height, stride));
    }

    public Task StartLiveViewAsync(CancellationToken cancellationToken = default)
    {
        _liveView = true;
        return Task.CompletedTask;
    }

    public Task StopLiveViewAsync()
    {
        _liveView = false;
        return Task.CompletedTask;
    }

    public async Task<CapturedPhoto> CapturePhotoAsync(CancellationToken cancellationToken = default)
    {
        if (Status != CameraStatus.Connected)
            throw new CameraException(Lumio.Core.Localization.L.T("Camera.NotReadyForPhoto"));

        // Wait briefly for a first frame right after connecting
        for (var i = 0; i < 40 && _latestPixels is null; i++)
            await Task.Delay(50, cancellationToken).ConfigureAwait(false);

        byte[]? pixels;
        int width, height, stride;
        lock (_frameLock)
        {
            pixels = _latestPixels;
            width = _latestWidth;
            height = _latestHeight;
            stride = _latestStride;
        }
        if (pixels is null)
            throw new TimeoutException(Lumio.Core.Localization.L.T("Camera.NoFrameForPhoto"));

        return await Task.Run(() =>
        {
            var info = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Opaque);
            using var image = SKImage.FromPixelCopy(info, pixels, stride);
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, 95);
            return new CapturedPhoto(data.ToArray(), DateTimeOffset.Now);
        }, cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        _liveView = false;
        _orientationObserver?.Dispose();
        _orientationObserver = null;

        if (_session is { } session)
        {
            await Task.Run(session.StopRunning).ConfigureAwait(false);
            session.Dispose();
            _session = null;
        }
        _output?.Dispose();
        _output = null;
        _delegate?.Dispose();
        _delegate = null;
        _device = null;
        lock (_frameLock)
            _latestPixels = null;
        Status = CameraStatus.Disconnected;
    }

    private sealed class FrameDelegate : AVCaptureVideoDataOutputSampleBufferDelegate
    {
        private readonly IosCameraService _owner;

        public FrameDelegate(IosCameraService owner) => _owner = owner;

        public override void DidOutputSampleBuffer(AVCaptureOutput captureOutput, CMSampleBuffer sampleBuffer, AVCaptureConnection connection)
        {
            try
            {
                // The buffer must be released right away, otherwise AVFoundation runs out of buffers and stops
                using var pixelBuffer = sampleBuffer.GetImageBuffer() as CVPixelBuffer;
                if (pixelBuffer is not null)
                    _owner.OnFrame(pixelBuffer);
            }
            catch
            {
                // A broken frame must not stop the capture queue
            }
            finally
            {
                sampleBuffer.Dispose();
            }
        }
    }
}
