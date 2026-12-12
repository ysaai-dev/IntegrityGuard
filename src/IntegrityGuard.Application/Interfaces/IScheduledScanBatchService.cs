using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface IScheduledScanBatchService
{
    Task<ScanBatchCompletedSummary> RunScheduledBatchAsync(CancellationToken cancellationToken = default);
}
