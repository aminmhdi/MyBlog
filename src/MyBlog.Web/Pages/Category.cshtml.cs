using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Categories;
using MyBlog.Application.Common;
using MyBlog.Application.Posts;

namespace MyBlog.Web.Pages;

public class CategoryModel(ICategoryService categories, IPostService posts) : PageModel
{
    [BindProperty(SupportsGet = true, Name = "page")] public int PageNumber { get; set; } = 1;
    public CategoryDto Category { get; private set; } = null!;
    public PagedResult<PostSummaryDto> Posts { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(string slug)
    {
        var category = await categories.GetBySlugAsync(slug);
        if (category is null) return NotFound();
        Category = category;
        Posts = await posts.GetPublishedAsync(PageNumber, IndexModel.PageSize, slug, null);
        return Page();
    }
}
