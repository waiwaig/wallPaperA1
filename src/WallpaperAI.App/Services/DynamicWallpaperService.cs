using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI;
using WinRT.Interop;

namespace WallpaperAI.Services;

public sealed class DynamicWallpaperService
{
    private DynamicWallpaperWindow? _window;

    public bool IsRunning => _window is not null;

    public void StartFluidWallpaper()
    {
        Stop();

        _window = new DynamicWallpaperWindow();
        _window.Activate();

        var handle = WindowNative.GetWindowHandle(_window);
        DesktopWorkerWindow.AttachToDesktop(handle);

        var appWindow = AppWindow.GetFromWindowId(Win32Interop.GetWindowIdFromWindow(handle));
        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.SetBorderAndTitleBar(false, false);
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
        }
    }

    public void Stop()
    {
        if (_window is null)
        {
            return;
        }

        _window.Close();
        _window = null;
    }
}
