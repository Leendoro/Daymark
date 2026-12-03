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

    private readonly Random _random = new Random(42);

    private readonly SolidColorBrush _middleForestBrush =
        new SolidColorBrush(Color.Parse("#152238"));

    private readonly SolidColorBrush _foregroundForestBrush =
        new SolidColorBrush(Color.Parse("#090F20"));

    public LandscapeView()
    {
        InitializeComponent();

        GenerateStars();
        GenerateForests();

        UpdateLandscape(0);
    }

    // Generate a naturally scattered star field.
    private void GenerateStars()
    {
        var stars = this.FindControl<Canvas>("Stars");

        if (stars == null)
        {
            return;
        }

        for (int i = 0; i < 110; i++)
        {
            double size = 1 + _random.NextDouble() * 2.5;

            var star = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = new SolidColorBrush(
                    Color.Parse("#E7ECFF")
                ),
                Opacity = 0.25 + _random.NextDouble() * 0.75
            };

            Canvas.SetLeft(star, _random.NextDouble() * 1600);
            Canvas.SetTop(star, _random.NextDouble() * 520);

            stars.Children.Add(star);
        }
    }

    // Generate a detailed pine canopy without a visible trunk.
    private Path CreatePine(
        double width,
        double height,
        IBrush brush)
    {
        return new Path
        {
            Width = width,
            Height = height,
            Stretch = Stretch.Fill,
            Fill = brush,

            Data = Geometry.Parse(
                "M 50,0 " +
                "L 44,15 47,13 " +
                "L 36,29 43,25 " +
                "L 28,43 37,39 " +
                "L 20,57 30,53 " +
                "L 12,72 24,67 " +
                "L 4,87 17,81 " +
                "L 0,100 " +
                "L 100,100 " +
                "L 83,81 96,87 " +
                "L 76,67 88,72 " +
                "L 70,53 80,57 " +
                "L 63,39 72,43 " +
                "L 57,25 64,29 " +
                "L 53,13 56,15 Z"
            )
        };
    }

    private void AddPine(
        Canvas canvas,
        double x,
        double baseY,
        double width,
        double height,
        IBrush brush)
    {
        var tree = CreatePine(width, height, brush);

        Canvas.SetLeft(tree, x - width / 2);
        Canvas.SetTop(tree, baseY - height);

        canvas.Children.Add(tree);
    }

    // Generate forests along the hillsides.
    private void GenerateForests()
    {
        var middleForest =
            this.FindControl<Canvas>("MiddleForest");

        var foregroundForest =
            this.FindControl<Canvas>("ForegroundForest");

        if (middleForest == null || foregroundForest == null)
        {
            return;
        }

        // Left hillside forest.
        for (double x = -20; x < 650;)
        {
            double position = Math.Clamp(x / 650, 0, 1);

            double baseY =
                570 + 260 * Math.Pow(position, 1.7);

            double height =
                35 + _random.NextDouble() * 75;

            double width =
                height * (0.38 + _random.NextDouble() * 0.22);

            AddPine(
                middleForest,
                x,
                baseY,
                width,
                height,
                _middleForestBrush
            );

            x += 10 + _random.NextDouble() * 20;
        }

        // Right hillside forest.
        for (double x = 950; x < 1640;)
        {
            double position =
                Math.Clamp((1600 - x) / 650, 0, 1);

            double baseY =
                560 + 270 * Math.Pow(position, 1.7);

            double height =
                35 + _random.NextDouble() * 75;

            double width =
                height * (0.38 + _random.NextDouble() * 0.22);

            AddPine(
                middleForest,
                x,
                baseY,
                width,
                height,
                _middleForestBrush
            );

            x += 10 + _random.NextDouble() * 20;
        }

        // Dense foreground forest.
        for (double x = -30; x < 1640;)
        {
            double distanceFromCenter =
                Math.Abs(x - 800) / 800;

            double height =
                65 +
                _random.NextDouble() * 100 +
                170 * Math.Pow(distanceFromCenter, 2);

            double width =
                height * (0.40 + _random.NextDouble() * 0.20);

            AddPine(
                foregroundForest,
                x,
                900,
                width,
                height,
                _foregroundForestBrush
            );

            x += 18 + _random.NextDouble() * 24;
        }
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

            double eased =
                progress * progress * (3 - 2 * progress);

            _daylight =
                startingValue +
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

        if (sky != null)
        {
            sky.Opacity = progress;
        }

        if (stars != null)
        {
            stars.Opacity = 1 - progress;
        }

        // Sun rises through the mountain pass.
        if (sun != null)
        {
            sun.Opacity = Math.Min(progress * 3, 1);

            Canvas.SetTop(
                sun,
                680 - (320 * progress)
            );
        }

        // Gradually warm the mountain ranges.
        UpdatePathColor(
            "DistantMountains",
            "#414B70",
            "#C18A9C",
            progress
        );

        UpdatePathColor(
            "LeftMountain",
            "#283654",
            "#91617B",
            progress
        );

        UpdatePathColor(
            "RightMountain",
            "#303C5C",
            "#9D6279",
            progress
        );

        UpdatePathColor(
            "LeftHills",
            "#152238",
            "#5C4961",
            progress
        );

        UpdatePathColor(
            "RightHills",
            "#152238",
            "#5C4961",
            progress
        );

        UpdatePathColor(
            "ForegroundHills",
            "#090F20",
            "#252938",
            progress
        );

        // Forest colors match their underlying hills.
        _middleForestBrush.Color = BlendColor(
            "#152238",
            "#5C4961",
            progress
        );

        _foregroundForestBrush.Color = BlendColor(
            "#090F20",
            "#252938",
            progress
        );
    }

    private void UpdatePathColor(
        string name,
        string startColor,
        string endColor,
        double progress)
    {
        var path = this.FindControl<Path>(name);

        if (path != null)
        {
            path.Fill = new SolidColorBrush(
                BlendColor(startColor, endColor, progress)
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