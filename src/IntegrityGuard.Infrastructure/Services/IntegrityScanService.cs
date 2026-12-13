using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Services;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class IntegrityScanService(
    IntegrityGuardDbContext dbContext,
    IFileSystemScanner fileSystemScanner,
    IPathSafetyService pathSafetyService,
    IOperationService operationService,
    IAuditService auditService,
    ISecurityScanOrchestrator securityScanOrchestrator,
    ILogger<IntegrityScanService> logger,
    ILicenseWorkGate? licenseWork = null,
    IExclusionService? exclusionService = null) : IIntegrityScanService
{
    private readonly IExclusionService _exclusionService = exclusionService ?? new ExclusionService();
    public async Task SetChangesReviewedAsync(IReadOnlyList<Guid> changeIds, bool expected, CancellationToken cancellationToken = default)
    {
        var ids = changeIds.Distinct().ToList();
        if (ids.Count == 0 || ids.Count > 1000) throw new ArgumentException("Select between 1 and 1,000 changes.");
        var changes = await dbContext.FileChanges.Where(c => ids.Contains(c.Id)).ToListAsync(cancellationToken);
        if (changes.Count != ids.Count) throw new InvalidOperationException("Some changes no longer exist. Refresh the results.");
        foreach (var change in changes) change.IsReviewed = expected;
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditService.RecordAsync(AuditEventType.SettingsChanged, nameof(FileChange), null,
            $"{Environment.UserName} marked {changes.Count} integrity change(s) as {(expected ? "expected" : "needs review")}. Baseline unchanged.",
            System.Text.Json.JsonSerializer.Serialize(new { changeIds = ids, expected, reviewedUtc = DateTime.UtcNow }), cancellationToken);
    }
    public async Task<Scan> RunScanAsync(
        Guid monitoredTargetId,
        IProgress<FileScanProgress>? progress = null,
        IntegrityScanOptions? options = null,
        IProgress<SecurityScanProgressReport>? securityScanProgress = null,
        CancellationToken cancellationToken = default)
    {
        licenseWork?.ThrowIfNewWorkBlocked();
        var target = await dbContext.MonitoredTargets
            .Include(t => t.ExclusionPatterns)
            .FirstOrDefaultAsync(t => t.Id == monitoredTargetId, cancellationToken)
            ?? throw new KeyNotFoundException($"Monitored target {monitoredTargetId} was not found.");

        if (!target.IsEnabled)
        {
            throw new InvalidOperationException(
                $"Monitored folder '{target.Name}' is disabled. Enable it before running a scan.");
        }

        var baseline = await dbContext.Baselines
            .Include(b => b.Files)
            .FirstOrDefaultAsync(b => b.MonitoredTargetId == monitoredTargetId && b.IsActive, cancellationToken)
            ?? throw new InvalidOperationException(
                $"No active baseline exists for '{target.Name}'. Create and activate a baseline before scanning.");

        var operation = await operationService.StartOperationAsync(
            OperationType.IntegrityScan,
            monitoredTargetId,
            cancellationToken);

        var scanId = Guid.NewGuid();
        var scan = new Scan
        {
            Id = scanId,
            MonitoredTargetId = target.Id,
            BaselineId = baseline.Id,
            StartedUtc = DateTime.UtcNow,
            TriggerSource = options?.TriggerSource ?? ScanTriggerSource.Manual,
            Status = ScanStatus.Running
        };

        dbContext.Scans.Add(scan);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            AuditEventType.ScanStarted,
            nameof(Scan),
            scanId,
            $"Started integrity scan for '{target.Name}'.",
            System.Text.Json.JsonSerializer.Serialize(new
            {
                scanId,
                targetId = target.Id,
                targetName = target.Name,
                JobName = options?.AgentJobName,
                rootPath = target.RootPath
            }),
            cancellationToken);

        var exclusionPatterns = target.ExclusionPatterns
            .Where(p => p.IsEnabled)
            .Select(p => p.Pattern)
            .ToList();

        var currentFiles = new Dictionary<string, FileMetadataSnapshot>(StringComparer.OrdinalIgnoreCase);
        var scanErrors = new List<ScanError>();
        var errorCount = 0;

        try
        {
            await foreach (var scanResult in fileSystemScanner.ScanDirectoryAsync(
                target.RootPath,
                exclusionPatterns,
                progress,
                cancellationToken))
            {
                if (scanResult.Error is not null || scanResult.Metadata is null)
                {
                    var error = scanResult.Error ?? new FileScanError { RelativePath = string.Empty,
                        ErrorCode = "MissingMetadata", Message = "A file result did not contain metadata; the integrity scan is incomplete." };
                    errorCount++;
                    scanErrors.Add(new ScanError
                    {
                        Id = Guid.NewGuid(),
                        ScanId = scanId,
                        RelativePath = error.RelativePath,
                        ErrorCode = error.ErrorCode,
                        Message = error.Message
                    });

                    logger.LogWarning(
                        "Integrity scan error for {Path}: {Code} - {Message}",
                        error.RelativePath,
                        error.ErrorCode,
                        error.Message);
                    continue;
                }

                var metadata = scanResult.Metadata!;
                currentFiles[metadata.RelativePath] = metadata;
            }

            var baselineByPath = baseline.Files
                .Where(f => !_exclusionService.IsExcluded(f.RelativePath, exclusionPatterns))
                .ToDictionary(f => f.RelativePath, StringComparer.OrdinalIgnoreCase);
            // Enumeration errors can cover a file or an entire subtree. Missing entries then
            // provide no evidence of deletion/rename; compare only paths actually observed.
            var comparableBaseline = errorCount == 0 ? baselineByPath : baselineByPath
                .Where(p => currentFiles.ContainsKey(p.Key)).ToDictionary(p => p.Key, p => p.Value, StringComparer.OrdinalIgnoreCase);
            var comparison = FileIntegrityComparer.Compare(comparableBaseline, currentFiles);

            var fileChanges = comparison.Entries
                .Where(e => e.ChangeType != FileChangeType.Unchanged)
                .Select(e => new FileChange
                {
                    Id = Guid.NewGuid(),
                    ScanId = scanId,
                    RelativePath = e.RelativePath,
                    PreviousRelativePath = e.PreviousRelativePath,
                    ChangeType = e.ChangeType,
                    BaselineHash = e.BaselineHash,
                    CurrentHash = e.CurrentHash,
                    BaselineSize = e.BaselineSize,
                    CurrentSize = e.CurrentSize,
                    BaselineModifiedUtc = e.BaselineModifiedUtc,
                    CurrentModifiedUtc = e.CurrentModifiedUtc
                })
                .ToList();

            foreach (var fileChange in fileChanges)
            {
                fileChange.DiffText = FileDiffSnapshotBuilder.TryBuildSnapshot(
                    fileChange,
                    baseline,
                    target,
                    pathSafetyService);
            }

            scan.AddedCount = comparison.AddedCount;
            scan.ModifiedCount = comparison.ModifiedCount;
            scan.DeletedCount = comparison.DeletedCount;
            scan.RenamedCount = comparison.RenamedCount;
            scan.PermissionChangedCount = comparison.PermissionChangedCount;
            scan.UnchangedCount = comparison.UnchangedCount;
            scan.ErrorCount = errorCount;
            scan.CompletedUtc = DateTime.UtcNow;
            scan.Status = ScanStatus.Completed;

            target.LastScanUtc = scan.CompletedUtc;

            dbContext.FileChanges.AddRange(fileChanges);
            dbContext.ScanErrors.AddRange(scanErrors);
            if (errorCount == 0)
                dbContext.ApplicationSettings.Add(new ApplicationSetting { Key = ScanSnapshotFingerprint.Key(scanId), Value = ScanSnapshotFingerprint.Compute(currentFiles.Values), UpdatedUtc = DateTime.UtcNow });
            await dbContext.SaveChangesAsync(cancellationToken);

            var securityScanners = options?.SecurityScannerNamesToRun;
            await ScanSecurityCoverageStore.SaveAsync(dbContext, scanId,
                new() { State = securityScanners is { Count: > 0 } ? "Running" : "NotRequested" }, cancellationToken);
            if (securityScanners is { Count: > 0 })
            {
                try
                {
                    var outcomes = await securityScanOrchestrator.RunForScanAsync(
                        scanId,
                        target.RootPath,
                        securityScanners,
                        securityScanProgress,
                        cancellationToken,
                        origin: options?.TriggerSource == ScanTriggerSource.ScheduledAgent ? ScannerRunOrigin.Agent : ScannerRunOrigin.ManualScan);
                    await ScanSecurityCoverageStore.SaveAsync(dbContext, scanId,
                        new() { State = "Recorded", Scanners = outcomes }, cancellationToken);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    await ScanSecurityCoverageStore.SaveAsync(dbContext, scanId, new() { State = "Failed",
                        Scanners = [new() { ScannerName = "Security scan", Ran = true, Message = ex.Message }] }, CancellationToken.None);
                    logger.LogWarning(
                        ex,
                        "Security scan orchestration failed for scan {ScanId}; integrity results were saved.",
                        scanId);
                }
            }

            await dbContext.Entry(scan).ReloadAsync(cancellationToken);

            await operationService.CompleteOperationAsync(
                operation.Id,
                OperationStatus.Completed,
                cancellationToken: cancellationToken);

            await auditService.RecordAsync(
                AuditEventType.ScanCompleted,
                nameof(Scan),
                scanId,
                $"Completed integrity scan for '{target.Name}': +{scan.AddedCount} ~{scan.ModifiedCount} -{scan.DeletedCount} rename {scan.RenamedCount} perm {scan.PermissionChangedCount}.",
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    scanId,
                    targetId = target.Id,
                    targetName = target.Name,
                    scan.AddedCount,
                    scan.ModifiedCount,
                    scan.DeletedCount,
                    scan.RenamedCount,
                    scan.PermissionChangedCount,
                    scan.UnchangedCount,
                    scan.ErrorCount
                }),
                cancellationToken);

            return scan;
        }
        catch (OperationCanceledException)
        {
            scan.Status = ScanStatus.Cancelled;
            scan.CompletedUtc = DateTime.UtcNow;
            scan.ErrorCount = errorCount;
            await dbContext.SaveChangesAsync(CancellationToken.None);
            await operationService.CompleteOperationAsync(operation.Id, OperationStatus.Cancelled, cancellationToken: CancellationToken.None);
            throw;
        }
        catch (Exception ex)
        {
            scan.Status = ScanStatus.Failed;
            dbContext.ScanErrors.Add(new ScanError { Id = Guid.NewGuid(), ScanId = scanId,
                RelativePath = string.Empty, ErrorCode = "ScanFailed", Message = ex.Message });
            scan.CompletedUtc = DateTime.UtcNow;
            scan.ErrorCount = errorCount + 1;
            await dbContext.SaveChangesAsync(cancellationToken);
            await operationService.CompleteOperationAsync(operation.Id, OperationStatus.Failed, ex.Message, cancellationToken);
            await auditService.RecordAsync(
                AuditEventType.ScanFailed,
                nameof(Scan),
                scanId,
                ex.Message,
                cancellationToken: cancellationToken);
            throw;
        }
    }

    public async Task<IReadOnlyList<ScanListItem>> GetScansAsync(CancellationToken cancellationToken = default)
    {
        var scans = await dbContext.Scans
            .Where(s => s.TriggerSource != ScanTriggerSource.ManualSecurity)
            .Include(s => s.MonitoredTarget)
            .OrderByDescending(s => s.StartedUtc)
            .Select(s => new ScanListItem
            {
                Id = s.Id,
                MonitoredTargetId = s.MonitoredTargetId,
                BaselineId = s.BaselineId,
                TargetName = s.MonitoredTarget!.Name,
                StartedUtc = s.StartedUtc,
                CompletedUtc = s.CompletedUtc,
                Status = s.Status,
                AddedCount = s.AddedCount,
                ModifiedCount = s.ModifiedCount,
                DeletedCount = s.DeletedCount,
                RenamedCount = s.RenamedCount,
                PermissionChangedCount = s.PermissionChangedCount,
                UnchangedCount = s.UnchangedCount,
                ErrorCount = s.ErrorCount,
                TriggerSource = s.TriggerSource
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var coverage = await ScanSecurityCoverageStore.ReadAsync(dbContext, cancellationToken);
        var errors = await dbContext.ScanErrors.AsNoTracking().OrderBy(e => e.RelativePath).ToListAsync(cancellationToken);
        foreach (var scan in scans)
        {
            scan.SecurityCoverage = coverage.GetValueOrDefault(scan.Id) ?? new();
            scan.IntegrityDetails = string.Join(Environment.NewLine, errors.Where(e => e.ScanId == scan.Id)
                .Take(10).Select(e => $"{e.RelativePath}: {e.Message}"));
        }
        return scans;
    }

    public async Task<IReadOnlyList<FileChangeListItem>> GetFileChangesAsync(
        Guid scanId,
        FileChangeType? changeType = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.FileChanges
            .Where(c => c.ScanId == scanId)
            .AsNoTracking();

        if (changeType.HasValue)
        {
            query = query.Where(c => c.ChangeType == changeType.Value);
        }

        return await query
            .OrderBy(c => c.RelativePath)
            .Select(c => new FileChangeListItem
            {
                Id = c.Id,
                IsReviewed = c.IsReviewed,
                ChangeType = c.ChangeType,
                RelativePath = c.RelativePath,
                PreviousRelativePath = c.PreviousRelativePath,
                BaselineHash = c.BaselineHash,
                CurrentHash = c.CurrentHash,
                BaselineSize = c.BaselineSize,
                CurrentSize = c.CurrentSize
            })
            .ToListAsync(cancellationToken);
    }
}
