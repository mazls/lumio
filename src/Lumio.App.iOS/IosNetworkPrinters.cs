using System.Collections.Concurrent;
using System.Text;
using Foundation;
using Lumio.Printing;
using UIKit;

namespace Lumio.App.iOS;

/// <summary>
/// Finds IPP printers (AirPrint / IPP Everywhere, e.g. Canon Selphy over WLAN) with Bonjour and prints JPEGs to
/// them directly, without the system print dialog in front of guests. iPadOS blocks the raw mDNS multicast of
/// <see cref="NetworkPrinterDiscovery"/> for apps without a special entitlement, Bonjour is allowed.
/// </summary>
internal static class IosNetworkPrinters
{
    private static readonly ConcurrentDictionary<string, Uri> Printers = new();
    private static readonly List<NSNetService> Resolving = [];
    private static NSNetServiceBrowser? _browser;

    public static void Start()
    {
        UIApplication.SharedApplication.InvokeOnMainThread(() =>
        {
            if (_browser is not null)
                return;

#pragma warning disable CA1422 // NSNetService is superseded by Network.framework, still works
            _browser = new NSNetServiceBrowser();
            _browser.FoundService += (_, e) =>
            {
                var service = e.Service;
                lock (Resolving)
                    Resolving.Add(service); // keep a reference until resolved
                service.AddressResolved += (_, _) => OnResolved(service);
                service.ResolveFailure += (_, _) => Forget(service);
                service.Resolve(5.0);
            };
            _browser.ServiceRemoved += (_, e) =>
            {
                foreach (var name in Printers.Keys.Where(n => n.Contains(e.Service.Name, StringComparison.OrdinalIgnoreCase)))
                    Printers.TryRemove(name, out Uri? _);
            };
            _browser.SearchForServices("_ipp._tcp.", "local.");
#pragma warning restore CA1422
        });
    }

    public static IReadOnlyList<PrinterDeviceInfo> GetPrinters() =>
        Printers.Keys
            .OrderByDescending(SelphyPrintService.IsSelphyName)
            .ThenBy(name => name)
            .Select(name => new PrinterDeviceInfo(name, SelphyPrintService.IsSelphyName(name), false))
            .ToList();

    public static Task PrintAsync(byte[] jpeg, string? printerName, int copies, bool borderless, CancellationToken cancellationToken)
    {
        if (printerName is null || !Printers.TryGetValue(printerName, out var uri))
        {
            throw new InvalidOperationException(
                "Kein Drucker im WLAN gefunden. Bitte den Selphy einschalten und mit demselben WLAN wie das iPad verbinden.");
        }
        return IppPrintClient.PrintJpegAsync(uri, jpeg, copies, borderless, cancellationToken);
    }

#pragma warning disable CA1422
    private static void OnResolved(NSNetService service)
    {
        try
        {
            var host = service.HostName?.TrimEnd('.');
            if (string.IsNullOrEmpty(host))
                return;

            string? path = null, model = null;
            if (service.GetTxtRecordData() is { } txtData)
            {
                var txt = NSNetService.DictionaryFromTxtRecord(txtData);
                path = TxtValue(txt, "rp");
                model = TxtValue(txt, "ty");
            }

            var name = (model ?? service.Name ?? "Netzwerkdrucker").Replace(" HTTP", "", StringComparison.OrdinalIgnoreCase).Trim();
            Printers[name + NetworkPrinterDiscovery.NameSuffix] =
                new Uri($"http://{host}:{service.Port}/{(path ?? "ipp/print").TrimStart('/')}");
        }
        catch
        {
            // Broken TXT record: skip this printer
        }
        finally
        {
            Forget(service);
        }
    }

    private static string? TxtValue(NSDictionary txt, string key) =>
        txt.TryGetValue(new NSString(key), out var value) && value is NSData { Length: > 0 } data
            ? Encoding.UTF8.GetString(data.ToArray())
            : null;
#pragma warning restore CA1422

    private static void Forget(NSNetService service)
    {
        lock (Resolving)
            Resolving.Remove(service);
    }
}
