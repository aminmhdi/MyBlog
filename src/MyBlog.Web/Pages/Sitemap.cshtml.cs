using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Categories;
using MyBlog.Application.Posts;

namespace MyBlog.Web.Pages;

public class SitemapModel(IPostService posts, ICategoryService categories) : PageModel
{
    private static readonly XNamespace Ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

    public async Task<IActionResult> OnGetAsync()
    {
        var published = await posts.GetPublishedAsync(1, int.MaxValue, null, null);
        var urlset = new XElement(Ns + "urlset",
            Entry("/Index"),
            Entry("/Categories"),
            Entry("/About"),
            (await categories.ListWithLatestPostAsync()).Select(c => Entry("/Category", c.Category.Slug)),
            published.Items.Select(p => Entry("/Posts/Details", p.Slug, p.UpdatedAt > p.PublishedAt ? p.UpdatedAt : p.PublishedAt)));
        return Content(urlset.ToString(), "application/xml");
    }

    private XElement Entry(string page, string? slug = null, DateTime? changed = null) =>
        new(Ns + "url",
            new XElement(Ns + "loc", Url.PageLink(page, values: new { slug })),
            changed is { } date ? new XElement(Ns + "lastmod", date.ToString("yyyy-MM-dd")) : null);
}
