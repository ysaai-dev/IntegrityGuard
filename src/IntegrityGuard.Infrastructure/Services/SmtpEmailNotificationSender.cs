using System.Net;
using System.Net.Mail;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class SmtpEmailNotificationSender : IEmailNotificationSender
{
    public async Task SendAsync(EmailNotificationSettings settings, string subject, string body, CancellationToken cancellationToken = default)
    {
        EmailSettingsStore.Validate(settings);
        using var message = new MailMessage { From = new MailAddress(settings.Sender), Subject = subject, Body = body, IsBodyHtml = false };
        foreach (var recipient in EmailSettingsStore.ParseRecipients(settings.Recipients)) message.To.Add(recipient);
        using var client = new SmtpClient(settings.Host, settings.Port) { EnableSsl = true, UseDefaultCredentials = false, Timeout = 30000 };
        if (!string.IsNullOrWhiteSpace(settings.Username))
            client.Credentials = new NetworkCredential(settings.Username, EmailSettingsStore.UnprotectPassword(settings.ProtectedPassword!));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(30));
        await client.SendMailAsync(message, deadline.Token);
    }
}
