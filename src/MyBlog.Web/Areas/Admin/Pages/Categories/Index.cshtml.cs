using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Categories;
using MyBlog.Application.Common;

namespace MyBlog.Web.Areas.Admin.Pages.Categories;

public class IndexModel(ICategoryService categories) : PageModel
{
    public IReadOnlyList<CategoryDto> Categories { get; private set; } = [];

    public async Task OnGetAsync() => Categories = await categories.ListAsync();

    public Task<IActionResult> OnPostCreateAsync(string name) => Run(() => categories.CreateAsync(name), "Category created.");
    public Task<IActionResult> OnPostRenameAsync(int id, string name) => Run(() => categories.UpdateAsync(id, name), "Category renamed.");
    public Task<IActionResult> OnPostDeleteAsync(int id) => Run(() => categories.DeleteAsync(id), "Category deleted.");

    private async Task<IActionResult> Run(Func<Task> action, string success)
    {
        try
        {
            await action();
            TempData["Message"] = success;
        }
        catch (ValidationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToPage();
    }
}
