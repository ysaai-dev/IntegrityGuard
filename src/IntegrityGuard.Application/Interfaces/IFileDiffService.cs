using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface IFileDiffService
{
    Task<FileDiffResult> GetDiffAsync(Guid fileChangeId, CancellationToken cancellationToken = default);

    Task<FileDiffResult> GetComparisonDiffAsync(
        Guid monitoredTargetId,
        Guid baselineId,
        IntegrityComparisonEntry entry,
        CancellationToken cancellationToken = default);
}
