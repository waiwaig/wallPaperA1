using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;

namespace WallpaperAI;

public sealed partial class DynamicWallpaperWindow : Window
{
    public DynamicWallpaperWindow()
    {
        InitializeComponent();
        StartAnimation();
    }

    private void StartAnimation()
    {
        var storyboard = new Storyboard
        {
            RepeatBehavior = RepeatBehavior.Forever,
            AutoReverse = true
        };

        AddAnimation(storyboard, OrbOne, "(Canvas.Left)", 80, 420, 16);
        AddAnimation(storyboard, OrbOne, "(Canvas.Top)", 70, 260, 18);
        AddAnimation(storyboard, OrbTwo, "(Canvas.Left)", 780, 520, 22);
        AddAnimation(storyboard, OrbTwo, "(Canvas.Top)", 260, 80, 20);
        AddAnimation(storyboard, OrbThree, "(Canvas.Left)", 480, 900, 24);
        AddAnimation(storyboard, OrbThree, "(Canvas.Top)", 560, 430, 19);

        storyboard.Begin();
    }

    private static void AddAnimation(
        Storyboard storyboard,
        DependencyObject target,
        string propertyPath,
        double from,
        double to,
        double seconds)
    {
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = TimeSpan.FromSeconds(seconds),
            EnableDependentAnimation = true
        };

        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, propertyPath);
        storyboard.Children.Add(animation);
    }
}
