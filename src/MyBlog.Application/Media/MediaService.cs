using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Common;

namespace MyBlog.Application.Media;

public class MediaService(IAppDbContext db, IFileStorage storage) : IMediaService
{
    public const long MaxImageBytes = 5 * 1024 * 1024;
    public const long MaxVideoBytes = 90 * 1024 * 1024; // Cloudflare's free plan rejects requests over 100 MB

    private const string UrlPrefix = "/uploads/";

    public async Task<string> SaveAsync(Stream content, long length, string fileName, bool allowVideo = false, CancellationToken ct = default)
    {
        if (!content.CanSeek)
        {
            var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, ct);
            buffer.Position = 0;
            content = buffer;
        }
        var start = content.Position;
        var header = new byte[MediaValidator.HeaderLength];
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        var ext = MediaValidator.DetectExtension(header.AsSpan(0, read));
        if (ext is null || (MediaValidator.IsVideo(ext) && !allowVideo))
            throw new ValidationException(allowVideo
                ? "Only JPEG, PNG, WebP or GIF images and MP4 or WebM videos are allowed."
                : "Only JPEG, PNG, WebP or GIF images are allowed.");
        if (MediaValidator.IsVideo(ext) ? length > MaxVideoBytes : length > MaxImageBytes)
            throw new ValidationException(MediaValidator.IsVideo(ext) ? "Video must be 90 MB or less." : "Image must be 5 MB or less.");
        content.Position = start;

        var slug = SlugHelper.ToSlug(Path.GetFileNameWithoutExtension(fileName));
        if (slug.Length > 60) slug = slug[..60].Trim('-');
        // The random part keeps names unique and the files of unpublished posts hard to guess.
        var name = $"{slug}-{Guid.NewGuid().ToString("N")[..8]}.{ext}".TrimStart('-');
        await storage.SaveAsync(name, content, ct);
        return UrlPrefix + name;
    }

    public async Task<IReadOnlyList<MediaFileDto>> ListAsync()
    {
        // shortcut: reads every post that has uploads; keep usage in a table if the blog grows to thousands of posts.
        var posts = await db.Posts.Where(p => p.CoverImagePath != null || p.Content.Contains(UrlPrefix)).OrderBy(p => p.Title)
            .Select(p => new { p.Id, p.Title, p.Content, p.CoverImagePath })
            .ToListAsync();
        return storage.List().OrderByDescending(f => f.AddedAt).Select(f =>
        {
            var url = UrlPrefix + f.Name;
            return new MediaFileDto(f.Name, url, f.Size, f.AddedAt, MediaValidator.IsVideo(Path.GetExtension(f.Name).TrimStart('.')),
                posts.Where(p => p.CoverImagePath == url || p.Content.Contains(url)).Select(p => new MediaUseDto(p.Id, p.Title)).ToList());
        }).ToList();
    }

    public async Task DeleteAsync(string name)
    {
        // Only a listed name is accepted, so a path such as ../x can't reach other files.
        var file = (await ListAsync()).FirstOrDefault(f => f.Name == name) ?? throw new ValidationException("File not found.");
        if (file.UsedIn.Count > 0) throw new ValidationException($"“{file.UsedIn[0].Title}” uses this file. Remove it from the post first.");
        storage.Delete(file.Name);
    }
}
