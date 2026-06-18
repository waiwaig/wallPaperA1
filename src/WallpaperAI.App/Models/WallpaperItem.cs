namespace WallpaperAI.Models;

public sealed class WallpaperItem
{
    public int Id { get; init; }
    public required string FilePath { get; init; }
    public required string FileName { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? LastAppliedAt { get; set; }
}
