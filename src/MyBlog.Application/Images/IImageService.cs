namespace MyBlog.Application.Images;

public interface IImageService
{
    /// <summary>Validates and stores an image; returns its public URL (/uploads/...).</summary>
    Task<string> SaveAsync(Stream content, long length, CancellationToken ct = default);
}
