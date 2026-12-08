using MyBlog.Application.Stats;

namespace MyBlog.Application.Tests;

public class BotDetectorTests
{
    [Theory]
    [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1)", true)]
    [InlineData(null, true)]
    [InlineData("curl/8.4.0", true)]
    [InlineData("Mozilla/5.0 (Windows NT 10.0) Chrome/130", false)]
    public void IsBot_DetectsByUserAgent(string? ua, bool expected) => Assert.Equal(expected, BotDetector.IsBot(ua));
}
