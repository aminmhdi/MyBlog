using System.Net;
using System.Xml.Linq;

namespace MyBlog.Application.Posts;

public static class RssFeed
{
    /// <summary>RSS 2.0 with summaries only; <paramref name="siteUrl"/> has no trailing slash.</summary>
    public static string Build(string siteUrl, IEnumerable<PostFeedDto> posts)
    {
        XNamespace atom = "http://www.w3.org/2005/Atom";
        return new XDocument(new XElement("rss", new XAttribute("version", "2.0"), new XAttribute(XNamespace.Xmlns + "atom", atom),
            new XElement("channel",
                new XElement("title", "Amin Mohammadi"),
                new XElement("link", siteUrl + "/blog"),
                new XElement("description", "New posts by Amin Mohammadi"),
                new XElement("language", "en"),
                new XElement(atom + "link", new XAttribute("href", siteUrl + "/feed.xml"), new XAttribute("rel", "self"),
                    new XAttribute("type", "application/rss+xml")),
                posts.Select(p => new XElement("item",
                    new XElement("title", XmlText(p.Title)),
                    new XElement("link", $"{siteUrl}/posts/{p.Slug}"),
                    new XElement("guid", $"{siteUrl}/posts/{p.Slug}"),
                    new XElement("pubDate", p.PublishedAt.ToString("R")),
                    p.Tags.Prepend(p.CategoryName).Select(c => new XElement("category", XmlText(c))),
                    // Feed readers treat the description as HTML, so "List<T>" needs its own escaping.
                    new XElement("description", WebUtility.HtmlEncode(XmlText(p.Summary)))))))).ToString();
    }

    /// <summary>Drops characters XML can't hold; one pasted into a title would break the whole feed.</summary>
    private static string XmlText(string text) => string.Concat(text.EnumerateRunes()
        .Where(r => r.Value is '\t' or '\n' or '\r' or (>= 0x20 and not 0xFFFE and not 0xFFFF)));
}
