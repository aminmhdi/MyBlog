using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Configuration;
using MyBlog.Application.Common;

namespace MyBlog.Infrastructure.Email;

/// <summary>Sends through Resend's HTTP API, for servers where the SMTP ports are blocked.</summary>
public class ResendEmailSender(HttpClient http, IConfiguration config) : IEmailSender
{
    public async Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        try
        {
            await SendAsync(email, subject, htmlMessage);
        }
        catch (Exception ex)
        {
            throw new EmailSendException(ex); // lets the error page say that the email failed
        }
    }

    private async Task SendAsync(string email, string subject, string htmlMessage)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config["Resend:ApiKey"]);
        request.Headers.UserAgent.ParseAdd("dotnet-httpclient/1.0"); // Resend answers 403 without a User-Agent
        request.Content = JsonContent.Create(new { from = config["Smtp:From"], to = email, subject, html = htmlMessage });

        using var response = await http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Resend answered {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }
}
