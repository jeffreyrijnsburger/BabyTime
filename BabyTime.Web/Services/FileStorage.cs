using Microsoft.AspNetCore.Components.Forms;

namespace BabyTime.Services;

public sealed class FileStorage(IWebHostEnvironment environment)
{
    private const long MaxUploadSize = 100 * 1024 * 1024;
    private const string UploadPathPrefix = "/uploads/files/";

    public async Task<StoredFile> SaveAsync(IBrowserFile file, CancellationToken cancellationToken = default)
    {
        var uploadsRoot = Path.Combine(environment.WebRootPath, "uploads", "files");
        Directory.CreateDirectory(uploadsRoot);

        var extension = SafeExtension(file.Name);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(uploadsRoot, fileName);

        await using var readStream = file.OpenReadStream(MaxUploadSize, cancellationToken);
        await using var writeStream = File.Create(fullPath);
        await readStream.CopyToAsync(writeStream, cancellationToken);

        var contentType = string.IsNullOrWhiteSpace(file.ContentType)
            ? "application/octet-stream"
            : file.ContentType;

        return new StoredFile(UploadPathPrefix + fileName, file.Name, contentType, file.Size);
    }

    public Task DeleteAsync(string? filePath)
    {
        var fullPath = PhysicalPath(filePath);
        if (fullPath is not null && File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    public string? PhysicalPath(string? filePath)
    {
        if (filePath is null || !filePath.StartsWith(UploadPathPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var fileName = filePath[UploadPathPrefix.Length..];
        var extension = SafeExtension(fileName);
        if (fileName.Length != 32 + extension.Length ||
            !Guid.TryParseExact(fileName[..32], "N", out _))
        {
            return null;
        }

        return Path.Combine(environment.WebRootPath, "uploads", "files", fileName);
    }

    private static string SafeExtension(string fileName)
    {
        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(extension) || extension.Length > 20)
        {
            return string.Empty;
        }

        return extension.All(character => char.IsLetterOrDigit(character) || character is '.')
            ? extension
            : string.Empty;
    }
}

public sealed record StoredFile(string Path, string OriginalFileName, string ContentType, long SizeBytes);
