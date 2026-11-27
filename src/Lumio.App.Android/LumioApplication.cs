using System;
using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace Lumio.App.Android;

/// <summary>
/// Avalonia 12 starts the app from the Android application (the main view is created here, before any activity).
/// Settings are loaded in the main view's constructor, so the shared photo folder must be known before that.
/// </summary>
[Application]
public class LumioApplication : AvaloniaAndroidApplication<Lumio.App.Avalonia.App>
{
    protected LumioApplication(IntPtr javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }

    public override void OnCreate()
    {
        // Photos go to the shared "Pictures/Lumio" folder (visible in Google Photos / Files, deletable there)
        // instead of the app's private storage
        AndroidPhotoStorage.Configure(this);
        base.OnCreate();
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        return base.CustomizeAppBuilder(builder)
            .WithInterFont()
            // EGL rendering deadlocks the UI thread inside a synchronous compositor render on some GPUs
            // (e.g. Pixel 10 / PowerVR): dispatcher posts and timers never run, so the UI stops responding.
            // Vulkan only renders a black screen there, so use software rendering.
            .With(new AndroidPlatformOptions { RenderingMode = [AndroidRenderingMode.Software] });
    }
}
