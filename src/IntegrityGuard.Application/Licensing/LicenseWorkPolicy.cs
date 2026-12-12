using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Licensing;

/// <summary>
/// IntegrityGuard is free, and a valid license is required before new work starts.
/// Register, then paste the emailed key. An expired license keeps saved folders,
/// scan history, restore, and Ask yAI. For 14 days after <see cref="ProductLicense.ExpiresUtc"/>,
/// new work still starts. After that, it waits for a renewed key.
/// A scan that is already running is not stopped here.
/// </summary>
public static class LicenseWorkPolicy
{
    public const string RegistrationMessage =
        "IntegrityGuard is free. Register at https://integrityguard.ysaai.com/Register and paste the license key from your email into Settings → License. Registration creates the license key for that email, so the same key can be sent again and a renewed key can be requested at https://integrityguard.ysaai.com/Renew. Adding a folder, creating a baseline, running a scan, checking for vulnerabilities, and starting an Agent job wait for that key.";

    public static readonly TimeSpan Grace = TimeSpan.FromDays(14);

    public static ProductLicenseStatus Select(IEnumerable<ProductLicenseStatus> statuses)
    {
        var withLicense = statuses.Where(status => status.License is not null).ToArray();
        var valid = withLicense.FirstOrDefault(status => status.Status == "Valid");
        if (valid is not null) return valid;
        var expired = withLicense
            .Where(status => status.Status == "Expired")
            .OrderByDescending(status => status.License!.ExpiresUtc)
            .FirstOrDefault();
        if (expired is not null) return expired;
        var unreadable = statuses.FirstOrDefault(status => status.Status == "Unreadable");
        return unreadable ?? new ProductLicenseStatus(
            "Not activated",
            "No license has been activated on this computer.");
    }

    public static LicenseWorkDecision Decide(ProductLicenseStatus status, DateTime utcNow)
    {
        if (string.Equals(status.Status, "Valid", StringComparison.Ordinal) && status.License is not null)
            return LicenseWorkDecision.Allowed;

        if (string.Equals(status.Status, "Unreadable", StringComparison.Ordinal))
            return new LicenseWorkDecision(false,
                "The saved license could not be read. Check file permissions in Settings → License, then try again.");

        if (string.Equals(status.Status, "Expired", StringComparison.Ordinal) && status.License is not null)
        {
            var expires = status.License.ExpiresUtc;
            var graceEnds = expires.Add(Grace);
            if (utcNow < graceEnds) return LicenseWorkDecision.Allowed;
            return new LicenseWorkDecision(false,
                $"This license expired on {expires:yyyy-MM-dd} UTC. The {(int)Grace.TotalDays}-day grace period ended on {graceEnds:yyyy-MM-dd} UTC. Adding a folder, creating a baseline, running a scan, checking for vulnerabilities, and starting an Agent job need a renewed key from https://integrityguard.ysaai.com/Renew. Saved folders, scan history, restore, and Ask yAI stay available.");
        }

        return new LicenseWorkDecision(false, RegistrationMessage);
    }
}

public readonly record struct LicenseWorkDecision(bool AllowNewWork, string? BlockMessage)
{
    public static LicenseWorkDecision Allowed { get; } = new(true, null);
}
