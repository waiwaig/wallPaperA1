namespace WallpaperAI.Models;

public sealed class DisplayInfo
{
    public required string MonitorId { get; init; }
    public required string DeviceName { get; init; }
    public required string Bounds { get; init; }
    public bool IsPrimary { get; init; }

    public override string ToString()
    {
        return $"{(IsPrimary ? "主屏" : "副屏")}  {DeviceName}  {Bounds}";
    }
}
