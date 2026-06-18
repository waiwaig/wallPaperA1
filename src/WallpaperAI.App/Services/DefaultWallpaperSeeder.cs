using WallpaperAI.Data;

namespace WallpaperAI.Services;

public sealed class DefaultWallpaperSeeder
{
    private readonly WallpaperRepository _wallpaperRepository;

    public DefaultWallpaperSeeder(WallpaperRepository wallpaperRepository)
    {
        _wallpaperRepository = wallpaperRepository;
    }

    public async Task SeedAsync()
    {
        var defaultDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "DefaultWallpapers");
        if (!Directory.Exists(defaultDirectory))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(defaultDirectory, "*.png"))
        {
            await _wallpaperRepository.AddAsync(file);
        }
    }
}
