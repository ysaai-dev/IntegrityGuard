namespace IntegrityGuard.Application.Models;

public sealed class EmailNotificationSettings
{
    public string Transport { get; set; } = "SMTP";
    public bool Enabled { get; set; }
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string Username { get; set; } = "";
    public string Sender { get; set; } = "";
    public string Recipients { get; set; } = "";
    public bool NotifyFailures { get; set; } = true;
    public bool NotifySuccess { get; set; }
    public string? ProtectedPassword { get; set; }
    public string ReaderSid { get; set; } = "";
    public bool HasPassword => !string.IsNullOrWhiteSpace(ProtectedPassword);
}
