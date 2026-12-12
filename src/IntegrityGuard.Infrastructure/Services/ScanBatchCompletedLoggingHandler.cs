using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using Microsoft.Extensions.Logging;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class ScanBatchCompletedLoggingHandler(ILogger<ScanBatchCompletedLoggingHandler> logger)
    : IScanBatchCompletedHandler
{
    public Task HandleAsync(ScanBatchCompletedSummary summary, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Scan batch {BatchId} completed with status {Status}. Scanned {Scanned}/{Eligible}, failures {Failed}, changes {Changes}.",
            summary.BatchId,
            summary.Status,
            summary.TargetsScanned,
            summary.TargetsEligible,
            summary.TargetsFailed,
            summary.TotalIntegrityChanges);

        return Task.CompletedTask;
    }
}
