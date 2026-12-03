using System;
using System.IO;

namespace Daymark.Services;

public class ImageStorageService
{
    private readonly string _imageFolder;

    public const long MaxImageSize = 10 * 1024 * 1024;

    public ImageStorageService()
    {
        string appFolder = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "Daymark"
        );

        _imageFolder = Path.Combine(appFolder, "Images");

        Directory.CreateDirectory(_imageFolder);
    }

    // Copies an image into Daymark's own storage folder.
    public string ImportImage(string sourcePath)
    {
        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException(
                "The selected image could not be found.",
                sourcePath);
        }

        string extension =
            Path.GetExtension(sourcePath).ToLowerInvariant();

        if (extension != ".png" &&
            extension != ".jpg" &&
            extension != ".jpeg" &&
            extension != ".gif" &&
            extension != ".webp")
        {
            throw new InvalidOperationException(
                "Only PNG, JPG, JPEG, GIF, and WebP images are supported.");
        }

        // Check the file size before importing.
        FileInfo fileInfo = new FileInfo(sourcePath);

        if (fileInfo.Length > MaxImageSize)
        {
            throw new InvalidOperationException(
                "Images must be 10 MB or smaller.");
        }

        string uniqueFileName =
            $"{Guid.NewGuid()}{extension}";

        string destinationPath = Path.Combine(
            _imageFolder,
            uniqueFileName
        );

        File.Copy(sourcePath, destinationPath);

        return destinationPath;
    }
}