namespace MyBlog.Application.Users;

public interface IUserDataService
{
    /// <summary>
    /// Removes the user's content and links. The caller deletes the Identity user afterwards.
    /// Throws if the user has written posts, unless <paramref name="deletePosts"/> is set: then those go too, with everyone's comments on them.
    /// </summary>
    Task DeleteUserDataAsync(Guid userId, bool deletePosts = false);
}
