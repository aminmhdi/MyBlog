using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace MyBlog.Infrastructure.Email;

public class SmtpEmailSender(IConfiguration config) : IEmailSender
{
    public async Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        var smtp = config.GetSection("Smtp");
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(smtp["From"] ?? "no-reply@localhost"));
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = htmlMessage };

        using var client = new SmtpClient();
        var useSsl = smtp.GetValue<bool>("UseSsl");
        await client.ConnectAsync(smtp["Host"] ?? "localhost", smtp.GetValue("Port", 25),
            useSsl ? SecureSocketOptions.Auto : SecureSocketOptions.None);
        if (!string.IsNullOrEmpty(smtp["User"])) await client.AuthenticateAsync(smtp["User"]!, smtp["Password"] ?? "");
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }
}
