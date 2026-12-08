namespace MyBlog.Application.Stats;

public interface IStatsService
{
    Task RecordVisitAsync(VisitInput input);
    /// <summary>Dashboard for [fromUtc, toUtc).</summary>
    Task<DashboardDto> GetDashboardAsync(DateTime fromUtc, DateTime toUtc);
}
