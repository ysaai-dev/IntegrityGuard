using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;

namespace IntegrityGuard.Application.Interfaces;

public interface IRemediationRecommendationService
{
    RemediationRecommendation Evaluate(RemediationRecommendationRequest request);

    void ApplyToEntity(VulnerabilityFinding entity, RemediationRecommendation recommendation);

    Task<int> EnrichFindingsForScanAsync(Guid scanId, CancellationToken cancellationToken = default);
}
