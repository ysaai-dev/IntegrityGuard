using System.Net.Mail;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class EmailSettingsStore(IOptions<IntegrityGuardOptions> options) : IEmailSettingsStore
{
    private string DirectoryPath => Path.Combine(options.Value.DataDirectory, "EmailNotifications");
    public EmailNotificationSettings Load()
    {
        var path = Path.Combine(DirectoryPath, "settings.json");
        if (!File.Exists(path)) return new();
        var settings = JsonSerializer.Deserialize<EmailNotificationSettings>(File.ReadAllText(path))
            ?? throw new InvalidOperationException("Email settings could not be read. Save them again in Settings > Email.");
        if (settings.Transport != "SMTP") throw new NotSupportedException("Only SMTP email delivery is supported. Configure SMTP before sending.");
        return settings;
    }
    public static void Validate(EmailNotificationSettings settings)
    {
        if (settings.Transport != "SMTP") throw new NotSupportedException("Only SMTP email delivery is supported. Configure SMTP before sending.");
        if (string.IsNullOrWhiteSpace(settings.Host) || settings.Host.Any(char.IsWhiteSpace) || settings.Host.Contains("://"))
            throw new ArgumentException("Enter an SMTP server hostname, without a URL or spaces.");
        if (settings.Port is < 1 or > 65535 || settings.Port == 465)
            throw new ArgumentException("Use a STARTTLS SMTP port, usually 587. Implicit TLS on port 465 is not supported in this version.");
        _ = new MailAddress(settings.Sender);
        ValidateDelivery(settings);
        if (!string.IsNullOrWhiteSpace(settings.Username) && !settings.HasPassword)
            throw new ArgumentException("Enter an SMTP password or app password, or leave username empty for an authenticated-by-network relay.");
    }
    private static void ValidateDelivery(EmailNotificationSettings settings)
    {
        var recipients = ParseRecipients(settings.Recipients);
        if (recipients.Count == 0) throw new ArgumentException("Enter at least one recipient email address.");
        if (recipients.Count > 20) throw new ArgumentException("Use no more than 20 recipients.");
        if (settings.Enabled && !settings.NotifyFailures && !settings.NotifySuccess)
            throw new ArgumentException("Choose at least one notification trigger.");
    }
    public static IReadOnlyList<MailAddress> ParseRecipients(string value) => value.Split([';', ',','\r','\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(v => new MailAddress(v)).ToArray();
    public static string ProtectPassword(string value)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Email credentials require Windows.");
        return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.LocalMachine));
    }
    public static string UnprotectPassword(string value)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Email credentials require Windows.");
        return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(value), null, DataProtectionScope.LocalMachine));
    }
    public void Save(EmailNotificationSettings settings)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Email settings require Windows.");
        Validate(settings);
        var reader = new SecurityIdentifier(settings.ReaderSid);
        // Restrict ciphertext and SMTP configuration to SYSTEM, administrators, and the configuring user.
        var directory = Directory.CreateDirectory(DirectoryPath);
        var acl = new DirectorySecurity();
        acl.SetAccessRuleProtection(true, false);
        foreach (var sid in new[] { new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null) })
            acl.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        acl.AddAccessRule(new FileSystemAccessRule(reader, FileSystemRights.ReadAndExecute, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        directory.SetAccessControl(acl);
        var temp = Path.Combine(DirectoryPath, "settings-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, Path.Combine(DirectoryPath, "settings.json"), true);

        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
