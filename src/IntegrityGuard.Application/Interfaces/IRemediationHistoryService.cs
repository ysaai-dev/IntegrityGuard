using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Interfaces;

public interface IRemediationHistoryService
{
    Task<IReadOnlySet<Guid>> GetBaselineReviewTargetIdsAsync(CancellationToken cancellationToken = default);
    Task RecordAsync(FindingRemediationHistoryEntry entry, CancellationToken cancellationToken = default);
    Task RecordRecheckAsync(Guid entryId, FixRecheckOutcome outcome, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<Guid, string>> GetFindingActionSummariesAsync(IReadOnlyList<Guid> findingIds, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RemediationHistoryListItem>> GetRecentAsync(
        int limit = 100,
        CancellationToken cancellationToken = default);
}
