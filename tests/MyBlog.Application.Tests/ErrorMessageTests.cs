using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MyBlog.Application.Common;

namespace MyBlog.Application.Tests;

public class ErrorMessageTests
{
    [Fact]
    public void For_ShowsBusinessRuleMessages()
        => Assert.Equal("Category has posts.", ErrorMessage.For(new ValidationException("Category has posts.")));

    [Fact]
    public void For_FindsTheKnownErrorInsideAWrapper()
        => Assert.Contains("database", ErrorMessage.For(new DbUpdateException("wrapper", new SqliteException("secret", 1))));

    [Fact]
    public void For_NamesTheEmailWhenSendingFails()
        => Assert.Contains("email couldn't be sent", ErrorMessage.For(new EmailSendException(new IOException("secret"))));

    [Fact]
    public void For_NeverShowsTechnicalDetails()
    {
        Exception[] errors =
        [
            new InvalidOperationException("secret"),
            new DbUpdateException("secret", new SqliteException("secret", 1)),
            new EmailSendException(new IOException("secret")),
        ];
        Assert.All(errors, e => Assert.DoesNotContain("secret", ErrorMessage.For(e)));
        Assert.NotEmpty(ErrorMessage.For(null)); // /Error opened directly
    }
}
