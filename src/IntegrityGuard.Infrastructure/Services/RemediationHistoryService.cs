using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class RemediationHistoryService(IntegrityGuardDbContext dbContext) : IRemediationHistoryService
{
    public async Task<IReadOnlySet<Guid>> GetBaselineReviewTargetIdsAsync(CancellationToken cancellationToken = default)
    {
        var fixes = await (from entry in dbContext.FindingRemediationHistory.AsNoTracking()
            join scan in dbContext.Scans.AsNoTracking() on entry.ScanId equals scan.Id
            join baseline in dbContext.Baselines.AsNoTracking() on scan.MonitoredTargetId equals baseline.MonitoredTargetId
            where entry.Scanner.Trim().ToLower()!=IntegrityGuard.Application.Security.FindingEvidenceOrigin.RemovedSampleScannerName.ToLower() && entry.Success && baseline.IsActive && entry.AppliedUtc > baseline.CreatedUtc
            select new { scan.MonitoredTargetId, BaselineId = baseline.Id, entry.AppliedUtc }).ToListAsync(cancellationToken);
        var ids = fixes.Select(f => f.MonitoredTargetId).Distinct().ToList();
        if (ids.Count == 0) return new HashSet<Guid>();
        var scans = await dbContext.Scans.AsNoTracking()
            .Where(s => ids.Contains(s.MonitoredTargetId) && s.Status == IntegrityGuard.Domain.Enums.ScanStatus.Completed)
            .ToListAsync(cancellationToken);
        return fixes.GroupBy(f => f.MonitoredTargetId).Where(group =>
        {
            var latestFix = group.OrderByDescending(f => f.AppliedUtc).First();
            var latestScan = scans.Where(s => s.MonitoredTargetId == group.Key && s.BaselineId == latestFix.BaselineId && s.StartedUtc > latestFix.AppliedUtc)
                .OrderByDescending(s => s.StartedUtc).FirstOrDefault();
            // Restored files matching the baseline do not need a replacement.
            return latestScan is null || latestScan.ErrorCount > 0 || latestScan.AddedCount + latestScan.ModifiedCount + latestScan.DeletedCount + latestScan.RenamedCount + latestScan.PermissionChangedCount > 0;
        }).Select(g => g.Key).ToHashSet();
    }
    public async Task RecordAsync(FindingRemediationHistoryEntry entry, CancellationToken cancellationToken = default)
    {
        dbContext.FindingRemediationHistory.Add(entry);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task RecordRecheckAsync(Guid entryId, FixRecheckOutcome outcome, CancellationToken cancellationToken = default) =>
        dbContext.FindingRemediationHistory.Where(entry => entry.Id == entryId && entry.Success)
            .ExecuteUpdateAsync(update => update.SetProperty(entry => entry.RecheckOutcome, _ => outcome), cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, string>> GetFindingActionSummariesAsync(
        IReadOnlyList<Guid> findingIds, CancellationToken cancellationToken = default)
    {
        var actions = await dbContext.FindingRemediationHistory.AsNoTracking()
            .Where(entry => entry.FindingId.HasValue && findingIds.Contains(entry.FindingId.Value))
            .OrderByDescending(entry => entry.AppliedUtc).ThenBy(entry => entry.Id)
            .Select(entry => new { entry.FindingId, entry.AppliedUtc, entry.RemediationKind, entry.Success, entry.Message, entry.RecheckOutcome })
            .ToListAsync(cancellationToken);
        return actions.GroupBy(entry => entry.FindingId!.Value).ToDictionary(group => group.Key, group =>
            string.Join("\n", group.Select(entry =>
                $"{entry.AppliedUtc.ToLocalTime():g} — {entry.RemediationKind} ({(entry.Success ? "succeeded" : "failed")}): {entry.Message}" +
                (entry.RecheckOutcome is { } outcome ? $" Recheck: {RemediationHistoryListItem.DescribeRecheck(outcome)}." : ""))));
    }

    public async Task<IReadOnlyList<RemediationHistoryListItem>> GetRecentAsync(
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        return await (
                from e in dbContext.FindingRemediationHistory.AsNoTracking()
                join s in dbContext.Scans.AsNoTracking() on e.ScanId equals s.Id
                join t in dbContext.MonitoredTargets.AsNoTracking() on s.MonitoredTargetId equals t.Id
                where e.Scanner.Trim().ToLower()!=IntegrityGuard.Application.Security.FindingEvidenceOrigin.RemovedSampleScannerName.ToLower()
                orderby e.AppliedUtc descending
                select new RemediationHistoryListItem
                {
                    Id = e.Id,
                    AppliedUtc = e.AppliedUtc,
                    AppliedBy = e.AppliedBy,
                    TargetName = e.TargetName,
                    TargetRootPath = e.TargetRootPath ?? t.RootPath,
                    Scanner = e.Scanner,
                    RuleId = e.RuleId,
                    RelativePath = e.RelativePath,
                    LineNumber = e.LineNumber,
                    RemediationKind = e.RemediationKind,
                    Success = e.Success,
                    Message = e.Message,
                    BackupDirectory = e.BackupDirectory,
                    RecheckOutcome = e.RecheckOutcome
                })
            .Take(limit)
            .ToListAsync(cancellationToken);
    }
}
