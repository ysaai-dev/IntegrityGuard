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
    public async Task SetDecisionAsync(Guid findingId, FindingReviewStatus status, string reason, DateOnly? reviewDate = null, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(status)) throw new ArgumentException("Select a valid review status.");
        reason = reason.Trim();
        if (reason.Length == 0 || reason.Length > 2000) throw new ArgumentException("Enter a reason between 1 and 2,000 characters.");
        if (status != FindingReviewStatus.AcceptedRisk) reviewDate = null;
        if (reviewDate is { } date && date <= DateOnly.FromDateTime(DateTime.Today)) throw new ArgumentException("Choose a future review date.");
        var scanId = await db.VulnerabilityFindings.AsNoTracking().Where(f => f.Id == findingId).Select(f => (Guid?)f.ScanId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException("Finding no longer exists. Refresh the list.");
        var finding = (await findingService.GetFindingsAsync(scanId, cancellationToken: cancellationToken)).SingleOrDefault(f => f.Id == findingId)
            ?? throw new InvalidOperationException("Finding no longer exists. Refresh the list.");
        var decision = new FindingReviewDecision
        {
            Status = status, Reason = reason, ReviewDate = reviewDate, ReviewedBy = Environment.UserDomainName + "\\" + Environment.UserName,
            ReviewedUtc = DateTime.UtcNow, Evidence = await EvidenceAsync(finding, new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase), cancellationToken)
        };
        var key = FindingReviewIdentity.Key(finding);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var setting = await db.ApplicationSettings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
        var previous = setting?.Value;
        if (setting is null) db.ApplicationSettings.Add(new ApplicationSetting { Key = key, Value = JsonSerializer.Serialize(decision), UpdatedUtc = decision.ReviewedUtc });
        else { setting.Value = JsonSerializer.Serialize(decision); setting.UpdatedUtc = decision.ReviewedUtc; }
        await db.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync(AuditEventType.SettingsChanged, "FindingReview", findingId,
            $"Finding review: {finding.TargetName}, {finding.Scanner}, {finding.RelativePath}: {status}. Scanner findings and baseline unchanged.",
            JsonSerializer.Serialize(new { finding.ScanId, finding.RuleId, finding.RelativePath, previous, decision }), cancellationToken);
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
