namespace MyBlog.Application.Stats;

public static class BotDetector
{
    private static readonly string[] Markers = ["bot", "crawler", "spider", "slurp", "curl", "wget", "python-requests", "headless"];

    // shortcut: keyword match only; switch to a maintained UA list if bot traffic skews the numbers.
    public static bool IsBot(string? userAgent) =>
        string.IsNullOrWhiteSpace(userAgent) || Markers.Any(m => userAgent.Contains(m, StringComparison.OrdinalIgnoreCase));
}
