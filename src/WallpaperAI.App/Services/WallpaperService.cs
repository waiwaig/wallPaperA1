using System.Runtime.InteropServices;
using System.IO;
using WallpaperAI.Models;

namespace WallpaperAI.Services;

public sealed class WallpaperService
{
    private const int SpiSetDeskWallpaper = 0x0014;
    private const int SpifUpdateIniFile = 0x01;
    private const int SpifSendWinIniChange = 0x02;

    public void SetDesktopWallpaper(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Wallpaper file was not found.", filePath);
        }

        var success = SystemParametersInfo(
            SpiSetDeskWallpaper,
            0,
            filePath,
            SpifUpdateIniFile | SpifSendWinIniChange);

        if (!success)
        {
            throw new InvalidOperationException("Windows rejected the wallpaper change request.");
        }
    }

    public void SetDesktopWallpaper(string filePath, string? monitorId)
    {
        if (string.IsNullOrWhiteSpace(monitorId))
        {
            SetDesktopWallpaper(filePath);
            return;
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Wallpaper file was not found.", filePath);
        }

        var desktopWallpaper = (IDesktopWallpaper)new DesktopWallpaper();
        try
        {
            desktopWallpaper.SetWallpaper(monitorId, filePath);
        }
        finally
        {
            Marshal.ReleaseComObject(desktopWallpaper);
        }
    }

    public Task SetDesktopWallpaperAsync(string filePath, string? monitorId = null)
    {
        return Task.Run(() => SetDesktopWallpaper(filePath, monitorId));
    }

    public IReadOnlyList<DisplayInfo> GetDisplays()
    {
        var desktopDisplays = GetDesktopWallpaperDisplays();
        if (desktopDisplays.Count > 0)
        {
            return desktopDisplays;
        }

        var displays = new List<DisplayInfo>();

        EnumDisplayMonitors(nint.Zero, nint.Zero, (monitor, _, _, _) =>
        {
            var info = new MonitorInfoEx();
            info.Size = Marshal.SizeOf<MonitorInfoEx>();

            if (GetMonitorInfo(monitor, ref info))
            {
                displays.Add(new DisplayInfo
                {
                    MonitorId = info.DeviceName,
                    DeviceName = info.DeviceName,
                    Bounds = $"{info.Monitor.Right - info.Monitor.Left}x{info.Monitor.Bottom - info.Monitor.Top} @ {info.Monitor.Left},{info.Monitor.Top}",
                    IsPrimary = (info.Flags & 1) == 1
                });
            }

            return true;
        }, nint.Zero);

        return displays;
    }

    private static IReadOnlyList<DisplayInfo> GetDesktopWallpaperDisplays()
    {
        var displays = new List<DisplayInfo>();
        IDesktopWallpaper? desktopWallpaper = null;

        try
        {
            desktopWallpaper = (IDesktopWallpaper)new DesktopWallpaper();
            desktopWallpaper.GetMonitorDevicePathCount(out var count);

            for (uint index = 0; index < count; index++)
            {
                desktopWallpaper.GetMonitorDevicePathAt(index, out var monitorId);
                desktopWallpaper.GetMonitorRECT(monitorId, out var rect);

                displays.Add(new DisplayInfo
                {
                    MonitorId = monitorId,
                    DeviceName = $"显示器 {index + 1}",
                    Bounds = $"{rect.Right - rect.Left}x{rect.Bottom - rect.Top} @ {rect.Left},{rect.Top}",
                    IsPrimary = rect.Left == 0 && rect.Top == 0
                });
            }
        }
        catch (COMException)
        {
            displays.Clear();
        }
        finally
        {
            if (desktopWallpaper is not null)
            {
                Marshal.ReleaseComObject(desktopWallpaper);
            }
        }

        return displays;
    }

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool SystemParametersInfo(int uiAction, int uiParam, string pvParam, int fWinIni);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(
        nint hdc,
        nint clipRect,
        MonitorEnumProc callback,
        nint data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfoEx monitorInfo);

    private delegate bool MonitorEnumProc(nint monitor, nint hdc, nint rect, nint data);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfoEx
    {
        public int Size;
        public Rect Monitor;
        public Rect WorkArea;
        public uint Flags;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [ComImport]
    [Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD")]
    private sealed class DesktopWallpaper : IDesktopWallpaper
    {
        public extern void SetWallpaper(string? monitorId, string wallpaper);
        public extern void GetWallpaper(string? monitorId, out string wallpaper);
        public extern void GetMonitorDevicePathAt(uint monitorIndex, out string monitorId);
        public extern void GetMonitorDevicePathCount(out uint count);
        public extern void GetMonitorRECT(string monitorId, out Rect displayRect);
    }

    [ComImport]
    [Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDesktopWallpaper
    {
        void SetWallpaper(
            [MarshalAs(UnmanagedType.LPWStr)] string? monitorId,
            [MarshalAs(UnmanagedType.LPWStr)] string wallpaper);

        void GetWallpaper(
            [MarshalAs(UnmanagedType.LPWStr)] string? monitorId,
            [MarshalAs(UnmanagedType.LPWStr)] out string wallpaper);

        void GetMonitorDevicePathAt(uint monitorIndex, [MarshalAs(UnmanagedType.LPWStr)] out string monitorId);
        void GetMonitorDevicePathCount(out uint count);
        void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitorId, out Rect displayRect);
    }
}
