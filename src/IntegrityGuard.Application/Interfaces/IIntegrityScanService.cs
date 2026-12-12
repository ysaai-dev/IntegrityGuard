using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Interfaces;

public interface IIntegrityScanService
{
    Task SetChangesReviewedAsync(IReadOnlyList<Guid> changeIds, bool expected, CancellationToken cancellationToken = default);
    Task<Scan> RunScanAsync(
        Guid monitoredTargetId,
        IProgress<FileScanProgress>? progress = null,
        IntegrityScanOptions? options = null,
        IProgress<SecurityScanProgressReport>? securityScanProgress = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ScanListItem>> GetScansAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FileChangeListItem>> GetFileChangesAsync(
        Guid scanId,
        FileChangeType? changeType = null,
        CancellationToken cancellationToken = default);
}
