namespace WallpaperAI.Models;

public sealed class AppSettings
{
    public int Id { get; init; } = 1;
    public bool StartWithWindows { get; set; }
    public bool AutoSwitchEnabled { get; set; }
    public int AutoSwitchMinutes { get; set; } = 30;
    public int? CurrentWallpaperId { get; set; }
    public string ThemeMode { get; set; } = "Light";
}
