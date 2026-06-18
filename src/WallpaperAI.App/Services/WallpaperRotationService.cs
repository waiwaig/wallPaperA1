using WallpaperAI.Data;
using WallpaperAI.Models;

namespace WallpaperAI.Services;

public sealed class WallpaperRotationService : IDisposable
{
    private readonly WallpaperRepository _wallpaperRepository;
    private readonly SettingsService _settingsService;
    private readonly WallpaperService _wallpaperService;
    private readonly SemaphoreSlim _applyLock = new(1, 1);
    private Timer? _timer;

    public event EventHandler<WallpaperItem>? WallpaperApplied;

    public WallpaperRotationService(
        WallpaperRepository wallpaperRepository,
        SettingsService settingsService,
        WallpaperService wallpaperService)
    {
        _wallpaperRepository = wallpaperRepository;
        _settingsService = settingsService;
        _wallpaperService = wallpaperService;

    }

    public async Task ConfigureAsync()
    {
        var settings = await _settingsService.GetAsync();
        var interval = TimeSpan.FromMinutes(Math.Clamp(settings.AutoSwitchMinutes, 1, 1440));

        if (settings.AutoSwitchEnabled)
        {
            _timer?.Dispose();
            _timer = new Timer(async _ => await ApplyNextAsync(), null, interval, interval);
        }
        else
        {
            _timer?.Dispose();
            _timer = null;
        }
    }

    public async Task ApplyNextAsync(string? monitorId = null)
    {
        await _applyLock.WaitAsync();
        try
        {
            var wallpapers = await _wallpaperRepository.GetAllAsync();
            if (wallpapers.Count == 0)
            {
                return;
            }

            var settings = await _settingsService.GetAsync();
            var currentIndex = settings.CurrentWallpaperId is null
                ? -1
                : wallpapers.ToList().FindIndex(item => item.Id == settings.CurrentWallpaperId.Value);

            var next = wallpapers[(currentIndex + 1 + wallpapers.Count) % wallpapers.Count];
            await ApplyCoreAsync(next, monitorId);
        }
        finally
        {
            _applyLock.Release();
        }
    }

    public async Task ApplyPreviousAsync(string? monitorId = null)
    {
        await _applyLock.WaitAsync();
        try
        {
            var wallpapers = await _wallpaperRepository.GetAllAsync();
            if (wallpapers.Count == 0)
            {
                return;
            }

            var settings = await _settingsService.GetAsync();
            var currentIndex = settings.CurrentWallpaperId is null
                ? 0
                : wallpapers.ToList().FindIndex(item => item.Id == settings.CurrentWallpaperId.Value);

            if (currentIndex < 0)
            {
                currentIndex = 0;
            }

            var previous = wallpapers[(currentIndex - 1 + wallpapers.Count) % wallpapers.Count];
            await ApplyCoreAsync(previous, monitorId);
        }
        finally
        {
            _applyLock.Release();
        }
    }

    public async Task ApplyAsync(WallpaperItem wallpaper, string? monitorId = null)
    {
        await _applyLock.WaitAsync();
        try
        {
            await ApplyCoreAsync(wallpaper, monitorId);
        }
        finally
        {
            _applyLock.Release();
        }
    }

    private async Task ApplyCoreAsync(WallpaperItem wallpaper, string? monitorId)
    {
        await _wallpaperService.SetDesktopWallpaperAsync(wallpaper.FilePath, monitorId);
        await _wallpaperRepository.MarkAppliedAsync(wallpaper.Id);
        await _settingsService.SaveCurrentWallpaperIdAsync(wallpaper.Id);

        WallpaperApplied?.Invoke(this, wallpaper);
    }

    public void Dispose()
    {
        _timer?.Dispose();
        _applyLock.Dispose();
    }
}
