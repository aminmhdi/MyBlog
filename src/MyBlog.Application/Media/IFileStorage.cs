namespace MyBlog.Application.Media;

public record StoredFile(string Name, long Size, DateTime AddedAt);

public interface IFileStorage
{
    Task SaveAsync(string fileName, Stream content, CancellationToken ct = default);
    IReadOnlyList<StoredFile> List();
    void Delete(string fileName);
}
