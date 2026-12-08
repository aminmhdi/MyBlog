using Microsoft.Extensions.Configuration;
using MyBlog.Application.Images;

namespace MyBlog.Infrastructure.Files;

public class LocalFileStorage(IConfiguration config) : IFileStorage
{
    public string Root { get; } = Path.GetFullPath(config["Uploads:Path"] ?? "/app/uploads");

    public async Task SaveAsync(string fileName, Stream content, CancellationToken ct = default)
    {
        Directory.CreateDirectory(Root);
        await using var file = File.Create(Path.Combine(Root, Path.GetFileName(fileName)));
        await content.CopyToAsync(file, ct);
    }
}
