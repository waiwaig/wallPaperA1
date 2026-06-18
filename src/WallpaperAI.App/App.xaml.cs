using WallpaperAI.Data;
using WallpaperAI.Services;

namespace WallpaperAI;

public partial class App : Microsoft.UI.Xaml.Application
{
    private TrayIconService? _trayIconService;
    private WallpaperRotationService? _rotationService;
    private MainWindow? _mainWindow;

    public App()
    {
        InitializeComponent();
        UnhandledException += App_UnhandledException;
    }

    protected override async void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        try
        {
            var database = new AppDatabase();
            await database.InitializeAsync();

            var wallpaperRepository = new WallpaperRepository(database);
            var settingsService = new SettingsService(database);
            var wallpaperService = new WallpaperService();
            var startupService = new StartupService();
            var dynamicWallpaperService = new DynamicWallpaperService();
            var thumbnailService = new ThumbnailService();
            var defaultWallpaperSeeder = new DefaultWallpaperSeeder(wallpaperRepository);

            await defaultWallpaperSeeder.SeedAsync();

            _rotationService = new WallpaperRotationService(wallpaperRepository, settingsService, wallpaperService);

            _mainWindow = new MainWindow(
                wallpaperRepository,
                settingsService,
                wallpaperService,
                startupService,
                _rotationService,
                dynamicWallpaperService,
                thumbnailService);

            _trayIconService = new TrayIconService(_mainWindow, _rotationService, dynamicWallpaperService);
            _trayIconService.Initialize();

            _mainWindow.Activate();
        }
        catch (Exception ex)
        {
            WriteCrashLog(ex);
            throw;
        }
    }

    public void ShutdownApp()
    {
        _rotationService?.Dispose();
        _trayIconService?.Dispose();
        _mainWindow?.Close();
    }

    private static void App_UnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        WriteCrashLog(e.Exception);
    }

    private static void WriteCrashLog(Exception exception)
    {
        try
        {
            Directory.CreateDirectory(Constants.AppDataDirectory);
            File.AppendAllText(
                Path.Combine(Constants.AppDataDirectory, "crash.log"),
                $"[{DateTimeOffset.Now:O}]{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
            // Crash logging must never cause another crash.
        }
    }
}
