using System.IO;

namespace WallpaperAI.Services;

public sealed class FfmpegService
{
    // Placeholder for the video wallpaper phase. Keep FFmpeg discovery isolated
    // so Steam packaging can later bundle ffmpeg.exe without touching UI code.
    public string ExpectedBundledPath =>
        Path.Combine(AppContext.BaseDirectory, "ffmpeg", "ffmpeg.exe");

    public bool IsBundledFfmpegAvailable()
    {
        return File.Exists(ExpectedBundledPath);
    }
}
