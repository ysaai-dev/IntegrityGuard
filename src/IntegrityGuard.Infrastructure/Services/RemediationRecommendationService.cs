using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Recommendations;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Infrastructure.Data;
using IntegrityGuard.Scanner.Models;
using Microsoft.EntityFrameworkCore;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class RemediationRecommendationService(IntegrityGuardDbContext dbContext) : IRemediationRecommendationService
{
    public RemediationRecommendation Evaluate(RemediationRecommendationRequest request) =>
        RemediationRecommendationEngine.Evaluate(request);

    public RemediationRecommendation EvaluateFromNormalizedFinding(string scannerName, NormalizedFinding finding)
    {
        var request = new RemediationRecommendationRequest
        {
            ScannerName = scannerName,
            RuleId = finding.RuleId,
            Title = finding.Title,
            Description = finding.Description,
            Severity = finding.Severity,
            RelativePath = finding.RelativePath,
            LineNumber = finding.LineNumber,
            PackageName = finding.PackageName,
            InstalledVersion = finding.InstalledVersion,
            FixedVersion = finding.FixedVersion,
            Cve = finding.Cve,
            Cwe = finding.Cwe,
            SemgrepHasFix = IntegrityGuard.Application.Remediation.SemgrepFixAvailability.FromRawResult(finding.RawResultJson),
            ScannerRecommendation = finding.Recommendation
        };

        return Evaluate(request);
    }

    public void ApplyToEntity(VulnerabilityFinding entity, RemediationRecommendation recommendation)
    {
        entity.Recommendation = recommendation.FormattedText;
    }

    public async Task<int> EnrichFindingsForScanAsync(Guid scanId, CancellationToken cancellationToken = default)
    {
        var findings = await dbContext.VulnerabilityFindings
            .Include(f => f.CorrelatedFileChange)
            .Where(f => f.ScanId == scanId)
            .ToListAsync(cancellationToken);

        if (findings.Count == 0)
        {
            return 0;
        }

        var updated = 0;
        foreach (var finding in findings)
        {
            var request = ToRequest(finding);
            var recommendation = Evaluate(request);
            if (!string.Equals(finding.Recommendation, recommendation.FormattedText, StringComparison.Ordinal))
            {
                ApplyToEntity(finding, recommendation);
                updated++;
            }
        }

        if (updated > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return updated;
    }

    private static RemediationRecommendationRequest ToRequest(VulnerabilityFinding finding)
    {
        string? correlationSummary = null;
        if (finding.CorrelatedFileChange is { } change)
        {
            correlationSummary = $"{change.ChangeType}: {change.RelativePath}";
        }

        return new RemediationRecommendationRequest
        {
            ScannerName = finding.Scanner,
            RuleId = finding.RuleId,
            Title = finding.Title,
            Description = finding.Description,
            Severity = finding.Severity,
            RelativePath = finding.RelativePath,
            LineNumber = finding.LineNumber,
            PackageName = finding.PackageName,
            InstalledVersion = finding.InstalledVersion,
            FixedVersion = finding.FixedVersion,
            Cve = finding.Cve,
            Cwe = finding.Cwe,
            SemgrepHasFix = IntegrityGuard.Application.Remediation.SemgrepFixAvailability.FromRawResult(finding.RawResultJson),
            ScannerRecommendation = RemediationRecommendationEngine.ScannerGuidance(finding.Recommendation),
            HasCorrelatedFileChange = finding.CorrelatedFileChangeId is not null,
            CorrelatedChangeSummary = correlationSummary
        };
    }
}

