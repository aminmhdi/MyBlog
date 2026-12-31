using System.Text;

namespace MyBlog.Application.Media;

public static class MediaValidator
{
    public const int HeaderLength = 64;

    // MOV, HEIC and AVIF files start like MP4; only the brand tells them apart.
    private static readonly string[] Mp4Brands = ["iso", "mp4", "avc1", "M4V", "MSNV", "dash", "XAVC"];

    /// <summary>Returns the file extension for a supported image or video header (magic bytes), or null.</summary>
    public static string? DetectExtension(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF })) return "jpg";
        if (header.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return "png";
        if (header.StartsWith("GIF87a"u8) || header.StartsWith("GIF89a"u8)) return "gif";
        if (header.Length >= 12 && header.StartsWith("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8)) return "webp";
        if (header.Length >= 12 && header[4..8].SequenceEqual("ftyp"u8))
        {
            var brand = Encoding.ASCII.GetString(header[8..12]);
            if (Mp4Brands.Any(b => brand.StartsWith(b, StringComparison.Ordinal))) return "mp4";
        }
        // MKV has the same signature, followed by another document type.
        if (header.StartsWith(new byte[] { 0x1A, 0x45, 0xDF, 0xA3 }) && header.IndexOf("webm"u8) > 0) return "webm";
        return null;
    }

    public static bool IsVideo(string extension) => extension is "mp4" or "webm";
}
