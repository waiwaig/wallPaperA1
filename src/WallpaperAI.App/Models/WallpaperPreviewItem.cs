using Microsoft.UI.Xaml.Media.Imaging;

namespace WallpaperAI.Models;

public sealed class WallpaperPreviewItem
{
    public WallpaperPreviewItem(WallpaperItem wallpaper, string thumbnailPath)
    {
        Wallpaper = wallpaper;
        Thumbnail = new BitmapImage(new Uri(thumbnailPath, UriKind.Absolute))
        {
            DecodePixelWidth = 320
        };
    }

    public WallpaperItem Wallpaper { get; }
    public BitmapImage Thumbnail { get; }
    public int Id => Wallpaper.Id;
    public string FileName => Wallpaper.FileName;
    public string FilePath => Wallpaper.FilePath;
}
