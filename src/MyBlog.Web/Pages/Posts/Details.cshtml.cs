using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Comments;
using MyBlog.Application.Common;
using MyBlog.Application.Engagement;
using MyBlog.Application.Posts;
using MyBlog.Domain.Enums;
using MyBlog.Web.Infrastructure;

namespace MyBlog.Web.Pages.Posts;

public class DetailsModel(IPostService posts, ICommentService comments, IEngagementService engagement) : PageModel
{
    public PostDetailDto Post { get; private set; } = null!;
    public IReadOnlyList<CommentThreadDto> Threads { get; private set; } = [];
    public Guid? CurrentUserId { get; private set; }

    public async Task<IActionResult> OnGetAsync(string slug)
    {
        CurrentUserId = UserId();
        var post = await posts.GetPublishedBySlugAsync(slug, CurrentUserId);
        if (post is null) return NotFound();
        Post = post;
        Threads = await comments.GetThreadsAsync(post.Id);
        HttpContext.Items[VisitTrackingFilter.PostIdKey] = post.Id;
        return Page();
    }

    public Task<IActionResult> OnPostCommentAsync(string slug, string body, int? replyTo) =>
        Act(slug, id => comments.AddAsync(id, UserId()!.Value, body, replyTo));

    public Task<IActionResult> OnPostDeleteCommentAsync(string slug, int commentId) =>
        Act(slug, _ => comments.DeleteAsync(commentId, UserId()!.Value, User.IsInRole("Admin")));

    public Task<IActionResult> OnPostReactAsync(string slug, ReactionType? type) =>
        Act(slug, id => engagement.SetReactionAsync(id, UserId()!.Value, type), "#reactions");

    public Task<IActionResult> OnPostRateAsync(string slug, int stars) =>
        Act(slug, id => engagement.SetRatingAsync(id, UserId()!.Value, stars), "#reactions");

    private async Task<IActionResult> Act(string slug, Func<int, Task> action, string anchor = "#comments")
    {
        // Razor Pages ignores [Authorize] on handlers, so POST handlers check sign-in here.
        if (UserId() is null) return Challenge();
        var post = await posts.GetPublishedBySlugAsync(slug, null);
        if (post is null) return NotFound();
        try
        {
            await action(post.Id);
        }
        catch (ValidationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        return Redirect(Url.Page("/Posts/Details", new { slug }) + anchor);
    }

    private Guid? UserId() => Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;
}

public record CommentView(CommentDto Comment, string Slug, Guid? CurrentUserId, bool IsAdmin)
{
    public bool CanDelete => !Comment.IsDeleted && CurrentUserId is not null && (IsAdmin || Comment.UserId == CurrentUserId);
}
