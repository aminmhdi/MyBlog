using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Categories;

namespace MyBlog.Web.Pages;

public class CategoriesModel(ICategoryService categories) : PageModel
{
    public IReadOnlyList<CategoryLatestPostDto> Categories { get; private set; } = [];

    public async Task OnGetAsync() => Categories = await categories.ListWithLatestPostAsync();
}
