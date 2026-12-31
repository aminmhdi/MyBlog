namespace MyBlog.Application.Media;

public record MediaUseDto(int PostId, string Title);

public record MediaFileDto(string Name, string Url, long Size, DateTime AddedAt, bool IsVideo, IReadOnlyList<MediaUseDto> UsedIn);
