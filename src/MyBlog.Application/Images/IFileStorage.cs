namespace MyBlog.Application.Images;

public interface IFileStorage
{
    Task SaveAsync(string fileName, Stream content, CancellationToken ct = default);
}
