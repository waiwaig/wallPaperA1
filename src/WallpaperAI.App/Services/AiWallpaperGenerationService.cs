namespace WallpaperAI.Services;

public sealed class AiWallpaperGenerationService
{
    // Future extension point for Mimo 2.5 Pro token based wallpaper generation.
    // MVP intentionally avoids storing API tokens until the provider contract is final.
    public Task<string> GeneratePlaceholderAsync(string prompt)
    {
        throw new NotImplementedException("AI wallpaper generation is reserved for a later phase.");
    }
}
