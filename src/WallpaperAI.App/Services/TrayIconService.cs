namespace WallpaperAI.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly MainWindow _mainWindow;
    private readonly WallpaperRotationService _rotationService;
    private readonly DynamicWallpaperService _dynamicWallpaperService;
    public TrayIconService(
        MainWindow mainWindow,
        WallpaperRotationService rotationService,
        DynamicWallpaperService dynamicWallpaperService)
    {
        _mainWindow = mainWindow;
        _rotationService = rotationService;
        _dynamicWallpaperService = dynamicWallpaperService;
    }

    public void Initialize()
    {
        // WinUI 3 cannot safely reuse WinForms NotifyIcon without pulling in WPF XAML targets.
        // A pure Shell_NotifyIcon implementation will be added in the next tray-specific pass.
    }

    private void ShowMainWindow()
    {
        _mainWindow.Activate();
    }

    public void Dispose()
    {
        _dynamicWallpaperService.Stop();
    }
}
