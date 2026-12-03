
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;

namespace Daymark.Views;

public partial class LandscapeView : UserControl
{
    private int _animationVersion;

    private double _daylight = 0;

    public LandscapeView()
    {
        InitializeComponent();
    }

    // Transition from night to sunrise.
    public Task SunriseAsync()
    {
        return AnimateLandscapeAsync(1);
    }

    // Transition from sunrise back to night.
    public Task NightfallAsync()
    {
        return AnimateLandscapeAsync(0);
    }

    private async Task AnimateLandscapeAsync(double target)
    {
        int version = ++_animationVersion;

        double startingValue = _daylight;

        const double duration = 2500;

        Stopwatch timer = Stopwatch.StartNew();

        while (version == _animationVersion)
        {
            double progress = Math.Clamp(
                timer.Elapsed.TotalMilliseconds / duration,
                0,
                1
            );

            // Smooth acceleration and deceleration.
            double eased = progress * progress *
                           (3 - 2 * progress);

            _daylight = startingValue +
                        (target - startingValue) * eased;

            UpdateLandscape(_daylight);

            if (progress >= 1)
            {
                break;
            }

            await Task.Delay(16);
        }
    }

    private void UpdateLandscape(double progress)
    {
        var sky = this.FindControl<Rectangle>("SunriseSky");
        var stars = this.FindControl<Canvas>("Stars");
        var sun = this.FindControl<Ellipse>("Sun");

        var distant = this.FindControl<Path>("DistantMountains");
        var middle = this.FindControl<Path>("MiddleMountains");
        var hills = this.FindControl<Path>("ForegroundHills");

        // Fade in the morning sky.
        if (sky != null)
        {
            sky.Opacity = progress;
        }

        // Fade out the stars.
        if (stars != null)
        {
            stars.Opacity = 1 - progress;
        }

        // Raise the sun from behind the mountains.
        if (sun != null)
        {
            sun.Opacity = Math.Min(progress * 3, 1);

            Canvas.SetTop(
                sun,
                680 - (460 * progress)
            );
        }

        // Warm the distant mountains.
        if (distant != null)
        {
            distant.Fill = new SolidColorBrush(
                BlendColor("#414B70", "#B87E98", progress)
            );
        }

        // Warm the middle mountains.
        if (middle != null)
        {
            middle.Fill = new SolidColorBrush(
                BlendColor("#283654", "#796080", progress)
            );
        }

        // Warm the foreground hills.
        if (hills != null)
        {
            hills.Fill = new SolidColorBrush(
                BlendColor("#152238", "#45374F", progress)
            );
        }
    }

    private static Color BlendColor(
        string startHex,
        string endHex,
        double progress)
    {
        Color start = Color.Parse(startHex);
        Color end = Color.Parse(endHex);

        return Color.FromArgb(
            255,
            (byte)(start.R + (end.R - start.R) * progress),
            (byte)(start.G + (end.G - start.G) * progress),
            (byte)(start.B + (end.B - start.B) * progress)
        );
    }
}
