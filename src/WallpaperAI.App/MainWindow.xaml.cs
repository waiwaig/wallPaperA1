using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Input;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Numerics;
using WallpaperAI.Data;
using WallpaperAI.Models;
using WallpaperAI.Services;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace WallpaperAI;

public sealed partial class MainWindow : Window
{
    private readonly WallpaperRepository _wallpaperRepository;
    private readonly SettingsService _settingsService;
    private readonly WallpaperService _wallpaperService;
    private readonly StartupService _startupService;
    private readonly WallpaperRotationService _rotationService;
    private readonly DynamicWallpaperService _dynamicWallpaperService;
    private readonly ThumbnailService _thumbnailService;
    private readonly ObservableCollection<WallpaperPreviewItem> _wallpapers = [];
    private readonly HashSet<FrameworkElement> _animatedElements = [];
    private IReadOnlyList<DisplayInfo> _displays = [];
    private bool _isLoadingSettings;
    private bool _allowClose;

    public MainWindow(
        WallpaperRepository wallpaperRepository,
        SettingsService settingsService,
        WallpaperService wallpaperService,
        StartupService startupService,
        WallpaperRotationService rotationService,
        DynamicWallpaperService dynamicWallpaperService,
        ThumbnailService thumbnailService)
    {
        InitializeComponent();
        TryUseMicaBackdrop();

        _wallpaperRepository = wallpaperRepository;
        _settingsService = settingsService;
        _wallpaperService = wallpaperService;
        _startupService = startupService;
        _rotationService = rotationService;
        _dynamicWallpaperService = dynamicWallpaperService;
        _thumbnailService = thumbnailService;

        _rotationService.WallpaperApplied += (_, wallpaper) =>
        {
            DispatcherQueue.TryEnqueue(() => StatusTextBlock.Text = $"已切换到：{wallpaper.FileName}");
        };

        WallpaperListView.ItemsSource = _wallpapers;
        WallpaperListView.ContainerContentChanging += WallpaperListView_ContainerContentChanging;
        Closed += MainWindow_Closed;
        RegisterInteractiveAnimations(RootGrid);
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        _isLoadingSettings = true;

        var settings = await _settingsService.GetAsync();
        StartWithWindowsCheckBox.IsChecked = _startupService.IsEnabled();
        AutoSwitchCheckBox.IsChecked = settings.AutoSwitchEnabled;
        AutoSwitchMinutesTextBox.Text = settings.AutoSwitchMinutes.ToString();
        ApplyTheme(settings.ThemeMode);
        SelectTheme(settings.ThemeMode);

        LoadDisplays();

        _isLoadingSettings = false;

        await ReloadWallpapersAsync();
        await _rotationService.ConfigureAsync();
    }

    private async Task ReloadWallpapersAsync()
    {
        _wallpapers.Clear();

        foreach (var item in await _wallpaperRepository.GetAllAsync())
        {
            var thumbnailPath = await _thumbnailService.GetOrCreateAsync(item.FilePath);
            _wallpapers.Add(new WallpaperPreviewItem(item, thumbnailPath));
        }

        StatusTextBlock.Text = _wallpapers.Count == 0
            ? "壁纸库为空，请先导入 JPG / PNG / BMP。"
            : $"已加载 {_wallpapers.Count} 张壁纸。";
    }

