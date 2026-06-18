using System.IO;

namespace WallpaperAI.Services;

public static class Constants
{
    public const string AppName = "WallpaperAI";
    public static readonly string AppDataDirectory =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName);
}
