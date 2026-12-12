namespace IntegrityGuard.Application.Security;

public sealed record ScannerInstallGuide(
    string ScannerName,
    string Title,
    string Introduction,
    IReadOnlyList<string> Steps,
    string? DownloadUrl,
    string DownloadButtonLabel,
    string VendorGuideUrl,
    string VendorGuideButtonLabel,
    string? InstallScriptRelativePath = null,
    string? InstallScriptButtonLabel = null);

public static class SecurityScannerInstallGuides
{
    public static ScannerInstallGuide? TryGet(string? scannerName) =>
        scannerName switch
        {
            "Semgrep" => Semgrep,
            "Trivy" => Trivy,
            "Dependency-Check" => DependencyCheck,
            _ => null
        };

    public static ScannerInstallGuide Trivy { get; } = new(
        ScannerName: "Trivy",
        Title: "Install Trivy (Windows)",
        Introduction: "Trivy checks projects for known library vulnerabilities.",
        Steps:
        [
            "Click Run installer and wait until the window says it finished.",
            "Press any key when prompted. After successful setup, the guide closes and Settings checks whether Trivy can be marked Ready.",
            "Under Trivy vulnerability data, click Update once."
        ],
        DownloadUrl: SecurityScannerInstallLinks.TrivyWindowsDownloadUrl,
        DownloadButtonLabel: "Manual zip",
        VendorGuideUrl: SecurityScannerInstallLinks.TrivyInstallUrl,
        VendorGuideButtonLabel: "Web docs",
        InstallScriptRelativePath: "Tools\\Install-Trivy.bat",
        InstallScriptButtonLabel: "Run installer");

    public static ScannerInstallGuide Semgrep { get; } = new(
        ScannerName: "Semgrep",
        Title: "Install Semgrep (Windows)",
        Introduction: "Semgrep scans source code for security issues.",
        Steps:
        [
            "Click Run installer and wait until the window says it finished. Internet is required.",
            "Press any key when prompted. The guide closes after successful setup and Settings checks whether Semgrep is ready.",
            "Run a full scan. Findings appear under Vulnerabilities."
        ],
        DownloadUrl: SecurityScannerInstallLinks.SemgrepInstallUrl,
        DownloadButtonLabel: "Web docs",
        VendorGuideUrl: SecurityScannerInstallLinks.SemgrepInstallUrl,
        VendorGuideButtonLabel: "Semgrep quickstart",
        InstallScriptRelativePath: "Tools\\Install-Semgrep.bat",
        InstallScriptButtonLabel: "Run installer");

    public static ScannerInstallGuide DependencyCheck { get; } = new(
        ScannerName: "Dependency-Check",
        Title: "Install OWASP Dependency-Check (optional)",
        Introduction:
            "Optional. Trivy covers most library vulnerabilities. Use Dependency-Check when you need an OWASP NVD scan.",
        Steps:
        [
            "Click Run installer and wait until the window says it finished. It installs Java if needed.",
            "Press any key when prompted. The guide closes after successful setup and Settings checks whether Dependency-Check is ready.",
            "Save an NVD API key, then click Update. Turn on Use in scans to include Dependency-Check in full scans."
        ],
        DownloadUrl: SecurityScannerInstallLinks.DependencyCheckGitHubReleasesUrl,
        DownloadButtonLabel: "GitHub releases",
        VendorGuideUrl: SecurityScannerInstallLinks.DependencyCheckInstallUrl,
        VendorGuideButtonLabel: "OWASP project page",
        InstallScriptRelativePath: "Tools\\Install-DependencyCheck.bat",
        InstallScriptButtonLabel: "Run installer");
}
