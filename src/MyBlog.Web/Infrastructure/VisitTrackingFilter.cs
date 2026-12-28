using System.Security.Claims;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Stats;

namespace MyBlog.Web.Infrastructure;

/// <summary>Records a PageVisit for every public page that renders successfully.</summary>
public class VisitTrackingFilter(IStatsService stats, ILogger<VisitTrackingFilter> log) : IAsyncPageFilter
{
    public const string PostIdKey = "PostId";

    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var executed = await next();
        var http = context.HttpContext;
        var path = http.Request.Path;
        if (!HttpMethods.IsGet(http.Request.Method) || executed.Exception is not null || executed.Result is not PageResult
            || context.ActionDescriptor.AreaName is not null // Admin and Identity pages
            || http.Features.Get<IExceptionHandlerFeature>() is not null) // the error page
            return;

        var ua = http.Request.Headers.UserAgent.ToString();
        if (BotDetector.IsBot(ua)) return;

        try
        {
            await stats.RecordVisitAsync(new VisitInput(
                path.Value ?? "/",
                http.Items[PostIdKey] as int?,
                http.Connection.RemoteIpAddress?.ToString() ?? "",
                ua,
                Guid.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null,
                http.Request.Headers.Referer.ToString(),
                http.Request.Query["utm_source"].ToString(),
                http.Request.Host.Host));
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Recording a visit failed"); // stats must never break a page
        }
    }
}
