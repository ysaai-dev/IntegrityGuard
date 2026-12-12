using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface IFindingRemediationService
{
    Task<FindingRemediationPlan> GetPlanAsync(Guid findingId, CancellationToken cancellationToken = default);

    Task<FindingRemediationResult> ApplyAsync(Guid findingId, CancellationToken cancellationToken = default);
}
