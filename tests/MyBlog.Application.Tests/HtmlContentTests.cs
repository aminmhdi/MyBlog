using MyBlog.Application.Common;

namespace MyBlog.Application.Tests;

public class HtmlContentTests
{
    [Fact]
    public void Sanitize_RemovesScript() =>
        Assert.DoesNotContain("<script", HtmlContent.Sanitize("<p>a</p><script>alert(1)</script>"));

    [Fact]
    public void Sanitize_RemovesJavascriptHref() =>
        Assert.DoesNotContain("javascript:", HtmlContent.Sanitize("<a href=\"javascript:alert(1)\">x</a>"));

    [Fact]
    public void Sanitize_KeepsUploadImage_RemovesOnError()
    {
        var html = HtmlContent.Sanitize("<img src=\"/uploads/a.png\" onerror=\"alert(1)\">");
        Assert.Contains("src=\"/uploads/a.png\"", html);
        Assert.DoesNotContain("onerror", html);
    }

    [Fact]
    public void Sanitize_KeepsQuillFormatting()
    {
        const string input = "<p class=\"ql-align-center\"><strong>b</strong></p>";
        Assert.Equal(input, HtmlContent.Sanitize(input));
    }

    [Fact]
    public void Sanitize_KeepsVideoPlayer_RemovesOnError()
    {
        const string input = "<video src=\"/uploads/a.mp4\" controls=\"\" preload=\"metadata\"></video>";
        Assert.Equal(input, HtmlContent.Sanitize(input.Replace(" controls", " onerror=\"alert(1)\" controls")));
    }
}
