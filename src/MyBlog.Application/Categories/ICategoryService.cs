namespace MyBlog.Application.Categories;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> ListAsync();
    Task<CategoryDto?> GetBySlugAsync(string slug);
    Task<int> CreateAsync(string name);
    Task UpdateAsync(int id, string name);
    Task DeleteAsync(int id);
}
