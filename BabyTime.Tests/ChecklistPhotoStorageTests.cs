using BabyTime.Services;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using SkiaSharp;

namespace BabyTime.Tests;

public sealed class ChecklistPhotoStorageTests : IDisposable
{
    private readonly TestEnvironment environment = new();

    [Fact]
    public async Task UploadedPng_IsStoredAsSmallJpegWithItsAspectRatio()
    {
        using var bitmap = new SKBitmap(3200, 1200);
        bitmap.Erase(SKColors.Coral);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        var photo = await new ChecklistPhotoStorage(environment).SaveAsync(new TestFile(encoded.ToArray(), "image/png"));
        var path = Path.Combine(environment.WebRootPath, photo.Path.TrimStart('/'));
        using var saved = SKBitmap.Decode(path);
        Assert.Equal(1600, saved.Width);
        Assert.Equal(600, saved.Height);
        Assert.True(new FileInfo(path).Length <= 1024 * 1024);
        Assert.Equal(".jpg", Path.GetExtension(photo.Path));
    }

    [Fact]
    public async Task DisguisedNonImage_IsRejectedWithoutCreatingAFile()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ChecklistPhotoStorage(environment)
            .SaveAsync(new TestFile("not a photo"u8.ToArray(), "image/jpeg")));
        Assert.Empty(Directory.GetFiles(environment.WebRootPath, "*", SearchOption.AllDirectories));
    }

    public void Dispose() => Directory.Delete(environment.WebRootPath, true);

    private sealed class TestFile(byte[] bytes, string contentType) : IBrowserFile
    {
        public string Name => "photo.png";
        public DateTimeOffset LastModified => DateTimeOffset.UtcNow;
        public long Size => bytes.Length;
        public string ContentType => contentType;
        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) => new MemoryStream(bytes);
    }

    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public TestEnvironment() => Directory.CreateDirectory(WebRootPath);
        public string WebRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "babytime-photo-test-" + Guid.NewGuid().ToString("N"));
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "BabyTime.Tests";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public string EnvironmentName { get; set; } = "Development";
    }
}
