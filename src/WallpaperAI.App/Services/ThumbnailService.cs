using System.Security.Cryptography;
using System.Text;
using Windows.Graphics.Imaging;
using Windows.Storage;

namespace WallpaperAI.Services;

public sealed class ThumbnailService
{
    private const uint MaxThumbnailEdge = 360;
    private readonly string _thumbnailDirectory;

    public ThumbnailService()
    {
        _thumbnailDirectory = Path.Combine(Constants.AppDataDirectory, "Thumbnails");
        Directory.CreateDirectory(_thumbnailDirectory);
    }

    public async Task<string> GetOrCreateAsync(string imagePath)
    {
        try
        {
            if (!File.Exists(imagePath))
            {
                return imagePath;
            }

            var cachePath = GetCachePath(imagePath);
            if (File.Exists(cachePath))
            {
                return cachePath;
            }

            await CreateThumbnailAsync(imagePath, cachePath);
            return cachePath;
        }
        catch
        {
            // If thumbnail generation fails, fall back to the original image so the library still works.
            return imagePath;
        }
    }

    public void DeleteForSource(string imagePath)
    {
        try
        {
            var cachePath = GetCachePath(imagePath);
            if (File.Exists(cachePath))
            {
                File.Delete(cachePath);
            }
        }
        catch
        {
            // Cache cleanup should not block deleting a wallpaper record.
        }
    }

    private string GetCachePath(string imagePath)
    {
        var file = new FileInfo(imagePath);
        var key = $"{file.FullName}|{file.Length}|{file.LastWriteTimeUtc.Ticks}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
        return Path.Combine(_thumbnailDirectory, $"{hash}.png");
    }

    private static async Task CreateThumbnailAsync(string imagePath, string cachePath)
    {
        var sourceFile = await StorageFile.GetFileFromPathAsync(imagePath);
        await using var sourceStream = await sourceFile.OpenStreamForReadAsync();
        var decoder = await BitmapDecoder.CreateAsync(sourceStream.AsRandomAccessStream());

        var scale = Math.Min(1.0, MaxThumbnailEdge / (double)Math.Max(decoder.PixelWidth, decoder.PixelHeight));
        var transform = new BitmapTransform
        {
            ScaledWidth = Math.Max(1, (uint)Math.Round(decoder.PixelWidth * scale)),
            ScaledHeight = Math.Max(1, (uint)Math.Round(decoder.PixelHeight * scale)),
            InterpolationMode = BitmapInterpolationMode.Fant
        };

        var pixels = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            transform,
            ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.ColorManageToSRgb);

        await using var outputStream = File.Open(cachePath, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, outputStream.AsRandomAccessStream());
        encoder.SetPixelData(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            transform.ScaledWidth,
            transform.ScaledHeight,
            decoder.DpiX,
            decoder.DpiY,
            pixels.DetachPixelData());
        await encoder.FlushAsync();
    }
}
