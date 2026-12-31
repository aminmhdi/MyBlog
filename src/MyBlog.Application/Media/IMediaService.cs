namespace MyBlog.Application.Media;

public interface IMediaService
{
    /// <summary>Validates and stores an image, or a video where allowed; returns its public URL (/uploads/...).</summary>
    Task<string> SaveAsync(Stream content, long length, string fileName, bool allowVideo = false, CancellationToken ct = default);

    /// <summary>All uploaded files, newest first, with the posts that use them.</summary>
    Task<IReadOnlyList<MediaFileDto>> ListAsync();

    /// <summary>Deletes a file that no post uses.</summary>
    Task DeleteAsync(string name);
}
