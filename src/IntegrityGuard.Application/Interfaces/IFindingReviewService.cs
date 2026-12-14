using IntegrityGuard.Application.Models;
namespace IntegrityGuard.Application.Interfaces;
public interface IFindingReviewService
{
    Task SetDecisionAsync(Guid findingId, FindingReviewStatus status, string reason, DateOnly? reviewDate = null, CancellationToken cancellationToken = default);
    Task MarkFalsePositivesAsync(IReadOnlyList<Guid> findingIds, string reason, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<Guid, FindingReviewEvaluation>> EvaluateAsync(IReadOnlyList<VulnerabilityFindingListItem> findings, CancellationToken cancellationToken = default);
    Task<BaselineSecurityReviewSummary> GetBaselineSummaryAsync(Guid targetId, Guid? scanId = null, CancellationToken cancellationToken = default);
}
