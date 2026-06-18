using System.Runtime.InteropServices;

namespace WallpaperAI.Services;

public static class DesktopWorkerWindow
{
    private const int SwpNoActivate = 0x0010;
    private const int SwpShowWindow = 0x0040;

    public static nint GetWallpaperHost()
    {
        var progman = FindWindow("Progman", null);
        SendMessageTimeout(
            progman,
            0x052C,
            nint.Zero,
            nint.Zero,
            SendMessageTimeoutFlags.Normal,
            1000,
            out _);

        nint workerW = nint.Zero;
        EnumWindows((topHandle, _) =>
        {
            var shellView = FindWindowEx(topHandle, nint.Zero, "SHELLDLL_DefView", null);
            if (shellView != nint.Zero)
            {
                workerW = FindWindowEx(nint.Zero, topHandle, "WorkerW", null);
            }

            return true;
        }, nint.Zero);

        return workerW != nint.Zero ? workerW : progman;
    }

    public static void AttachToDesktop(nint childHandle)
    {
        var host = GetWallpaperHost();
        if (host == nint.Zero || childHandle == nint.Zero)
        {
            return;
        }

        SetParent(childHandle, host);

        var width = GetSystemMetrics(SystemMetric.CxVirtualScreen);
        var height = GetSystemMetrics(SystemMetric.CyVirtualScreen);
        var x = GetSystemMetrics(SystemMetric.XVirtualScreen);
        var y = GetSystemMetrics(SystemMetric.YVirtualScreen);

        SetWindowPos(childHandle, nint.Zero, x, y, width, height, SwpNoActivate | SwpShowWindow);
    }

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern nint FindWindow(string className, string? windowName);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern nint FindWindowEx(nint parentHandle, nint childAfter, string className, string? windowName);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, nint extraData);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern nint SetParent(nint childHandle, nint newParentHandle);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(nint handle, nint insertAfter, int x, int y, int cx, int cy, int flags);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(SystemMetric metric);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern nint SendMessageTimeout(
        nint windowHandle,
        uint message,
        nint wParam,
        nint lParam,
        SendMessageTimeoutFlags flags,
        uint timeout,
        out nint result);

    private delegate bool EnumWindowsProc(nint topHandle, nint extraData);

    private enum SystemMetric
    {
        CxVirtualScreen = 78,
        CyVirtualScreen = 79,
        XVirtualScreen = 76,
        YVirtualScreen = 77
    }

    private enum SendMessageTimeoutFlags : uint
    {
        Normal = 0x0000
    }
}
