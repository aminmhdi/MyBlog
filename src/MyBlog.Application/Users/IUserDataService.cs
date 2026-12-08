namespace MyBlog.Application.Users;

public interface IUserDataService
{
    /// <summary>Removes the user's content and links. The caller deletes the Identity user afterwards.</summary>
    Task DeleteUserDataAsync(Guid userId);
}
