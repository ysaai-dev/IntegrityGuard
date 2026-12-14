using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Services;
using IntegrityGuard.Application.Remediation;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IntegrityGuard.Infrastructure.Services;
public sealed class FindingReviewService(IntegrityGuardDbContext db, IVulnerabilityFindingService findingService,
    IFileHashService hashes, IPathSafetyService paths, IAuditService audit) : IFindingReviewService
{
    public Task SetDecisionAsync(Guid findingId, FindingReviewStatus status, string reason, DateOnly? reviewDate = null, CancellationToken cancellationToken = default) =>
        SaveDecisionsAsync([findingId], status, reason, reviewDate, cancellationToken);

    public Task MarkFalsePositivesAsync(IReadOnlyList<Guid> findingIds, string reason, CancellationToken cancellationToken = default) =>
        SaveDecisionsAsync(findingIds, FindingReviewStatus.FalsePositive, reason, null, cancellationToken);

    private async Task SaveDecisionsAsync(IReadOnlyList<Guid> findingIds, FindingReviewStatus status, string reason, DateOnly? reviewDate, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(status)) throw new ArgumentException("Select a valid review status.");
        reason = reason.Trim();
        if (reason.Length == 0 || reason.Length > 2000) throw new ArgumentException("Enter a reason between 1 and 2,000 characters.");
        if (status != FindingReviewStatus.AcceptedRisk) reviewDate = null;
        if (reviewDate is { } date && date <= DateOnly.FromDateTime(DateTime.Today)) throw new ArgumentException("Choose a future review date.");
        var ids = findingIds.ToHashSet();
        if (ids.Count == 0) throw new ArgumentException("Select at least one finding.", nameof(findingIds));
        var scanIds = await db.VulnerabilityFindings.AsNoTracking().Where(f => ids.Contains(f.Id))
            .Select(f => f.ScanId).Distinct().ToListAsync(cancellationToken);
        var findings = new List<VulnerabilityFindingListItem>();
        foreach (var scanId in scanIds)
        {
            var scanFindings = await findingService.GetFindingsAsync(scanId, cancellationToken: cancellationToken);
            findings.AddRange(scanFindings.Where(f => ids.Contains(f.Id)));
        }
        if (findings.Count != ids.Count)
            throw new InvalidOperationException("A selected finding no longer exists. Refresh the list.");

        var evidence = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var decisions = new Dictionary<string, (VulnerabilityFindingListItem Finding, FindingReviewDecision Decision)>();
        var reviewedUtc = DateTime.UtcNow;
        foreach (var finding in findings)
        {
            var key = FindingReviewIdentity.Key(finding);
            var fingerprint = await EvidenceAsync(finding, evidence, cancellationToken);
            if (decisions.TryGetValue(key, out var existing) && existing.Decision.Evidence != fingerprint)
                throw new InvalidOperationException("Selected records contain different evidence for the same finding. Review the current record by itself.");
            decisions[key] = (finding, new FindingReviewDecision
            {
                Status = status, Reason = reason, ReviewDate = reviewDate,
                ReviewedBy = Environment.UserDomainName + "\\" + Environment.UserName,
                ReviewedUtc = reviewedUtc, Evidence = fingerprint
            });
        }

        var keys = decisions.Keys.ToArray();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var saved = await db.ApplicationSettings.Where(s => keys.Contains(s.Key)).ToDictionaryAsync(s => s.Key, cancellationToken);
        foreach (var (key, (finding, decision)) in decisions)
        {
            saved.TryGetValue(key, out var setting);
            var previous = setting?.Value;
            var value = JsonSerializer.Serialize(decision);
            if (setting is null)
                db.ApplicationSettings.Add(new ApplicationSetting { Key = key, Value = value, UpdatedUtc = reviewedUtc });
            else
            {
                setting.Value = value;
                setting.UpdatedUtc = reviewedUtc;
            }
            await audit.RecordAsync(AuditEventType.SettingsChanged, "FindingReview", finding.Id,
                $"Finding review: {finding.TargetName}, {finding.Scanner}, {finding.RelativePath}: {status}. Scanner findings and baseline unchanged.",
                JsonSerializer.Serialize(new { finding.ScanId, finding.RuleId, finding.RelativePath, previous, decision }), cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, FindingReviewEvaluation>> EvaluateAsync(IReadOnlyList<VulnerabilityFindingListItem> findings, CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<Guid, FindingReviewEvaluation>();
        if (findings.Count == 0) return result;
        var keys = findings.Select(FindingReviewIdentity.Key).Distinct().ToList();
        var saved = await db.ApplicationSettings.AsNoTracking().Where(s => keys.Contains(s.Key)).ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);
        var evidence = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach (var finding in findings)
        {
            FindingReviewDecision? decision = null;
            if (saved.TryGetValue(FindingReviewIdentity.Key(finding), out var json))
            {
                try { decision = JsonSerializer.Deserialize<FindingReviewDecision>(json); }
                catch (JsonException) { }
            }
            if (decision is not null && (!Enum.IsDefined(decision.Status) || string.IsNullOrWhiteSpace(decision.Reason) || string.IsNullOrWhiteSpace(decision.Evidence))) decision = null;
            var changed = decision is { Status: not FindingReviewStatus.Open } && decision.Evidence != await EvidenceAsync(finding, evidence, cancellationToken);
            result[finding.Id] = new FindingReviewEvaluation { Decision = decision, EvidenceChanged = changed,
                IsDue = decision is { Status: FindingReviewStatus.AcceptedRisk, ReviewDate: { } date } && date <= DateOnly.FromDateTime(DateTime.Today) };
        }
        return result;
    }

    public async Task<BaselineSecurityReviewSummary> GetBaselineSummaryAsync(Guid targetId, Guid? scanId = null, CancellationToken cancellationToken = default)
    {
        var scan = await db.Scans.AsNoTracking().Where(s => s.MonitoredTargetId == targetId && (!scanId.HasValue || s.Id == scanId)
                && (s.LastSecurityScanUtc != null || db.VulnerabilityFindings.Any(f => f.ScanId == s.Id)))
            .OrderByDescending(s => s.LastSecurityScanUtc ?? s.CompletedUtc ?? s.StartedUtc).FirstOrDefaultAsync(cancellationToken);
        if (scan is null) return new();
        var findings = await findingService.GetFindingsAsync(scan.Id, cancellationToken: cancellationToken);
        var reviews = (await EvaluateAsync(findings, cancellationToken)).Values.ToList();
        return new BaselineSecurityReviewSummary { ScanId = scan.Id, FindingsAsOfUtc = scan.LastSecurityScanUtc ?? scan.CompletedUtc ?? scan.StartedUtc, IntegrityScanStartedUtc = scan.StartedUtc, Open = reviews.Count(r => r.IsOpen),
            AcceptedRisk = reviews.Count(r => !r.IsOpen && r.Decision?.Status == FindingReviewStatus.AcceptedRisk),
            FalsePositive = reviews.Count(r => !r.IsOpen && r.Decision?.Status == FindingReviewStatus.FalsePositive), NeedsReview = reviews.Count(r => r.IsDue || r.EvidenceChanged) };
    }

    private async Task<string> EvidenceAsync(VulnerabilityFindingListItem finding, Dictionary<string,string> cache, CancellationToken ct)
    {
        string fileEvidence;
        try
        {
            var relative = DependencyManifestPaths.ResolvePhysicalContentRelativePath(finding.RelativePath, finding.TargetRootPath);
            var full = paths.GetSafeFullPath(finding.TargetRootPath, relative);
            if (!cache.TryGetValue(full, out fileEvidence!))
            {
                fileEvidence = File.Exists(full) ? await hashes.ComputeSha256Async(full, ct) : "missing";
                cache[full] = fileEvidence;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { fileEvidence = "unavailable"; }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new object?[]
            { fileEvidence, finding.InstalledVersion, finding.FixedVersion, finding.Severity, finding.Description }))));
    }
}
