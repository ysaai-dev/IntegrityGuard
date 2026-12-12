namespace IntegrityGuard.Application.Security;

public static class DependencyCheckNvdApiKeyStatus
{
    public const string EnvironmentVariableName = "NVD_API_KEY";

    public static bool IsConfigured(string? configuredKey, string? environmentKey) =>
        !string.IsNullOrWhiteSpace(configuredKey) || !string.IsNullOrWhiteSpace(environmentKey);

    public static string DescribeForUi(bool isConfigured, bool savedInIntegrityGuard) =>
        savedInIntegrityGuard
            ? "NVD API key: saved in IntegrityGuard on this PC (stored under ProgramData)."
            : isConfigured
                ? "NVD API key: detected from Windows NVD_API_KEY or config file."
                : "NVD API key: not set — paste your key below or use Get NVD API key.";

    public static string NvdApiKeyFieldHint(bool hasSavedInApp) =>
        hasSavedInApp
            ? "Paste a new key only to replace the saved one (stored locally, not shown)."
            : "Paste your free NIST NVD API key here, then click Save.";
}
