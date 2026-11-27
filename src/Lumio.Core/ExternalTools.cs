namespace Lumio.Core;

/// <summary>
/// Finds command line tools such as ffmpeg and gphoto2. An app started from the macOS Finder only gets the
/// system PATH (/usr/bin:/bin:...), so Homebrew's folders are searched explicitly.
/// </summary>
public static class ExternalTools
{
    private static readonly string[] ExtraUnixFolders =
    [
        "/opt/homebrew/bin", // Homebrew on Apple silicon
        "/usr/local/bin",    // Homebrew on Intel Macs, self-built tools
        "/opt/local/bin",    // MacPorts
        "/usr/bin",
        "/bin",
    ];

    /// <summary>
    /// Tools shipped inside the macOS app bundle (Lumio.app/Contents/Resources/tools), so guests' hosts need
    /// no Homebrew. Null when Lumio runs without a bundle.
    /// </summary>
    private static readonly string? BundledToolsFolder = FindBundledTools();

    private static string? FindBundledTools()
    {
        try
        {
            // AppContext.BaseDirectory = Lumio.app/Contents/MacOS/
            var tools = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Resources", "tools"));
            if (!Directory.Exists(Path.Combine(tools, "bin")))
                return null;

            // gphoto2 loads its camera and USB drivers from these folders; child processes inherit them
            var camlibs = Directory.GetDirectories(Path.Combine(tools, "libgphoto2")).FirstOrDefault();
            var iolibs = Directory.GetDirectories(Path.Combine(tools, "libgphoto2_port")).FirstOrDefault();
            if (camlibs is not null)
                Environment.SetEnvironmentVariable("CAMLIBS", camlibs);
            if (iolibs is not null)
                Environment.SetEnvironmentVariable("IOLIBS", iolibs);
            return Path.Combine(tools, "bin");
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Full path of <paramref name="name"/>, or the bare name when it is not found (Process.Start then searches PATH).</summary>
    public static string Resolve(string name) => Find(name) ?? name;

    /// <summary>
    /// macOS claims every USB camera for Photos/Image Capture (ptpcamerad), which blocks gphoto2. The daemon runs
    /// as the logged-in user, so Lumio may stop it; macOS restarts it on demand later.
    /// </summary>
    public static void ReleaseCameraFromMacOS()
    {
        if (!OperatingSystem.IsMacOS())
            return;
        try
        {
            using var proc = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "/usr/bin/killall",
                Arguments = "-9 ptpcamerad PTPCamera",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
            });
            proc?.WaitForExit(2000);
        }
        catch
        {
            // Not running
        }
    }

    /// <summary>Full path of <paramref name="name"/>, or null when it is not installed.</summary>
    public static string? Find(string name)
    {
        if (OperatingSystem.IsWindows() || Path.IsPathRooted(name))
            return File.Exists(name) ? name : null;

        var pathFolders = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);

        IEnumerable<string> folders = pathFolders.Concat(ExtraUnixFolders);
        if (BundledToolsFolder is not null)
            folders = folders.Prepend(BundledToolsFolder);

        foreach (var folder in folders)
        {
            try
            {
                var candidate = Path.Combine(folder, name);
                if (File.Exists(candidate))
                    return candidate;
            }
            catch
            {
                // Malformed PATH entry
            }
        }
        return null;
    }
}
