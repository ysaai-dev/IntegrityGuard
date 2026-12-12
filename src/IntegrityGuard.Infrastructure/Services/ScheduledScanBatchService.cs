using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Security;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class ScheduledScanBatchService(
    IMonitoredTargetService monitoredTargetService,
    IBaselineService baselineService,
    IIntegrityScanService integrityScanService,
    ISecurityScannerDiscoveryService scannerDiscoveryService,
    ITrivyDatabaseUpdateService trivyDatabaseUpdateService,
    IDependencyCheckDatabaseUpdateService dependencyCheckDatabaseUpdateService,
    ISecurityUserSettingsStore securityUserSettingsStore,
    IEnumerable<IScanBatchCompletedHandler> batchCompletedHandlers,
    IOptions<IntegrityGuardOptions> appOptions,
    IOptionsMonitor<AgentScheduleOptions> scheduleOptions,
    ILogger<ScheduledScanBatchService> logger, ITargetScannerSettingsStore targetScanners) : IScheduledScanBatchService
{
    private readonly IntegrityGuardOptions _appOptions = appOptions.Value;
    private readonly AgentScheduleOptions _scheduleOptions = scheduleOptions.CurrentValue;

    public async Task<ScanBatchCompletedSummary> RunScheduledBatchAsync(CancellationToken cancellationToken = default)
    {
        var batchId = Guid.NewGuid();
        var startedUtc = DateTime.UtcNow;
        var results = new List<ScanBatchTargetResult>();


        var targets = await monitoredTargetService.GetAllAsync(cancellationToken);
        var eligible = new List<MonitoredTarget>();

        foreach (var target in targets.Where(t => t is { IsEnabled: true, IncludeInScheduledScans: true }))
        {
            var baseline = await baselineService.GetActiveBaselineAsync(target.Id, cancellationToken);
            if (baseline is not null)
            {
                eligible.Add(target);
            }
        }

        logger.LogInformation(
            "Scheduled scan batch {BatchId} starting — {EligibleCount} eligible folder(s).",
            batchId,
            eligible.Count);

        if (_scheduleOptions.UpdateTrivyDatabaseBeforeBatch
            && _scheduleOptions.RunSecurityScanners
            && _appOptions.EnableSecurityScans
            && _appOptions.EnableTrivyScanner)
        {
            var trivyUpdate = await trivyDatabaseUpdateService.UpdateDatabaseIfDueAsync(cancellationToken);
            logger.LogInformation(
                "Scheduled batch {BatchId}: Trivy db update — {Outcome}: {Message}",
                batchId,
                trivyUpdate.Outcome,
                trivyUpdate.Message ?? "(no message)");
        }

        if (_scheduleOptions.UpdateDependencyCheckDatabaseBeforeBatch
            && _scheduleOptions.RunSecurityScanners
            && _appOptions.EnableSecurityScans
            && DependencyCheckEnablement.IsEnabledForScans(_appOptions, securityUserSettingsStore))
        {
            var dcUpdate = await dependencyCheckDatabaseUpdateService.UpdateDatabaseIfDueAsync(cancellationToken);
            logger.LogInformation(
                "Scheduled batch {BatchId}: Dependency-Check data update — {Outcome}: {Message}",
                batchId,
                dcUpdate.Outcome,
                dcUpdate.Message ?? "(no message)");
        }

        foreach (var target in eligible)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var scanOptions = await BuildScanOptionsAsync(target.Id, cancellationToken);
                var scan = await integrityScanService.RunScanAsync(
                    target.Id,
                    progress: null,
                    scanOptions,
                    securityScanProgress: null,
                    cancellationToken);

                var changeCount = scan.AddedCount + scan.ModifiedCount + scan.DeletedCount
                    + scan.RenamedCount + scan.PermissionChangedCount;

                results.Add(new ScanBatchTargetResult
                {
                    MonitoredTargetId = target.Id,
                    TargetName = target.Name,
                    Succeeded = scan.Status == ScanStatus.Completed,
                    ScanId = scan.Id,
                    IntegrityChangeCount = changeCount,
                    ErrorMessage = scan.Status == ScanStatus.Completed ? null : "Scan did not complete successfully."
                });

                logger.LogInformation(
                    "Scheduled batch {BatchId}: '{TargetName}' — {ChangeCount} change(s), status {Status}.",
                    batchId,
                    target.Name,
                    changeCount,
                    scan.Status);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Scheduled batch {BatchId}: scan failed for '{TargetName}'.", batchId, target.Name);
                results.Add(new ScanBatchTargetResult
                {
                    MonitoredTargetId = target.Id,
                    TargetName = target.Name,
                    Succeeded = false,
                    IntegrityChangeCount = 0,
                    ErrorMessage = ex.Message
                });
            }
        }

        var completedUtc = DateTime.UtcNow;
        var scanned = results.Count(r => r.Succeeded);
        var failed = results.Count(r => !r.Succeeded);
        var totalChanges = results.Sum(r => r.IntegrityChangeCount);

        var status = eligible.Count == 0
            ? ScanBatchOverallStatus.NoEligibleTargets
            : failed == 0
                ? ScanBatchOverallStatus.Success
                : scanned == 0
                    ? ScanBatchOverallStatus.AllFailed
                    : ScanBatchOverallStatus.PartialFailure;

        var summary = new ScanBatchCompletedSummary
        {
            BatchId = batchId,
            StartedUtc = startedUtc,
            CompletedUtc = completedUtc,
            TargetsEligible = eligible.Count,
            TargetsScanned = scanned,
            TargetsFailed = failed,
            TotalIntegrityChanges = totalChanges,
            Status = status,
            TargetResults = results
        };

        foreach (var handler in batchCompletedHandlers)
        {
            await handler.HandleAsync(summary, cancellationToken);
        }

        return summary;
    }

    private async Task<IntegrityScanOptions> BuildScanOptionsAsync(Guid targetId, CancellationToken cancellationToken)
    {
        IReadOnlyList<string>? scannerNames = null;
        if (_scheduleOptions.RunSecurityScanners && _appOptions.EnableSecurityScans)
        {
            var statuses = await scannerDiscoveryService.GetScannerStatusesAsync(cancellationToken);
            var selected = targetScanners.Get(targetId);
            var names = statuses
                .Where(s => selected.Contains(s.Name, StringComparer.OrdinalIgnoreCase) && s.IsInstalled && SecurityScannerVisibility.CanSelectForRerun(s, _appOptions, securityUserSettingsStore))
                .Select(s => s.Name)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();

            scannerNames = names.Count == 0 ? null : names;
        }

        return new IntegrityScanOptions
        {
            SecurityScannerNamesToRun = scannerNames,
            TriggerSource = ScanTriggerSource.ScheduledAgent
        };
    }
}


