using MyBlog.Application.Common;

namespace MyBlog.Application.Images;

public class ImageService(IFileStorage storage) : IImageService
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public async Task<string> SaveAsync(Stream content, long length, CancellationToken ct = default)
    {
        if (length > MaxBytes) throw new ValidationException("Image must be 5 MB or less.");

        if (!content.CanSeek)
        {
            var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, ct);
            buffer.Position = 0;
            content = buffer;
        }
        var start = content.Position;
        var header = new byte[ImageValidator.HeaderLength];
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        var ext = ImageValidator.DetectExtension(header.AsSpan(0, read))
                  ?? throw new ValidationException("Only JPEG, PNG, WebP or GIF images are allowed.");
        content.Position = start;

        var name = $"{Guid.NewGuid():N}.{ext}";
        await storage.SaveAsync(name, content, ct);
        return "/uploads/" + name;
    }
}
