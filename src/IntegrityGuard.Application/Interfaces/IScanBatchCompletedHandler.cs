using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

/// <summary>
/// Called after a scheduled (or agent) scan batch finishes. Phase 17 email notifications register here.
/// </summary>
public interface IScanBatchCompletedHandler
{
    Task HandleAsync(ScanBatchCompletedSummary summary, CancellationToken cancellationToken = default);
}
