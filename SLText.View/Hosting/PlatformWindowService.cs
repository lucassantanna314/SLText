using Silk.NET.Windowing;
using System.Runtime.InteropServices;

namespace SLText.View.Hosting;

/// <summary>Particularidades de plataforma da janela. No-op fora do Windows.</summary>
public static class PlatformWindowService
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

    public static void ApplyDarkTitleBar(IWindow window)
    {
        if (!OperatingSystem.IsWindows()) return;

        var win32 = window.Native?.Win32;
        if (!win32.HasValue) return;

        int useDarkMode = 1;
        DwmSetWindowAttribute(win32.Value.Hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDarkMode, sizeof(int));
    }
}
