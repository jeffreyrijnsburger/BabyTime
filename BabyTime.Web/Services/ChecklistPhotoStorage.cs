using Microsoft.AspNetCore.Components.Forms;
using SkiaSharp;

namespace BabyTime.Services;

public sealed class ChecklistPhotoStorage(IWebHostEnvironment environment)
{
    private const long MaxUploadSize = 100 * 1024 * 1024;
    private const int TargetMaxBytes = 1 * 1024 * 1024;
    private static readonly HashSet<string> AllowedContentTypes =
    [
        "image/jpeg",
        "image/png",
        "image/webp",
        "image/gif"
    ];

    public Task<StoredChecklistPhoto> SaveAsync(IBrowserFile file, CancellationToken cancellationToken = default)
        => SaveAsync(file, "checklist", cancellationToken);

    public async Task<StoredChecklistPhoto> SaveAsync(
        IBrowserFile file,
        string uploadFolder,
        CancellationToken cancellationToken = default)
    {
        if (!AllowedContentTypes.Contains(file.ContentType))
        {
            throw new InvalidOperationException("Only jpeg, png, webp, and gif images are allowed.");
        }

        var safeUploadFolder = uploadFolder.Trim('/').Replace('\\', '/');
        if (safeUploadFolder.Contains("..", StringComparison.Ordinal) || safeUploadFolder.Length == 0)
        {
            throw new InvalidOperationException("Invalid upload folder.");
        }

        var uploadsRoot = Path.Combine(environment.WebRootPath, "uploads", safeUploadFolder);
        Directory.CreateDirectory(uploadsRoot);

        var fileName = $"{Guid.NewGuid():N}.jpg";
        var fullPath = Path.Combine(uploadsRoot, fileName);

        await using var readStream = file.OpenReadStream(MaxUploadSize, cancellationToken);
        using var codec = SKCodec.Create(readStream)
            ?? throw new InvalidOperationException("The uploaded file is not a supported image.");
        if (codec.Info.Width <= 0 || codec.Info.Height <= 0 || (long)codec.Info.Width * codec.Info.Height > 40_000_000)
            throw new InvalidOperationException("The uploaded image is too large to process.");
        using var image = SKBitmap.Decode(codec)
            ?? throw new InvalidOperationException("The uploaded image could not be decoded.");
        var encoded = EncodeCompressedJpeg(image, cancellationToken);
        await File.WriteAllBytesAsync(fullPath, encoded, cancellationToken);

        return new StoredChecklistPhoto($"/uploads/{safeUploadFolder}/{fileName}", file.Name);
    }

    public Task DeleteAsync(string? photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath) || !photoPath.StartsWith("/uploads/", StringComparison.Ordinal))
        {
            return Task.CompletedTask;
        }

        var relativePath = photoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(environment.WebRootPath, relativePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private static byte[] EncodeCompressedJpeg(SKBitmap image, CancellationToken cancellationToken)
    {
        var maxDimension = 1600;
        var quality = 84;

        for (var attempt = 0; attempt < 10; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var scale = Math.Min(1d, maxDimension / (double)Math.Max(image.Width, image.Height));
            var size = new SKImageInfo(Math.Max(1, (int)(image.Width * scale)), Math.Max(1, (int)(image.Height * scale)));
            using var resized = image.Resize(size, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear))
                ?? throw new InvalidOperationException("The uploaded image could not be resized.");
            using var clone = SKImage.FromBitmap(resized);
            using var encoded = clone.Encode(SKEncodedImageFormat.Jpeg, quality);
            var bytes = encoded.ToArray();
            if (bytes.Length <= TargetMaxBytes || (quality <= 50 && maxDimension <= 900))
            {
                return bytes;
            }

            if (quality > 56)
            {
                quality -= 8;
            }
            else
            {
                maxDimension -= 200;
            }
        }

        throw new InvalidOperationException("The uploaded image could not be compressed.");
    }
}

public sealed record StoredChecklistPhoto(string Path, string OriginalFileName);
