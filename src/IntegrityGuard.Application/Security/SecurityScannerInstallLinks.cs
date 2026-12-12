namespace IntegrityGuard.Application.Security;

/// <summary>Official install/documentation URLs (BYO scanners).</summary>
public static class SecurityScannerInstallLinks
{
    public const string SemgrepInstallUrl = "https://semgrep.dev/docs/getting-started/";
    public const string TrivyInstallUrl = "https://trivy.dev/docs/latest/getting-started/installation/";
    /// <summary>GitHub “latest release” page — Windows zip is under Assets (easier than the docs hub).</summary>
    public const string TrivyWindowsDownloadUrl = "https://github.com/aquasecurity/trivy/releases/latest";

    /// <summary>Microsoft App Installer / winget bootstrap.</summary>
    public const string WingetInstallUrl = "https://aka.ms/getwinget";
    public const string DependencyCheckInstallUrl = "https://owasp.org/www-project-dependency-check/";

    public const string DependencyCheckGitHubReleasesUrl =
        "https://github.com/dependency-check/DependencyCheck/releases/latest";

    public const string NvdApiKeyRequestUrl = "https://nvd.nist.gov/developers/request-an-api-key";

    public static string? TryGetInstallUrl(string? scannerName) =>
        scannerName switch
        {
            "Semgrep" => SemgrepInstallUrl,
            "Trivy" => TrivyInstallUrl,
            "Dependency-Check" => DependencyCheckInstallUrl,
            _ => null
        };
}
