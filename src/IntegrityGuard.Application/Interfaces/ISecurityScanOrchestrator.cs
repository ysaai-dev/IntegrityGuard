using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface ISecurityScanOrchestrator
{
    Task<IReadOnlyList<ScannerRunSummary>> RunForScanAsync(
        Guid scanId,
        string targetRootPath,
        IProgress<SecurityScanProgressReport>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// When <paramref name="scannerNamesToRun"/> is null or empty, runs all registered scanners and replaces all findings for the scan.
    /// When set, runs only those scanners and replaces findings only from those scanners (others are kept).
    /// </summary>
    Task<IReadOnlyList<ScannerRunSummary>> RunForScanAsync(
        Guid scanId,
        string targetRootPath,
        IReadOnlyList<string>? scannerNamesToRun,
        IProgress<SecurityScanProgressReport>? progress = null,
        CancellationToken cancellationToken = default,
        ScannerRunOrigin origin = ScannerRunOrigin.ManualRerun);
}
