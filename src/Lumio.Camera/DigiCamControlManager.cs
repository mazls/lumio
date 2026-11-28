using System.Diagnostics;
using System.Net.Http;

namespace Lumio.Camera;

/// <summary>
/// Checks for a digiCamControl instance the user started themselves (optional DSLR bridge over its HTTP web server).
/// Lumio never launches, configures or stops digiCamControl - its own DSLR driver needs no external program.
/// </summary>
public static class DigiCamControlManager
{
    private static readonly HttpClient HttpClient = new() { Timeout = TimeSpan.FromSeconds(2) };

    public static async Task<DigiCamStatus> GetStatusAsync(string url)
    {
        bool hasProc = false;
        if (OperatingSystem.IsWindows())
        {
            try { hasProc = Process.GetProcessesByName("CameraControl").Length > 0; } catch { }
        }

        try
        {
            var res = await HttpClient.GetStringAsync($"{url.TrimEnd('/')}/?slc=get&param1=camera");
            var cam = res?.Trim() ?? "";
            bool hasCam = !string.IsNullOrWhiteSpace(cam) && !cam.StartsWith("Unknown", StringComparison.OrdinalIgnoreCase) && cam != "null";
            if (hasCam)
            {
                return new DigiCamStatus(true, true, Lumio.Core.Localization.L.F("DigiCam.ActiveCamera", cam), true, cam, hasProc);
            }
            return new DigiCamStatus(true, false, Lumio.Core.Localization.L.T("DigiCam.ActiveNoCamera"), true, null, hasProc);
        }
        catch
        {
            if (hasProc)
            {
                return new DigiCamStatus(true, false, Lumio.Core.Localization.L.T("DigiCam.Starting"), false, null, true);
            }
            return new DigiCamStatus(false, false, Lumio.Core.Localization.L.T("DigiCam.Inactive"), false, null, false);
        }
    }
}

public readonly record struct DigiCamStatus(
    bool IsRunning,
    bool IsConnected,
    string Message,
    bool IsReachable = false,
    string? ConnectedCamera = null,
    bool IsProcessRunning = false
);
