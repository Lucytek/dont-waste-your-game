using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media;

namespace DontWasteYourGame.Window;

/// <summary>Colora la barra del titolo come il resto della finestra.</summary>
public static class TitleBar
{
    private const int UseDarkMode = 20;
    private const int CaptionColor = 35;

    public static void Paint(System.Windows.Window window, Color color)
    {
        var handle = new WindowInteropHelper(window).Handle;
        var dark = 1;
        var colorRef = color.R | color.G << 8 | color.B << 16;
        // Su Windows 10 il colore non è disponibile: la chiamata non ha effetto e resta la barra scura.
        DwmSetWindowAttribute(handle, UseDarkMode, ref dark, sizeof(int));
        DwmSetWindowAttribute(handle, CaptionColor, ref colorRef, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
