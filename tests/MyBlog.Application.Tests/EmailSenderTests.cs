using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyBlog.Application.Common;
using MyBlog.Infrastructure;
using MyBlog.Infrastructure.Email;

namespace MyBlog.Application.Tests;

public class EmailSenderTests
{
    [Theory]
    [InlineData(null, typeof(SmtpEmailSender))] // an existing .env without the setting keeps working
    [InlineData("", typeof(SmtpEmailSender))]
    [InlineData("Smtp", typeof(SmtpEmailSender))]
    [InlineData("Resend", typeof(ResendEmailSender))]
    [InlineData("resend", typeof(ResendEmailSender))]
    public void Provider_SelectsTheSender(string? provider, Type expected)
    {
        var config = Config(("Email:Provider", provider));
        using var services = new ServiceCollection().AddSingleton(config).AddInfrastructure(config).BuildServiceProvider();

        Assert.IsType(expected, services.GetRequiredService<IEmailSender>());
    }

    [Fact]
    public void Provider_RejectsUnknownValues()
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => new ServiceCollection().AddInfrastructure(Config(("Email:Provider", "Resned"))));

        Assert.Contains("Resned", ex.Message);
    }

    [Fact]
    public async Task Resend_PostsTheEmailToTheApi()
    {
        var api = new FakeApi(HttpStatusCode.OK, """{"id":"1"}""");

        await Resend(api).SendEmailAsync("reader@example.com", "Hello", "<p>Hi</p>");

        Assert.Equal(HttpMethod.Post, api.Request!.Method);
        Assert.Equal("https://api.resend.com/emails", api.Request.RequestUri!.ToString());
        Assert.Equal("Bearer re_key", api.Request.Headers.Authorization!.ToString());
        Assert.NotEmpty(api.Request.Headers.UserAgent); // Resend answers 403 without it
        var body = JsonDocument.Parse(api.Body!).RootElement;
        Assert.Equal("MyBlog <no-reply@example.com>", body.GetProperty("from").GetString());
        Assert.Equal("reader@example.com", body.GetProperty("to").GetString());
        Assert.Equal("Hello", body.GetProperty("subject").GetString());
        Assert.Equal("<p>Hi</p>", body.GetProperty("html").GetString());
    }

    [Fact]
    public async Task Resend_ReportsWhyTheApiRefused()
    {
        var api = new FakeApi(HttpStatusCode.Forbidden, "The example.com domain is not verified.");

        var ex = await Assert.ThrowsAsync<EmailSendException>(
            () => Resend(api).SendEmailAsync("reader@example.com", "Hello", "<p>Hi</p>"));

        Assert.Contains("403", ex.Message);
        Assert.Contains("domain is not verified", ex.Message);
    }

    private static ResendEmailSender Resend(FakeApi api) => new(new HttpClient(api),
        Config(("Resend:ApiKey", "re_key"), ("Smtp:From", "MyBlog <no-reply@example.com>")));

    private static IConfiguration Config(params (string Key, string? Value)[] settings)
        => new ConfigurationBuilder().AddInMemoryCollection(settings.ToDictionary(s => s.Key, s => s.Value)).Build();

    private class FakeApi(HttpStatusCode status, string response) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Request = request;
            Body = await request.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(status) { Content = new StringContent(response) };
        }
    }
}
