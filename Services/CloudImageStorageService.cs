using System;
using System.IO;
using System.Threading.Tasks;
using Supabase;
using Supabase.Storage;

namespace Daymark.Services;

public class CloudImageStorageService
{
    private readonly Supabase.Client _client;
    private readonly string _cacheFolder;

    private const string BucketName = "journal-images";

    public CloudImageStorageService(Supabase.Client client)
    {
        _client = client;

        _cacheFolder = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "Daymark",
            "CloudImages"
        );

        Directory.CreateDirectory(_cacheFolder);
    }

    // Get the currently authenticated user's ID.
    private string GetCurrentUserId()
    {
        var user = _client.Auth.CurrentUser;

        if (user == null)
        {
            throw new InvalidOperationException(
                "No user is currently signed in."
            );
        }

        return Guid.Parse(user.Id!).ToString();
    }

    // Determine the image's MIME type.
    private static string GetContentType(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" => "image/jpeg",
            ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",

            _ => throw new InvalidOperationException(
                "Unsupported image format."
            )
        };
    }

    // Upload a local image to the user's private cloud folder.
    public async Task<string> UploadImageAsync(string localPath)
    {
        string userId = GetCurrentUserId();

        if (!File.Exists(localPath))
        {
            throw new FileNotFoundException(
                "The local image could not be found.",
                localPath
            );
        }

        if (new FileInfo(localPath).Length >
            ImageStorageService.MaxImageSize)
        {
            throw new InvalidOperationException(
                "Images must be 10 MB or smaller."
            );
        }

        string contentType = GetContentType(localPath);

        string extension =
            Path.GetExtension(localPath).ToLowerInvariant();

        string fileName = $"{Guid.NewGuid()}{extension}";

        string cloudPath = $"{userId}/{fileName}";

        byte[] imageBytes =
            await File.ReadAllBytesAsync(localPath);

        await _client.Storage
            .From(BucketName)
            .Upload(
                imageBytes,
                cloudPath,
                new Supabase.Storage.FileOptions
                {
                    ContentType = contentType,
                    Upsert = false
                }
            );

        return cloudPath;
    }

    // Download a private image into the user's local cache.
    public async Task<string> DownloadImageAsync(string cloudPath)
    {
        string userId = GetCurrentUserId();

        string[] parts = cloudPath.Split('/');

        if (parts.Length != 2 ||
            parts[0] != userId ||
            !Guid.TryParse(
                Path.GetFileNameWithoutExtension(parts[1]),
                out _))
        {
            throw new UnauthorizedAccessException(
                "Invalid image reference."
            );
        }

        string extension =
            Path.GetExtension(parts[1]).ToLowerInvariant();

        string fileName =
            Guid.Parse(
                Path.GetFileNameWithoutExtension(parts[1])
            ).ToString() + extension;

        GetContentType(fileName);

        string userFolder = Path.Combine(
            _cacheFolder,
            userId
        );

        Directory.CreateDirectory(userFolder);

        string localPath = Path.Combine(
            userFolder,
            fileName
        );

        // Reuse an already downloaded image.
        if (File.Exists(localPath))
        {
            return localPath;
        }

        byte[] imageBytes = await _client.Storage
            .From(BucketName)
            .Download(cloudPath, (EventHandler<float>?)null);

        await File.WriteAllBytesAsync(
            localPath,
            imageBytes
        );

        return localPath;
    }
}
