using Microsoft.Extensions.Configuration;
using MyBlog.Application.Media;

namespace MyBlog.Infrastructure.Files;

public class LocalFileStorage(IConfiguration config) : IFileStorage
{
    public string Root { get; } = Path.GetFullPath(config["Uploads:Path"] ?? "/app/uploads");

    public async Task SaveAsync(string fileName, Stream content, CancellationToken ct = default)
    {
        Directory.CreateDirectory(Root);
        await using var file = new FileStream(PathOf(fileName), FileMode.CreateNew);
        await content.CopyToAsync(file, ct);
    }

    public IReadOnlyList<StoredFile> List() =>
        Directory.Exists(Root)
            ? new DirectoryInfo(Root).GetFiles().Select(f => new StoredFile(f.Name, f.Length, f.LastWriteTimeUtc)).ToList()
            : [];

    public void Delete(string fileName) => File.Delete(PathOf(fileName));

    private string PathOf(string fileName) => Path.Combine(Root, Path.GetFileName(fileName));
}
