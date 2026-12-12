namespace IntegrityGuard.Application.Models;

public static class ScanFindingsTiming
{
    public static DateTime GetFindingsAsOfUtc(DateTime startedUtc, DateTime? completedUtc, DateTime? lastSecurityScanUtc) =>
        lastSecurityScanUtc ?? completedUtc ?? startedUtc;
}
