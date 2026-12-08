namespace MyBlog.Application.Stats;

public record VisitInput(string Path, int? PostId, string Ip, string UserAgent, Guid? UserId, string? Referrer,
    string? UtmSource, string OwnHost);

public record DailyVisits(DateOnly Day, int Views, int UniqueVisitors);
public record PostViews(int PostId, string Title, int Views, int UniqueReaders);
public record SourceCount(string Source, int Visits);
public record DailyCount(DateOnly Day, int Count);
public record DailyEngagement(DateOnly Day, int Comments, int Reactions, int Ratings);
public record PostEngagement(int PostId, string Title, int Comments, int Reactions, int Ratings, double? AverageRating);

public record DashboardDto(IReadOnlyList<DailyVisits> Visits, IReadOnlyList<PostViews> TopPosts,
    IReadOnlyList<SourceCount> TopSources, IReadOnlyList<DailyCount> SignUps,
    IReadOnlyList<DailyEngagement> Engagement, IReadOnlyList<PostEngagement> PostEngagement);
