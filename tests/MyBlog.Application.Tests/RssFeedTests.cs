using System.Xml.Linq;
using MyBlog.Application.Posts;

namespace MyBlog.Application.Tests;

public class RssFeedTests
{
    private static PostFeedDto Post(string title = "Hello", string summary = "sum") =>
        new(title, "hello", summary, "Dot Net", new DateTime(2026, 1, 5, 9, 0, 0), ["C#", "docker"]);

    private static XElement SingleItem(PostFeedDto post) =>
        XDocument.Parse(RssFeed.Build("https://blog.test", [post])).Descendants("item").Single();

    [Fact]
    public void Build_WritesTheChannelAndEachPost()
    {
        var item = SingleItem(Post());

        Assert.Equal("https://blog.test/blog", item.Parent!.Element("link")!.Value);
        Assert.Equal("Hello", item.Element("title")!.Value);
        Assert.Equal("https://blog.test/posts/hello", item.Element("link")!.Value);
        Assert.Equal("https://blog.test/posts/hello", item.Element("guid")!.Value);
        Assert.Equal("Mon, 05 Jan 2026 09:00:00 GMT", item.Element("pubDate")!.Value);
        Assert.Equal(["Dot Net", "C#", "docker"], item.Elements("category").Select(c => c.Value));
    }

    [Fact]
    public void Build_DropsControlCharactersThatXmlForbids()
    {
        // A vertical tab comes along when text is pasted from Word or PowerPoint.
        Assert.Equal("ab 🎉", SingleItem(Post(title: "a\vb 🎉")).Element("title")!.Value);
    }

    [Fact]
    public void Build_EscapesTheSummary_BecauseReadersTreatItAsHtml()
    {
        Assert.Equal("List&lt;T&gt; &amp; more", SingleItem(Post(summary: "List<T> & more")).Element("description")!.Value);
    }

    [Fact]
    public void Build_WithoutPosts_IsStillAFeed()
    {
        Assert.Empty(XDocument.Parse(RssFeed.Build("https://blog.test", [])).Root!.Element("channel")!.Elements("item"));
    }
}
