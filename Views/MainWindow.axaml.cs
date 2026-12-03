
using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Daymark.ViewModels;
using System.ComponentModel;


namespace Daymark.Views;

public partial class MainWindow : Window
{
    public MainWindow()
{
    InitializeComponent();

    DataContextChanged += (_, _) =>
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            viewModel.PropertyChanged += OnViewModelPropertyChanged;
        }
    };
}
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

        // For now, confirm that we selected a file.
        Console.WriteLine(
            $"Selected image: {selectedFile.Name}");

        // Get the selected image's local file path.
string? imagePath = selectedFile.TryGetLocalPath();

if (string.IsNullOrEmpty(imagePath))
{
    Console.WriteLine("Could not access the selected image.");
    return;
}

// Send the selected image to the journal editor.
if (DataContext is MainViewModel viewModel)
{
    try
{
    viewModel.AddImageFromPath(imagePath);
}
catch (Exception ex)
{
    Console.WriteLine($"Image import failed: {ex.Message}");
}
}
    }
}
