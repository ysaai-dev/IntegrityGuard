namespace IntegrityGuard.Scanner.DependencyCheck;

internal static class DependencyCheckUserMessages
{
    public const string NvdApiKeyHint =
        "NIST’s NVD now requires a free API key for Dependency-Check to download CVE data. " +
        "Request one at https://nvd.nist.gov/developers/request-an-api-key then set the Windows user or system environment variable NVD_API_KEY " +
        "(restart IntegrityGuard after setting it). Most people use Trivy for library CVEs and skip Dependency-Check.";

    public static string FormatFailure(string? rawDetail, bool hasNvdApiKeyConfigured)
    {
        if (string.IsNullOrWhiteSpace(rawDetail))
        {
            return "Dependency-Check data update failed.";
        }

        var detail = rawDetail.Trim();
        if (detail.Length > 400)
        {
            detail = detail[..400] + "…";
        }

        if (LooksLikeNvdUpdateFailure(rawDetail) && !hasNvdApiKeyConfigured)
        {
            return NvdApiKeyHint + Environment.NewLine + Environment.NewLine + detail;
        }

        if (LooksLikeNvdUpdateFailure(rawDetail) && hasNvdApiKeyConfigured)
        {
            return "Dependency-Check could not update NVD data. Confirm the key is active at nvd.nist.gov, "
                   + "wait a few minutes after creating a new key, check firewall/VPN, and try again. "
                   + "Or use Trivy instead of Dependency-Check for library CVEs.";
        }

        return detail;
    }

    private static bool LooksLikeNvdUpdateFailure(string text) =>
        text.Contains("NVD", StringComparison.OrdinalIgnoreCase)
        || text.Contains("NvdApi", StringComparison.OrdinalIgnoreCase)
        || text.Contains("UpdateException", StringComparison.OrdinalIgnoreCase);
}