    private async void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));
        picker.FileTypeFilter.Add(".jpg");
        picker.FileTypeFilter.Add(".jpeg");
        picker.FileTypeFilter.Add(".png");
        picker.FileTypeFilter.Add(".bmp");

        var files = await picker.PickMultipleFilesAsync();
        if (files.Count == 0)
        {
            return;
        }

        try
        {
            foreach (var file in files)
            {
                await _wallpaperRepository.AddAsync(file.Path);
            }

            await ReloadWallpapersAsync();
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private async void ApplySelectedButton_Click(object sender, RoutedEventArgs e)
    {
        if (WallpaperListView.SelectedItem is WallpaperPreviewItem preview)
        {
            await ApplyWallpaperAsync(preview.Wallpaper);
        }
    }

    private async void NextButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            StatusTextBlock.Text = "正在切换到下一张...";
            await _rotationService.ApplyNextAsync(GetSelectedMonitorId());
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private async void PreviousButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            StatusTextBlock.Text = "正在切换到上一张...";
            await _rotationService.ApplyPreviousAsync(GetSelectedMonitorId());
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private void DynamicWallpaperButton_Click(object sender, RoutedEventArgs e)
    {
        if (_dynamicWallpaperService.IsRunning)
        {
            _dynamicWallpaperService.Stop();
            StatusTextBlock.Text = "动态壁纸已停止。";
        }
        else
        {
            _dynamicWallpaperService.StartFluidWallpaper();
            StatusTextBlock.Text = "动态壁纸已启动。";
        }
    }

    private async void DeleteSelectedButton_Click(object sender, RoutedEventArgs e)
    {
        if (WallpaperListView.SelectedItem is not WallpaperPreviewItem preview)
        {
            return;
        }

        await _wallpaperRepository.DeleteAsync(preview.Id);
        _thumbnailService.DeleteForSource(preview.FilePath);
        await ReloadWallpapersAsync();
    }

    private void WallpaperListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectedFileTextBlock.Text = WallpaperListView.SelectedItem is WallpaperPreviewItem preview
            ? preview.FileName
            : "未选择壁纸";
    }

    private async void SettingsControl_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingSettings)
        {
            return;
        }

        await SaveSettingsAsync();
    }

    private async void SettingsControl_Changed(object sender, TextChangedEventArgs e)
    {
        if (_isLoadingSettings)
        {
            return;
        }

        await SaveSettingsAsync();
    }

    private async void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingSettings || ThemeComboBox.SelectedItem is not ComboBoxItem item)
        {
            return;
        }

        var themeMode = item.Tag?.ToString() == "Dark" ? "Dark" : "Light";
        ApplyTheme(themeMode);
        await SaveSettingsAsync();
    }

    private async Task SaveSettingsAsync()
    {
        if (!int.TryParse(AutoSwitchMinutesTextBox.Text, out var minutes))
        {
            minutes = 30;
        }

        minutes = Math.Clamp(minutes, 1, 1440);

        var settings = await _settingsService.GetAsync();
        settings.StartWithWindows = StartWithWindowsCheckBox.IsChecked == true;
        settings.AutoSwitchEnabled = AutoSwitchCheckBox.IsChecked == true;
        settings.AutoSwitchMinutes = minutes;
        settings.ThemeMode = GetSelectedTheme();

        _startupService.SetEnabled(settings.StartWithWindows);
        await _settingsService.SaveAsync(settings);
        await _rotationService.ConfigureAsync();

        StatusTextBlock.Text = "设置已保存。";
    }

    private async Task ApplyWallpaperAsync(WallpaperItem wallpaper)
    {
        try
        {
            _dynamicWallpaperService.Stop();
            StatusTextBlock.Text = $"正在设置：{wallpaper.FileName}";
            await _rotationService.ApplyAsync(wallpaper, GetSelectedMonitorId());
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private void ApplyTheme(string themeMode)
    {
        RootGrid.RequestedTheme = themeMode == "Dark" ? ElementTheme.Dark : ElementTheme.Light;
    }

    private void SelectTheme(string themeMode)
    {
        var target = themeMode == "Dark" ? "Dark" : "Light";
        foreach (var item in ThemeComboBox.Items.OfType<ComboBoxItem>())
        {
            if (item.Tag?.ToString() == target)
            {
                ThemeComboBox.SelectedItem = item;
                return;
            }
        }
    }

    private string GetSelectedTheme()
    {
        return ThemeComboBox.SelectedItem is ComboBoxItem item && item.Tag?.ToString() == "Dark"
            ? "Dark"
            : "Light";
    }

    private void ShowError(Exception ex)
    {
        _ = new ContentDialog
        {
            Title = Constants.AppName,
            Content = ex.Message,
            CloseButtonText = "确定",
            XamlRoot = Content.XamlRoot
        }.ShowAsync();
    }

    public void AllowClose()
    {
        _allowClose = true;
    }

    private void MainWindow_Closed(object sender, WindowEventArgs args)
    {
        if (!_allowClose)
        {
            _dynamicWallpaperService.Stop();
        }
    }

    private void WallpaperListView_ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        if (args.ItemContainer is FrameworkElement itemContainer)
        {
            RegisterInteractiveElement(itemContainer, hoverScale: 1.025f, pressedScale: 0.975f);
        }
    }

    private void RegisterInteractiveAnimations(DependencyObject root)
    {
        var childCount = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < childCount; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is Button or ComboBox or TextBox or CheckBox)
            {
                RegisterInteractiveElement((FrameworkElement)child);
            }

            RegisterInteractiveAnimations(child);
        }
    }

    private void RegisterInteractiveElement(FrameworkElement element, float hoverScale = 1.018f, float pressedScale = 0.965f)
    {
        if (!_animatedElements.Add(element))
        {
            return;
        }

        element.PointerEntered += (_, _) => AnimateScale(element, hoverScale);
        element.PointerExited += (_, _) => AnimateScale(element, 1.0f);
        element.PointerCanceled += (_, _) => AnimateScale(element, 1.0f);
        element.PointerCaptureLost += (_, _) => AnimateScale(element, 1.0f);
        element.PointerPressed += (_, _) => AnimateScale(element, pressedScale);
        element.PointerReleased += (_, _) => AnimateScale(element, hoverScale);
    }

    private static void AnimateScale(FrameworkElement element, float scale)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        visual.CenterPoint = new Vector3(
            (float)Math.Max(element.ActualWidth, 1) / 2,
            (float)Math.Max(element.ActualHeight, 1) / 2,
            0);

        var animation = visual.Compositor.CreateVector3KeyFrameAnimation();
        animation.InsertKeyFrame(1.0f, new Vector3(scale, scale, 1.0f));
        animation.Duration = TimeSpan.FromMilliseconds(scale < 1 ? 90 : 160);
        visual.StartAnimation("Scale", animation);
    }

    private void TryUseMicaBackdrop()
    {
        try
        {
            SystemBackdrop = new MicaBackdrop();
        }
        catch
        {
            // The app falls back to its glass brushes when Mica is unavailable.
        }
    }

    private void LoadDisplays()
    {
        _displays = _wallpaperService.GetDisplays();
        TargetDisplayComboBox.Items.Clear();
        TargetDisplayComboBox.Items.Add(new ComboBoxItem
        {
            Content = "全部屏幕",
            Tag = string.Empty
        });

        foreach (var display in _displays)
        {
            TargetDisplayComboBox.Items.Add(new ComboBoxItem
            {
                Content = display.ToString(),
                Tag = display.MonitorId
            });
        }

        TargetDisplayComboBox.SelectedIndex = 0;
        UpdateTargetDisplayText();
    }

    private string? GetSelectedMonitorId()
    {
        if (TargetDisplayComboBox.SelectedItem is ComboBoxItem item &&
            item.Tag is string monitorId &&
            !string.IsNullOrWhiteSpace(monitorId))
        {
            return monitorId;
        }

        return null;
    }

    private void TargetDisplayComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateTargetDisplayText();
    }

    private void UpdateTargetDisplayText()
    {
        TargetDisplayTextBlock.Text = GetSelectedMonitorId() is null
            ? "当前会把壁纸应用到全部屏幕。"
            : "当前只会把壁纸应用到选中的屏幕。";
    }
}
