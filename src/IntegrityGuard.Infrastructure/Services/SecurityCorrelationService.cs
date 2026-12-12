using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Security;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class SecurityCorrelationService(
    IntegrityGuardDbContext dbContext,
    ILogger<SecurityCorrelationService> logger) : ISecurityCorrelationService
{
    public async Task<int> CorrelateFindingsForScanAsync(Guid scanId, CancellationToken cancellationToken = default)
    {
        var findings = await dbContext.VulnerabilityFindings
            .Where(f => f.ScanId == scanId)
            .ToListAsync(cancellationToken);

        if (findings.Count == 0)
        {
            return 0;
        }

        var fileChanges = await dbContext.FileChanges
            .Where(c => c.ScanId == scanId)
            .ToListAsync(cancellationToken);

        if (fileChanges.Count == 0)
        {
            foreach (var finding in findings)
            {
                finding.CorrelatedFileChangeId = null;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return 0;
        }

        var changesByPath = new Dictionary<string, Domain.Entities.FileChange>(StringComparer.OrdinalIgnoreCase);
        foreach (var change in fileChanges.OrderByDescending(c => c.ChangeType != Domain.Enums.FileChangeType.Unchanged))
        {
            var key = SecurityCorrelationPathMatcher.Normalize(change.RelativePath);
            changesByPath.TryAdd(key, change);
        }

        var linked = 0;
        foreach (var finding in findings)
        {
            Domain.Entities.FileChange? match = null;
            foreach (var candidate in SecurityCorrelationPathMatcher.GetCandidateRelativePaths(finding.RelativePath))
            {
                if (changesByPath.TryGetValue(candidate, out match))
                {
                    break;
                }
            }

            if (match is null)
            {
                if (finding.CorrelatedFileChangeId is not null)
                {
                    finding.CorrelatedFileChangeId = null;
                    linked++;
                }

                continue;
            }

            if (finding.CorrelatedFileChangeId != match.Id)
            {
                finding.CorrelatedFileChangeId = match.Id;
                linked++;
            }
        }

        if (linked > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "Security correlation updated {Count} finding link(s) for scan {ScanId}.",
                linked,
                scanId);
        }

        return linked;
    }
}
