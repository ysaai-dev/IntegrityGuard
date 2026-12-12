using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class DashboardService(IntegrityGuardDbContext dbContext) : IDashboardService
{
    public async Task<DashboardSummary> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var targets = await dbContext.MonitoredTargets.AsNoTracking().ToListAsync(cancellationToken);
        var activeBaselineTargets = (await dbContext.Baselines.Where(b => b.IsActive)
            .Select(b => b.MonitoredTargetId).ToListAsync(cancellationToken)).ToHashSet();
        var targetCount = targets.Count;

        var completedScans = await dbContext.Scans
            .Include(s => s.MonitoredTarget)
            .Where(s => s.Status == ScanStatus.Completed)
            .OrderByDescending(s => s.CompletedUtc)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var latestScanByTarget = completedScans
            .Where(s => s.TriggerSource != ScanTriggerSource.ManualSecurity && s.ErrorCount == 0)
            .GroupBy(s => s.MonitoredTargetId)
            .Select(g => g.First())
            .ToList();

        var latestScanIds = latestScanByTarget.Select(s => s.Id).ToList();

        static int CountChanges(Domain.Entities.Scan scan)
            => scan.AddedCount + scan.ModifiedCount + scan.DeletedCount + scan.RenamedCount + scan.PermissionChangedCount;

        var changedCount = latestScanByTarget.Sum(CountChanges);
        var lastScanUtc = latestScanByTarget.Count == 0
            ? (DateTime?)null
            : latestScanByTarget.Max(s => s.CompletedUtc);

        var latestSecurityIds = completedScans.GroupBy(s => s.MonitoredTargetId).Select(g => g.First().Id).ToList();
        var historicalFindings=await dbContext.VulnerabilityFindings.AsNoTracking()
            .Where(f=>f.Scanner.Trim().ToLower()!=IntegrityGuard.Application.Security.FindingEvidenceOrigin.RemovedSampleScannerName.ToLower())
            .Select(f=>new VulnerabilityFindingListItem{Id=f.Id,ScanId=f.ScanId,TargetName=f.Scan!.MonitoredTarget!.Name,
                TargetRootPath=f.Scan.MonitoredTarget.RootPath,Scanner=f.Scanner,RuleId=f.RuleId,Title=f.Title,
                Description="",RelativePath=f.RelativePath,Severity=f.Severity}).ToListAsync(cancellationToken);
        var findings=await CurrentSecurityFindings.ReadAsync(dbContext,historicalFindings,cancellationToken,latestSecurityIds);
        var criticalCount = findings.Count(f => f.Severity == Severity.Critical);
        var highCount = findings.Count(f => f.Severity == Severity.High);

        var scanByTarget = latestScanByTarget.ToDictionary(s => s.MonitoredTargetId);
        var attempts = await dbContext.Scans.AsNoTracking().OrderByDescending(s => s.StartedUtc).ToListAsync(cancellationToken);
        var latestAttempts = attempts.GroupBy(s => s.MonitoredTargetId).ToDictionary(g => g.Key, g => g.First());
        var coverage = await ScanSecurityCoverageStore.ReadAsync(dbContext, cancellationToken);
        var targetSummaries = targets
            .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .Select(target =>
            {
                scanByTarget.TryGetValue(target.Id, out var scan);
                latestAttempts.TryGetValue(target.Id, out var attempt);
                var scanFindings = findings.Where(f => f.TargetRootPath == target.RootPath).ToList();
                return new DashboardTargetSummary
                {
                    MonitoredTargetId = target.Id,
                    TargetName = target.Name,
                    RootPath = target.RootPath,
                    IsEnabled = target.IsEnabled,
                    HasActiveBaseline = activeBaselineTargets.Contains(target.Id),
                    LatestAttemptDisplay = attempt is null ? "No scan attempts"
                        : $"Latest attempt: {(attempt.Status == ScanStatus.Completed && attempt.ErrorCount > 0 ? "Partial results" : attempt.Status.ToString())}"
                            + (attempt.ErrorCount > 0 ? $" ({attempt.ErrorCount} file error(s))" : "")
                            + $". {(coverage.GetValueOrDefault(attempt.Id) ?? new()).Summary}",
                    LastScanUtc = scan?.CompletedUtc,
                    ChangedFileCount = scan is null ? 0 : CountChanges(scan),
                    CriticalFindingCount = scanFindings.Count(f => f.Severity == Severity.Critical),
                    HighFindingCount = scanFindings.Count(f => f.Severity == Severity.High)
                };
            })
            .ToList();

        List<RecentActivityItem> recentChanges;
        if (latestScanIds.Count == 0)
        {
            recentChanges = [];
        }
        else
        {
            var scanLookup = latestScanByTarget.ToDictionary(s => s.Id);
            var fileChanges = await dbContext.FileChanges
                .Where(c => latestScanIds.Contains(c.ScanId) && c.ChangeType != FileChangeType.Unchanged)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            recentChanges = fileChanges
                .Select(c =>
                {
                    var scan = scanLookup[c.ScanId];
                    return new RecentActivityItem
                    {
                        TargetName = scan.MonitoredTarget!.Name,
                        FilePath = c.RelativePath,
                        ChangeType = c.ChangeType,
                        TimestampUtc = scan.CompletedUtc ?? scan.StartedUtc
                    };
                })
                .OrderByDescending(x => x.TimestampUtc)
                .ThenBy(x => x.TargetName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.FilePath, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        var activeBaselineUtc = await dbContext.Baselines
            .Where(b => b.IsActive)
            .OrderByDescending(b => b.CreatedUtc)
            .Select(b => (DateTime?)b.CreatedUtc)
            .FirstOrDefaultAsync(cancellationToken);

        return new DashboardSummary
        {
            MonitoredFolderCount = targetCount,
            LastScanUtc = lastScanUtc,
            ChangedFileCount = changedCount,
            CriticalFindingCount = criticalCount,
            HighFindingCount = highCount,
            ActiveBaselineUtc = activeBaselineUtc,
            TargetSummaries = targetSummaries,
            RecentActivity = recentChanges
        };
    }
}
