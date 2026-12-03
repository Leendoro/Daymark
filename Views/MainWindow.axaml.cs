
using System;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Daymark.ViewModels;

namespace Daymark.Views;

public partial class MainWindow : Window
{
    private MainViewModel? _observedViewModel;

    public MainWindow()
    {
        InitializeComponent();

        DataContextChanged += (_, _) =>
        {
            if (_observedViewModel != null)
            {
                _observedViewModel.PropertyChanged
                    -= OnViewModelPropertyChanged;
            }

            _observedViewModel = DataContext as MainViewModel;

            if (_observedViewModel != null)
            {
                _observedViewModel.PropertyChanged
                    += OnViewModelPropertyChanged;
            }
        };

        // Apply fade transitions to the main screens.
        RegisterScreenFade("LoginScreen");
        RegisterScreenFade("HomeScreen");
        RegisterScreenFade("EditorScreen");
        RegisterScreenFade("LibraryScreen");
    }

    // Watch for a screen becoming visible.
    private void RegisterScreenFade(string screenName)
    {
        var screen = this.FindControl<Control>(screenName);

        if (screen == null)
        {
            return;
        }

        screen.PropertyChanged += async (_, e) =>
        {
            if (e.Property == Visual.IsVisibleProperty
                && screen.IsVisible)
            {
                await FadeInAsync(screen);
            }
        };
    }

    // Smoothly reveal a screen over 250 milliseconds.
    private async Task FadeInAsync(Control screen)
    {
        var animation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(250),
            Easing = new CubicEaseOut(),
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0),
                    Setters =
                    {
                        new Setter(Visual.OpacityProperty, 0.0)
                    }
                },
                new KeyFrame
                {
                    Cue = new Cue(1),
                    Setters =
                    {
                        new Setter(Visual.OpacityProperty, 1.0)
                    }
                }
            }
        };

        await animation.RunAsync(screen);
    }

    // Preserve the existing sunrise and nightfall animations.
    private async void OnViewModelPropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainViewModel.IsAuthenticated))
        {
            return;
        }

        if (sender is not MainViewModel viewModel)
        {
            return;
        }

        var landscape = this.FindControl<LandscapeView>(
            "LandscapeBackground"
        );

        if (landscape == null)
        {
            return;
        }

        if (viewModel.IsAuthenticated)
        {
            await landscape.SunriseAsync();
        }
        else
        {
            await landscape.NightfallAsync();
        }
    }

    // Opens the file picker when Add Image is clicked.
    private async void AddImage_Click(
        object? sender,
        RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Choose an image for your journal",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Images")
                    {
                        Patterns = new[]
                        {
                            "*.png",
                            "*.jpg",
                            "*.jpeg",
                            "*.gif",
                            "*.webp"
                        }
                    }
                }
            });

        var selectedFile = files.FirstOrDefault();

        if (selectedFile == null)
        {
            return;
        }

        Console.WriteLine(
            $"Selected image: {selectedFile.Name}");

        string? imagePath = selectedFile.TryGetLocalPath();

        if (string.IsNullOrEmpty(imagePath))
        {
            Console.WriteLine(
                "Could not access the selected image.");

            return;
        }

        if (DataContext is MainViewModel viewModel)
        {
            try
            {
                viewModel.AddImageFromPath(imagePath);
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Image import failed: {ex.Message}");
            }
        }
    }
}
