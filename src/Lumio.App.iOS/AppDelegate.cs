using Avalonia;
using Avalonia.iOS;
using Foundation;
using Lumio.Camera;
using Lumio.Core.Settings;
using UIKit;

namespace Lumio.App.iOS;

[Register("AppDelegate")]
public partial class AppDelegate : AvaloniaAppDelegate<Lumio.App.Avalonia.App>
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        // Hooks must be in place before the main view is created: it starts the camera right away
        RegisterPlatformServices();
        return base.CustomizeAppBuilder(builder).WithInterFont();
    }

    private static void RegisterPlatformServices()
    {
        // Photos go to the app's Documents folder, which the Files app shows as "Auf meinem iPad > Lumio"
        BoothSettings.PlatformPicturesFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        // Cameras: iPad front/back camera and, from iPadOS 17, USB-C webcams (UVC, e.g. Nikon Z 50 II streaming)
        CameraManager.CustomCameraDiscovery = () => Task.FromResult(IosCameraService.FindConnectedDevices());
        CameraManager.CustomCameraFactory = settings =>
            settings.CameraBackend == CameraBackend.Simulated ? new SimulatedCamera() : new IosCameraService(settings);

        // Printing: no printer drivers on iPadOS - find the Selphy (AirPrint/IPP) in the WLAN and print to it directly
        IosNetworkPrinters.Start();
        Lumio.Printing.SelphyPrintService.CustomPrinterDiscovery = IosNetworkPrinters.GetPrinters;
        Lumio.Printing.SelphyPrintService.CustomPrintHandler = IosNetworkPrinters.PrintAsync;

        // Kiosk: the screen must not dim or lock during the event
        UIApplication.SharedApplication.IdleTimerDisabled = true;
    }
}
