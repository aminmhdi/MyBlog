using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Comments;
using MyBlog.Application.Posts;
using MyBlog.Application.Stats;
using MyBlog.Domain.Enums;

namespace MyBlog.Web.Areas.Admin.Pages;

public class IndexModel(IStatsService stats, ICommentService comments, IPostService posts) : PageModel
{
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? To { get; set; }
    public DashboardDto Data { get; private set; } = null!;
    public DashboardDto Previous { get; private set; } = null!;
    public IReadOnlyList<DateOnly> Days { get; private set; } = [];
    public IReadOnlyList<CommentAdminRowDto> LatestComments { get; private set; } = [];
    public IReadOnlyList<PostAdminRowDto> Drafts { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        To ??= today;
        From ??= To.Value.AddDays(-29);
        if (From > To) (From, To) = (To, From);
        if (To.Value.DayNumber - From.Value.DayNumber > 366) From = To.Value.AddDays(-366);
        Days = Enumerable.Range(0, To.Value.DayNumber - From.Value.DayNumber + 1).Select(i => From.Value.AddDays(i)).ToList();

        var fromUtc = From.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = To.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc); // inclusive "to" day
        Data = await stats.GetDashboardAsync(fromUtc, toUtc);
        // shortcut: runs every dashboard query again just for four totals; add a totals-only query if this page gets slow
        Previous = await stats.GetDashboardAsync(fromUtc.AddDays(-Days.Count), fromUtc);

        LatestComments = await comments.ListForAdminAsync(null, take: 5);
        Drafts = (await posts.ListAllAsync()).Where(p => p.Status == PostStatus.Draft).ToList();
    }

    /// <summary>Chart series with every day in range present (zero-filled).</summary>
    public object ChartData()
    {
        var visits = Data.Visits.ToDictionary(v => v.Day);
        var signUps = Data.SignUps.ToDictionary(v => v.Day, v => v.Count);
        var engagement = Data.Engagement.ToDictionary(v => v.Day);
        return new
        {
            labels = Days.Select(d => d.ToString("MMM d")),
            views = Days.Select(d => visits.GetValueOrDefault(d)?.Views ?? 0),
            unique = Days.Select(d => visits.GetValueOrDefault(d)?.UniqueVisitors ?? 0),
            signUps = Days.Select(d => signUps.GetValueOrDefault(d)),
            comments = Days.Select(d => engagement.GetValueOrDefault(d)?.Comments ?? 0),
            reactions = Days.Select(d => engagement.GetValueOrDefault(d)?.Reactions ?? 0),
            ratings = Days.Select(d => engagement.GetValueOrDefault(d)?.Ratings ?? 0),
        };
    }
}
