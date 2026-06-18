# WallpaperAI Architecture

## First MVP

- `MainWindow` is a WinUI 3 shell that keeps the UI simple and delegates all work to services.
- `WallpaperService` owns Win32 wallpaper calls and monitor discovery.
- `SettingsService` reads and writes persisted application settings.
- `WallpaperRepository` manages local wallpaper records.
- `WallpaperRotationService` owns previous/next and timed switching.
- `DynamicWallpaperService` owns the WorkerW desktop-hosted dynamic wallpaper window.
- `TrayIconService` is currently a WinUI-safe placeholder; the next tray pass should implement pure Win32 `Shell_NotifyIcon`.

## Future Extension Points

- Video wallpapers should reuse the dynamic wallpaper host attached behind desktop icons, with FFmpeg used for probing/transcoding only where needed.
- Web wallpapers should live behind a WebView2 host service rather than in `MainWindow`.
- AI wallpaper generation should store provider settings separately from general settings and avoid plaintext token storage.
- Steam Workshop should become a content provider that imports files into the same local library flow.
