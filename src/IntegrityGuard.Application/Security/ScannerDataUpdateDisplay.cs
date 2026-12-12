namespace IntegrityGuard.Application.Security;

public static class ScannerDataUpdateDisplay
{
    public static string FormatLastVulnerabilityDataRefresh(DateTime? lastSuccessfulUpdateUtc) =>
        lastSuccessfulUpdateUtc is null
            ? "No completed refresh recorded on this PC yet."
            : $"Last successful refresh: {lastSuccessfulUpdateUtc.Value.ToLocalTime():g} (your local time).";

    public static string FormatSuccessDialogMessage(DateTime completedUtc, TimeSpan? elapsed = null)
    {
        var local = completedUtc.ToLocalTime();
        var elapsedPart = elapsed is { TotalSeconds: >= 30 }
            ? $"\n\nElapsed: {elapsed.Value.TotalMinutes:F0} minutes."
            : string.Empty;
        return $"Dependency-Check finished downloading/updating NVD data.\n\nCompleted: {local:f} (local).{elapsedPart}";
    }
}
