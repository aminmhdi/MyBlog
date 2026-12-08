using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Common;
using MyBlog.Domain.Entities;

namespace MyBlog.Application.Stats;

public class StatsService(IAppDbContext db, IDailySalt salt) : IStatsService
{
    public async Task RecordVisitAsync(VisitInput input)
    {
        string? referrerHost = null;
        if (Uri.TryCreate(input.Referrer, UriKind.Absolute, out var uri)
            && !string.Equals(uri.Host, input.OwnHost, StringComparison.OrdinalIgnoreCase))
            referrerHost = Trim(uri.Host.ToLowerInvariant(), 255);

        db.PageVisits.Add(new PageVisit
        {
            Path = Trim(input.Path, 500)!,
            PostId = input.PostId,
            VisitorHash = VisitorHasher.Compute(salt.Current, input.Ip, input.UserAgent),
            UserId = input.UserId,
            ReferrerHost = referrerHost,
            UtmSource = Trim(input.UtmSource?.Trim().ToLowerInvariant(), 100) is { Length: > 0 } utm ? utm : null,
            VisitedAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();
    }

    public async Task<DashboardDto> GetDashboardAsync(DateTime fromUtc, DateTime toUtc)
    {
        var visits = db.PageVisits.Where(v => v.VisitedAt >= fromUtc && v.VisitedAt < toUtc);

        var daily = (await visits.GroupBy(v => v.VisitedAt.Date)
                .Select(g => new { g.Key, Views = g.Count(), Unique = g.Select(v => v.VisitorHash).Distinct().Count() })
                .ToListAsync())
            .Select(x => new DailyVisits(DateOnly.FromDateTime(x.Key), x.Views, x.Unique)).OrderBy(x => x.Day).ToList();

        var topRows = await visits.Where(v => v.PostId != null)
            .GroupBy(v => v.PostId!.Value)
            .Select(g => new { PostId = g.Key, Views = g.Count(), Unique = g.Select(v => v.VisitorHash).Distinct().Count() })
            .OrderByDescending(x => x.Views).Take(10)
            .Join(db.Posts, x => x.PostId, p => p.Id, (x, p) => new { x.PostId, p.Title, x.Views, x.Unique })
            .ToListAsync();
        var topPosts = topRows.OrderByDescending(x => x.Views)
            .Select(x => new PostViews(x.PostId, x.Title, x.Views, x.Unique)).ToList();

        var sources = (await visits.GroupBy(v => v.UtmSource ?? v.ReferrerHost ?? "Direct")
                .Select(g => new { g.Key, N = g.Count() })
                .OrderByDescending(x => x.N).Take(10).ToListAsync())
            .Select(x => new SourceCount(x.Key, x.N)).ToList();

        var signUps = (await db.Users.Where(u => u.CreatedAt >= fromUtc && u.CreatedAt < toUtc)
                .GroupBy(u => u.CreatedAt.Date).Select(g => new { g.Key, Count = g.Count() }).ToListAsync())
            .Select(x => new DailyCount(DateOnly.FromDateTime(x.Key), x.Count)).OrderBy(x => x.Day).ToList();

        var comments = db.Comments.Where(c => c.CreatedAt >= fromUtc && c.CreatedAt < toUtc && !c.IsDeleted);
        var reactions = db.Reactions.Where(r => r.CreatedAt >= fromUtc && r.CreatedAt < toUtc);
        var ratings = db.Ratings.Where(r => r.CreatedAt >= fromUtc && r.CreatedAt < toUtc);

        var cDay = await comments.GroupBy(c => c.CreatedAt.Date).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        var reDay = await reactions.GroupBy(c => c.CreatedAt.Date).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        var raDay = await ratings.GroupBy(c => c.CreatedAt.Date).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        var engagement = cDay.Keys.Union(reDay.Keys).Union(raDay.Keys).Order()
            .Select(d => new DailyEngagement(DateOnly.FromDateTime(d), cDay.GetValueOrDefault(d), reDay.GetValueOrDefault(d), raDay.GetValueOrDefault(d)))
            .ToList();

        var cPost = await comments.GroupBy(c => c.PostId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        var rePost = await reactions.GroupBy(c => c.PostId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        var raPost = await ratings.GroupBy(c => c.PostId).Select(g => new { g.Key, N = g.Count(), Avg = g.Average(r => (double)r.Stars) })
            .ToDictionaryAsync(x => x.Key);
        var postIds = cPost.Keys.Union(rePost.Keys).Union(raPost.Keys).ToList();
        var titles = await db.Posts.Where(p => postIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Title);
        var postEngagement = postIds.Where(titles.ContainsKey)
            .Select(id => new PostEngagement(id, titles[id], cPost.GetValueOrDefault(id), rePost.GetValueOrDefault(id),
                raPost.TryGetValue(id, out var ra) ? ra.N : 0, raPost.TryGetValue(id, out var rb) ? rb.Avg : null))
            .OrderByDescending(x => x.Comments).ThenByDescending(x => x.Reactions + x.Ratings).ToList();

        return new DashboardDto(daily, topPosts, sources, signUps, engagement, postEngagement);
    }

    private static string? Trim(string? s, int max) => s is null || s.Length <= max ? s : s[..max];
}
