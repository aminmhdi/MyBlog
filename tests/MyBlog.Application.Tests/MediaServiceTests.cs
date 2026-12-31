using Microsoft.Extensions.Configuration;
using MyBlog.Application.Common;
using MyBlog.Application.Media;
using MyBlog.Infrastructure.Files;
using MyBlog.Infrastructure.Persistence;

namespace MyBlog.Application.Tests;

public class MediaServiceTests
{
    private const long Mb = 1024 * 1024;

    private class FakeStorage : IFileStorage
    {
        public List<StoredFile> Files { get; } = [];
        public async Task SaveAsync(string fileName, Stream content, CancellationToken ct = default)
        {
            using var ms = new MemoryStream();
            await content.CopyToAsync(ms, ct);
            Files.Add(new StoredFile(fileName, ms.Length, DateTime.UtcNow));
        }
        public IReadOnlyList<StoredFile> List() => Files;
        public void Delete(string fileName) => Files.RemoveAll(f => f.Name == fileName);
    }

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 1, 2, 3];
    private static readonly byte[] Mp4 = "\0\0\0\u0020ftypisom\0\0\u0002\0"u8.ToArray();

    private static async Task<string> SaveAsync(byte[] bytes, string fileName, long? length = null, bool allowVideo = true, FakeStorage? storage = null)
    {
        using var db = TestDb.Create();
        return await new MediaService(db, storage ?? new FakeStorage()).SaveAsync(new MemoryStream(bytes), length ?? bytes.Length, fileName, allowVideo);
    }

    [Fact]
    public async Task Save_KeepsReadableName_AndUsesTheRealType()
    {
        var storage = new FakeStorage();

        var url = await SaveAsync(Png, "Résumé Photo (1).JPEG", storage: storage);

        Assert.Matches(@"^/uploads/resume-photo-1-[0-9a-f]{8}\.png$", url);
        Assert.Equal(Png.Length, storage.Files.Single().Size); // the whole file is saved, not just the header
    }

    [Fact]
    public async Task Save_NameWithoutLatinLetters_GetsRandomName() =>
        Assert.Matches(@"^/uploads/[0-9a-f]{8}\.png$", await SaveAsync(Png, "عکس.png"));

    [Fact]
    public async Task Save_LongName_FitsTheCoverColumn() =>
        Assert.InRange((await SaveAsync(Png, new string('a', 250) + ".png")).Length, 1, 300);

    [Fact]
    public async Task Save_Exe_Throws() =>
        await Assert.ThrowsAsync<ValidationException>(() => SaveAsync([0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0, 4, 0, 0, 0], "a.png"));

    [Fact]
    public async Task Save_Video_OnlyWhereAllowed()
    {
        Assert.EndsWith(".mp4", await SaveAsync(Mp4, "clip.mp4"));
        await Assert.ThrowsAsync<ValidationException>(() => SaveAsync(Mp4, "clip.mp4", allowVideo: false));
    }

    [Fact]
    public async Task Save_SizeLimitDependsOnType()
    {
        await SaveAsync(Png, "a.png", 5 * Mb);
        await SaveAsync(Mp4, "a.mp4", 90 * Mb);
        await Assert.ThrowsAsync<ValidationException>(() => SaveAsync(Png, "a.png", 5 * Mb + 1));
        await Assert.ThrowsAsync<ValidationException>(() => SaveAsync(Mp4, "a.mp4", 90 * Mb + 1));
    }

    [Theory]
    [InlineData("RIFF\0\0\0\0WEBP", "webp")]
    [InlineData("\0\0\0\u0018ftypmp42", "mp4")]
    [InlineData("\0\0\0\u0014ftypqt  ", null)] // iPhone MOV
    [InlineData("\0\0\0\u0018ftypheic", null)] // iPhone photo
    [InlineData("\0\0\0\u0018ftyp", null)]
    public void DetectExtension_ReadsSignature(string header, string? expected) =>
        Assert.Equal(expected, MediaValidator.DetectExtension(header.Select(c => (byte)c).ToArray()));

    [Fact]
    public void DetectExtension_Jpeg_ReturnsJpg() =>
        Assert.Equal("jpg", MediaValidator.DetectExtension([0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0]));

    [Fact]
    public void DetectExtension_TellsWebmFromMkv()
    {
        byte[] Ebml(string docType) => [0x1A, 0x45, 0xDF, 0xA3, 0x9F, 0x42, 0x86, 0x81, 1, 0x42, 0x82, 0x84, .. docType.Select(c => (byte)c)];
        Assert.Equal("webm", MediaValidator.DetectExtension(Ebml("webm")));
        Assert.Null(MediaValidator.DetectExtension(Ebml("matroska")));
    }

    private static async Task<(AppDbContext db, FakeStorage storage, int postId)> SeedUsedFilesAsync()
    {
        var db = TestDb.Create();
        var (_, post) = await TestDb.SeedPostAsync(db);
        post.Content = "<p>x</p><video src=\"/uploads/clip.mp4\" controls=\"\"></video>";
        post.CoverImagePath = "/uploads/cover.png";
        await db.SaveChangesAsync();
        var storage = new FakeStorage();
        storage.Files.AddRange([
            new("cover.png", 10, new DateTime(2026, 1, 1)),
            new("clip.mp4", 20, new DateTime(2026, 1, 3)),
            new("unused.png", 30, new DateTime(2026, 1, 2)),
        ]);
        return (db, storage, post.Id);
    }

    [Fact]
    public async Task List_NewestFirst_WithThePostsThatUseEachFile()
    {
        var (db, storage, postId) = await SeedUsedFilesAsync();
        using var _ = db;

        var files = await new MediaService(db, storage).ListAsync();

        Assert.Equal([("clip.mp4", "/uploads/clip.mp4", true), ("unused.png", "/uploads/unused.png", false), ("cover.png", "/uploads/cover.png", false)],
            files.Select(f => (f.Name, f.Url, f.IsVideo)));
        Assert.Equal(new MediaUseDto(postId, "Post"), files[0].UsedIn.Single());
        Assert.Empty(files[1].UsedIn);
        Assert.Equal(postId, files[2].UsedIn.Single().PostId);
    }

    [Fact]
    public async Task Delete_RemovesOnlyUnusedFiles()
    {
        var (db, storage, _) = await SeedUsedFilesAsync();
        using var __ = db;
        var service = new MediaService(db, storage);

        await service.DeleteAsync("unused.png");
        await Assert.ThrowsAsync<ValidationException>(() => service.DeleteAsync("clip.mp4"));
        await Assert.ThrowsAsync<ValidationException>(() => service.DeleteAsync("cover.png"));
        await Assert.ThrowsAsync<ValidationException>(() => service.DeleteAsync("../appsettings.json"));

        Assert.Equal(["cover.png", "clip.mp4"], storage.Files.Select(f => f.Name));
    }

    [Fact]
    public async Task LocalFileStorage_SavesListsAndDeletes()
    {
        var root = Path.Combine(Path.GetTempPath(), "myblog-test-" + Guid.NewGuid().ToString("N"));
        var storage = new LocalFileStorage(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Uploads:Path"] = root }).Build());
        try
        {
            await storage.SaveAsync("a.png", new MemoryStream(Png));
            await Assert.ThrowsAsync<IOException>(() => storage.SaveAsync("a.png", new MemoryStream(Mp4))); // never overwrites
            var file = storage.List().Single();
            Assert.Equal(("a.png", (long)Png.Length), (file.Name, file.Size));

            storage.Delete("a.png");
            Assert.Empty(storage.List());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
