using System;
using System.Diagnostics;

namespace DontWasteYourGame.Window;

/// <summary>Apre le pagine web nel browser predefinito.</summary>
public static class Browser
{
    public static void Open(string url)
    {
        // Gli indirizzi arrivano da Internet: si accettano solo pagine web, mai file o programmi.
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
    }
}
