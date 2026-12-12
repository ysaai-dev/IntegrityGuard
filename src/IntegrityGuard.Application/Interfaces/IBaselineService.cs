using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;

namespace IntegrityGuard.Application.Interfaces;

public interface IBaselineService
{
    Task<Baseline> CreateBaselineAsync(
        Guid monitoredTargetId,
        string description,
        IProgress<FileScanProgress>? progress = null,
        CancellationToken cancellationToken = default,
        bool? storeFileCopies = null,
        Guid? reviewedScanId = null);

    Task<IReadOnlyList<Baseline>> GetBaselinesAsync(Guid monitoredTargetId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BaselineListItem>> GetAllBaselinesAsync(CancellationToken cancellationToken = default);
    Task SetActiveBaselineAsync(Guid baselineId, CancellationToken cancellationToken = default);
    Task<Baseline?> GetActiveBaselineAsync(Guid monitoredTargetId, CancellationToken cancellationToken = default);
    Task DeleteBaselineAsync(Guid baselineId, CancellationToken cancellationToken = default);
}
