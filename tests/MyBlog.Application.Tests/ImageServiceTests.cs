using MyBlog.Application.Common;
using MyBlog.Application.Images;

namespace MyBlog.Application.Tests;

public class ImageServiceTests
{
    private class FakeStorage : IFileStorage
    {
        public List<(string Name, long Length)> Saved { get; } = [];
        public async Task SaveAsync(string fileName, Stream content, CancellationToken ct = default)
        {
            using var ms = new MemoryStream();
            await content.CopyToAsync(ms, ct);
            Saved.Add((fileName, ms.Length));
        }
    }

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 1, 2, 3];

    [Fact]
    public async Task Save_PngBytes_ReturnsUploadsUrlWithPngExtension()
    {
        var storage = new FakeStorage();

        var url = await new ImageService(storage).SaveAsync(new MemoryStream(Png), Png.Length);

        Assert.Matches(@"^/uploads/[0-9a-f]{32}\.png$", url);
        Assert.Equal(Png.Length, storage.Saved.Single().Length); // the whole file is saved, not just the header
    }

    [Fact]
    public async Task Save_ExeBytes_Throws()
    {
        byte[] exe = [0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0, 4, 0, 0, 0];
        await Assert.ThrowsAsync<ValidationException>(() => new ImageService(new FakeStorage()).SaveAsync(new MemoryStream(exe), exe.Length));
    }

    [Fact]
    public async Task Save_TooLarge_Throws() =>
        await Assert.ThrowsAsync<ValidationException>(() =>
            new ImageService(new FakeStorage()).SaveAsync(new MemoryStream(Png), 5 * 1024 * 1024 + 1));

    [Fact]
    public void DetectExtension_Webp_ReturnsWebp() =>
        Assert.Equal("webp", ImageValidator.DetectExtension("RIFF\0\0\0\0WEBP"u8));

    [Fact]
    public void DetectExtension_Jpeg_ReturnsJpg() =>
        Assert.Equal("jpg", ImageValidator.DetectExtension(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0 }));
}
