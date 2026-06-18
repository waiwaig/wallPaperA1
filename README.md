# WallpaperAI

WallpaperAI is a Windows 10/11 WinUI 3 desktop wallpaper manager built for a future Steam-ready roadmap.

## MVP Features

- Built on .NET 10 and WinUI 3.
- Set JPG, PNG, and BMP files as the Windows desktop wallpaper.
- Start/stop a first built-in dynamic wallpaper hosted behind desktop icons.
- Import and manage a local wallpaper library.
- Save wallpaper records and settings in SQLite.
- Previous/next wallpaper navigation.
- System tray icon with quick actions.
- Optional startup on Windows login.
- Timer-based automatic wallpaper switching.
- Basic multi-monitor discovery.

## Requirements

- Windows 10 or Windows 11
- .NET 10 SDK
- Visual Studio 2026 or Build Tools with WinUI/Windows App SDK build components
- Microsoft Edge WebView2 Runtime

This project currently builds through the Visual Studio MSBuild toolchain because WinUI 3 needs PRI/MSIX build tasks.

```powershell
.\build-winui.ps1
```

## Roadmap Placeholders

- Video wallpaper: `Services/FfmpegService.cs`
- Dynamic wallpaper host: `Services/DynamicWallpaperService.cs`
- Web wallpaper: WebView2 package reference is already included.
- AI wallpaper generation: `Services/AiWallpaperGenerationService.cs`
- Steam Workshop: future content provider/repository layer.
