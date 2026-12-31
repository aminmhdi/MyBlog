using Ganss.Xss;

namespace MyBlog.Application.Common;

public static class HtmlContent
{
    private static readonly HtmlSanitizer Sanitizer = Create();

    private static HtmlSanitizer Create()
    {
        var s = new HtmlSanitizer();
        s.AllowedAttributes.Add("class"); // Quill formatting: ql-align-*, ql-syntax, ql-indent-*
        s.AllowedTags.Add("video");
        s.AllowedAttributes.Add("controls");
        s.AllowedAttributes.Add("preload");
        return s;
    }

    public static string Sanitize(string html) => Sanitizer.Sanitize(html ?? "");
}
