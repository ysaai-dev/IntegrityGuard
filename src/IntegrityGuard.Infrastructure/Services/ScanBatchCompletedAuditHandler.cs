using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class ScanBatchCompletedAuditHandler(IAuditService auditService) : IScanBatchCompletedHandler
{
    public Task HandleAsync(ScanBatchCompletedSummary summary, CancellationToken cancellationToken = default)
    {
        var message =
            $"Scheduled scan batch {summary.Status}: {summary.TargetsScanned}/{summary.TargetsEligible} folder(s) scanned, " +
            $"{summary.TotalIntegrityChanges} integrity change(s), {summary.TargetsFailed} failure(s).";

        var details = JsonSerializer.Serialize(new
        {
            summary.BatchId,
            summary.StartedUtc,
            summary.CompletedUtc,
            summary.Status,
            summary.TargetsEligible,
            summary.TargetsScanned,
            summary.TargetsFailed,
            summary.TotalIntegrityChanges,
            targets = summary.TargetResults.Select(r => new
            {
                r.MonitoredTargetId,
                r.TargetName,
                r.Succeeded,
                r.ScanId,
                r.IntegrityChangeCount,
                r.ErrorMessage
            })
        });

        return auditService.RecordAsync(
            AuditEventType.ScheduledScanBatchCompleted,
            entityType: "ScanBatch",
            entityId: summary.BatchId,
            message,
            details,
            cancellationToken);
    }
}
