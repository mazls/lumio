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
                return new DigiCamStatus(true, true, $"Aktiv · Kamera: {cam}", true, cam, hasProc);
            }
            return new DigiCamStatus(true, false, "Aktiv (Webserver bereit, aber keine Kamera erkannt)", true, null, hasProc);
        }
        catch
        {
            if (hasProc)
            {
                return new DigiCamStatus(true, false, "digiCamControl startet... (Webserver noch nicht bereit)", false, null, true);
            }
            return new DigiCamStatus(false, false, "digiCamControl ist derzeit nicht aktiv", false, null, false);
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
