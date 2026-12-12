using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;

namespace IntegrityGuard.Application.Interfaces;

public interface IRestoreService
{
    Task<IReadOnlyList<RestorableFileItem>> GetRestorableFilesAsync(
        Guid monitoredTargetId,
        Guid baselineId,
        CancellationToken cancellationToken = default);

    Task<RestoreFolderComparisonResult> CompareFolderToBaselineAsync(
        Guid monitoredTargetId,
        Guid baselineId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RestoreHistoryItem>> GetRestoreHistoryAsync(
        Guid? monitoredTargetId = null,
        CancellationToken cancellationToken = default);

    Task<RestoreHistoryDetail?> GetRestoreHistoryDetailAsync(
        Guid restoreOperationId,
        CancellationToken cancellationToken = default);

    Task<RestoreOperation> RestoreFilesAsync(
        RestoreRequest request,
        CancellationToken cancellationToken = default);

    Task<ScanChangeRestorePreview> GetScanChangeRestorePreviewAsync(
        Guid scanId,
        CancellationToken cancellationToken = default);

    Task<ScanChangeRestorePreview> GetFileChangeRestorePreviewAsync(
        Guid fileChangeId,
        CancellationToken cancellationToken = default);

    Task<RestoreOperation> RestoreScanChangesAsync(
        Guid scanId,
        CancellationToken cancellationToken = default);

    Task<RestoreOperation> RestoreFileChangeAsync(
        Guid fileChangeId,
        CancellationToken cancellationToken = default);

    /// <summary>Moves one file of the scanned folder into the restore backups ("quarantined") and records it in restore history.</summary>
    Task<RestoreOperation> QuarantineFileAsync(
        Guid scanId,
        string relativePath,
        string reason,
        CancellationToken cancellationToken = default);
}
