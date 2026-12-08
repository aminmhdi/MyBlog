using MyBlog.Application.Common;

namespace MyBlog.Application.Tests;

public class SlugHelperTests
{
    [Theory]
    [InlineData("Hello, World! 2026", "hello-world-2026")]
    [InlineData("  --Café  au lait-- ", "cafe-au-lait")]
    public void ToSlug_ProducesLowercaseAsciiDashes(string input, string expected)
        => Assert.Equal(expected, SlugHelper.ToSlug(input));
}
