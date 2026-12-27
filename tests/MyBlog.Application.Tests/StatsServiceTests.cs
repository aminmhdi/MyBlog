using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Stats;
using MyBlog.Domain.Entities;

namespace MyBlog.Application.Tests;

public class StatsServiceTests
{
    private class FixedSalt : IDailySalt { public string Current => "salt"; }

    private static VisitInput Visit(string? referrer = null, string? utm = null) =>
        new("/posts/a", null, "1.2.3.4", "Mozilla", null, referrer, utm, "myblog.com");

    private static readonly DateTime Day = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task RecordVisit_OwnHostReferrer_StoresNullReferrerHost()
    {
        using var db = TestDb.Create();
        await new StatsService(db, new FixedSalt()).RecordVisitAsync(Visit("https://myblog.com/category/x"));
        Assert.Null((await db.PageVisits.SingleAsync()).ReferrerHost);
    }

    [Fact]
    public async Task RecordVisit_ExternalReferrer_StoresHostOnly()
    {
        using var db = TestDb.Create();
        await new StatsService(db, new FixedSalt()).RecordVisitAsync(Visit("https://news.ycombinator.com/item?id=1"));
        var v = await db.PageVisits.SingleAsync();
        Assert.Equal("news.ycombinator.com", v.ReferrerHost);
        Assert.Equal(VisitorHasher.Compute("salt", "1.2.3.4", "Mozilla"), v.VisitorHash);
    }

    [Fact]
    public async Task Dashboard_CountsViewsAndUniquePerDay()
    {
        using var db = TestDb.Create();
        db.PageVisits.AddRange(
            new PageVisit { Path = "/", VisitorHash = "a", VisitedAt = Day.AddHours(1) },
            new PageVisit { Path = "/", VisitorHash = "a", VisitedAt = Day.AddHours(2) },
            new PageVisit { Path = "/", VisitorHash = "b", VisitedAt = Day.AddHours(3) });
        await db.SaveChangesAsync();

        var d = await new StatsService(db, new FixedSalt()).GetDashboardAsync(Day, Day.AddDays(1));

        var day = d.Visits.Single();
        Assert.Equal((DateOnly.FromDateTime(Day), 3, 2), (day.Day, day.Views, day.UniqueVisitors));
    }

    [Fact]
    public async Task Dashboard_SourcePrefersUtmThenReferrerThenDirect()
    {
        using var db = TestDb.Create();
        db.PageVisits.AddRange(
            new PageVisit { Path = "/", VisitorHash = "a", VisitedAt = Day, UtmSource = "newsletter", ReferrerHost = "x.com" },
            new PageVisit { Path = "/", VisitorHash = "a", VisitedAt = Day, ReferrerHost = "x.com" },
            new PageVisit { Path = "/", VisitorHash = "a", VisitedAt = Day });
        await db.SaveChangesAsync();

        var d = await new StatsService(db, new FixedSalt()).GetDashboardAsync(Day, Day.AddDays(1));

        Assert.Equal(["Direct", "newsletter", "x.com"], d.TopSources.Select(s => s.Source).Order().ToArray());
        Assert.All(d.TopSources, s => Assert.Equal(1, s.Visits));
    }

    [Fact]
    public async Task Dashboard_ExcludesVisitsOutsideRange()
    {
        using var db = TestDb.Create();
        db.PageVisits.AddRange(
            new PageVisit { Path = "/", VisitorHash = "a", VisitedAt = Day.AddDays(-1) },
            new PageVisit { Path = "/", VisitorHash = "a", VisitedAt = Day.AddDays(1) });
        await db.SaveChangesAsync();

        var d = await new StatsService(db, new FixedSalt()).GetDashboardAsync(Day, Day.AddDays(1));

        Assert.Empty(d.Visits);
    }

    [Fact]
    public async Task Dashboard_SignUpsPerDay()
    {
        using var db = TestDb.Create();
        var u = await TestDb.AddUserAsync(db);
        u.CreatedAt = Day.AddHours(5);
        await db.SaveChangesAsync();

        var d = await new StatsService(db, new FixedSalt()).GetDashboardAsync(Day, Day.AddDays(1));

        Assert.Equal(new DailyCount(DateOnly.FromDateTime(Day), 1), d.SignUps.Single());
    }

    [Fact]
    public async Task Dashboard_TopPostsAndEngagement()
    {
        using var db = TestDb.Create();
        var (user, post) = await TestDb.SeedPostAsync(db);
        db.PageVisits.AddRange(
            new PageVisit { Path = "/p", PostId = post.Id, VisitorHash = "a", VisitedAt = Day },
            new PageVisit { Path = "/p", PostId = post.Id, VisitorHash = "b", VisitedAt = Day });
        db.Comments.Add(new Comment { PostId = post.Id, UserId = user.Id, Body = "x", CreatedAt = Day });
        db.Ratings.Add(new Rating { PostId = post.Id, UserId = user.Id, Stars = 4, CreatedAt = Day });
        await db.SaveChangesAsync();

        var d = await new StatsService(db, new FixedSalt()).GetDashboardAsync(Day, Day.AddDays(1));

        Assert.Equal(new PostViews(post.Id, post.Title, 2, 2), d.TopPosts.Single());
        Assert.Equal(new DailyEngagement(DateOnly.FromDateTime(Day), 1, 0, 1), d.Engagement.Single());
        Assert.Equal(new PostEngagement(post.Id, post.Title, 1, 0, 1, 4.0), d.PostEngagement.Single());
        Assert.Equal((2, 2, 0, 2), (d.TotalViews, d.VisitorDays, d.TotalSignUps, d.TotalEngagement));
    }

    [Theory]
    [InlineData(112, 100, 12)]
    [InlineData(50, 100, -50)]
    [InlineData(0, 4, -100)]
    [InlineData(5, 0, null)] // nothing to compare with
    [InlineData(0, 0, null)]
    public void PercentChange_ComparesWithPreviousPeriod(int current, int previous, int? expected) =>
        Assert.Equal(expected, DashboardDto.PercentChange(current, previous));
}
