using WallpaperAI.Data;
using WallpaperAI.Models;

namespace WallpaperAI.Services;

public sealed class SettingsService
{
    private readonly AppDatabase _database;

    public SettingsService(AppDatabase database)
    {
        _database = database;
    }

    public async Task<AppSettings> GetAsync()
    {
        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, StartWithWindows, AutoSwitchEnabled, AutoSwitchMinutes, CurrentWallpaperId, ThemeMode
            FROM Settings
            WHERE Id = 1;
            """;

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return new AppSettings();
        }

        return new AppSettings
        {
            Id = reader.GetInt32(0),
            StartWithWindows = reader.GetInt32(1) == 1,
            AutoSwitchEnabled = reader.GetInt32(2) == 1,
            AutoSwitchMinutes = reader.GetInt32(3),
            CurrentWallpaperId = reader.IsDBNull(4) ? null : reader.GetInt32(4),
            ThemeMode = reader.IsDBNull(5) ? "Light" : reader.GetString(5)
        };
    }

    public async Task SaveAsync(AppSettings settings)
    {
        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Settings
            SET StartWithWindows = $startWithWindows,
                AutoSwitchEnabled = $autoSwitchEnabled,
                AutoSwitchMinutes = $autoSwitchMinutes,
                CurrentWallpaperId = $currentWallpaperId,
                ThemeMode = $themeMode
            WHERE Id = 1;
            """;
        command.Parameters.AddWithValue("$startWithWindows", settings.StartWithWindows ? 1 : 0);
        command.Parameters.AddWithValue("$autoSwitchEnabled", settings.AutoSwitchEnabled ? 1 : 0);
        command.Parameters.AddWithValue("$autoSwitchMinutes", Math.Clamp(settings.AutoSwitchMinutes, 1, 1440));
        command.Parameters.AddWithValue("$currentWallpaperId", settings.CurrentWallpaperId is null ? DBNull.Value : settings.CurrentWallpaperId);
        command.Parameters.AddWithValue("$themeMode", settings.ThemeMode == "Dark" ? "Dark" : "Light");
        await command.ExecuteNonQueryAsync();
    }

    public async Task SaveCurrentWallpaperIdAsync(int wallpaperId)
    {
        await using var connection = _database.CreateConnection();
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Settings
            SET CurrentWallpaperId = $currentWallpaperId
            WHERE Id = 1;
            """;
        command.Parameters.AddWithValue("$currentWallpaperId", wallpaperId);
        await command.ExecuteNonQueryAsync();
    }
}
