using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Services;
using IntegrityGuard.Application.Security;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IntegrityGuard.Infrastructure.Services;
public sealed class FindingVerificationService(IntegrityGuardDbContext db, IVulnerabilityFindingService findings, IAuditService audit) : IFindingVerificationService
{
    public async Task<IReadOnlyDictionary<string, string>> GetStatusesAsync(CancellationToken cancellationToken = default)
    {
        var rows = await db.ApplicationSettings.AsNoTracking().Where(s => s.Key.StartsWith(FindingVerificationIdentity.Prefix)).ToListAsync(cancellationToken);
        var demoName=FindingEvidenceOrigin.RemovedSampleScannerName.ToLowerInvariant();
        var demoFindings=await db.VulnerabilityFindings.AsNoTracking()
            .Where(f=>f.Scanner.Trim().ToLower()==demoName)
            .Select(f=>new {Root=f.Scan!.MonitoredTarget!.RootPath,f.Scanner,f.RuleId,f.RelativePath,f.Cve,f.PackageName}).ToListAsync(cancellationToken);
        var demoKeys=demoFindings.Select(f=>FindingVerificationIdentity.Key(f.Root,f.Scanner,f.RuleId,f.RelativePath,f.Cve,f.PackageName)).ToHashSet(StringComparer.Ordinal);
        return rows.Where(s=>!demoKeys.Contains(s.Key)).ToDictionary(s=>s.Key,s=>$"{s.Value} (last check: {s.UpdatedUtc.ToLocalTime():g})");
    }

    public async Task<string> VerifyAsync(Guid findingId, IProgress<SecurityScanProgressReport>? progress = null, CancellationToken cancellationToken = default)
    {
        var finding = await db.VulnerabilityFindings.AsNoTracking().Include(f => f.Scan).ThenInclude(s => s!.MonitoredTarget)
            .FirstOrDefaultAsync(f => f.Id == findingId, cancellationToken) ?? throw new InvalidOperationException("Finding no longer exists. Refresh the list.");
        if(FindingEvidenceOrigin.IsRemovedSample(finding.Scanner))
            throw new InvalidOperationException("This stored sample scanner was removed. Run a security scan using an installed scanner to obtain current findings.");
        var root = finding.Scan!.MonitoredTarget!.RootPath;
        var key = FindingVerificationIdentity.Key(root, finding.Scanner, finding.RuleId, finding.RelativePath, finding.Cve, finding.PackageName);
        await SaveAsync(key,"Pending verification",cancellationToken);
        string status;
        try
        {
            var result = await findings.ReRunSecurityScannersAsync(finding.ScanId, [finding.Scanner], progress, cancellationToken);
            status = (await FindingVerificationIdentity.AssessRescanAsync(findings, result, finding.Scanner, key, cancellationToken)) switch
            {
                FixRecheckOutcome.StillDetected => "Still detected",
                FixRecheckOutcome.FindingNotDetected => "Not detected in successful rescan",
                _ => "Verification failed - not confirmed"
            };
        }
        catch (OperationCanceledException) { status = "Verification cancelled - not confirmed"; }
        catch { status = "Verification failed - not confirmed"; }
        if (status == "Not detected in successful rescan")
        {
            db.FindingRemediationHistory.Add(new FindingRemediationHistoryEntry
            {
                Id = Guid.NewGuid(), AppliedUtc = DateTime.UtcNow, AppliedBy = Environment.UserName,
                FindingId = finding.Id, ScanId = finding.ScanId,
                TargetName = finding.Scan.MonitoredTarget!.Name, TargetRootPath = root,
                Scanner = finding.Scanner, RuleId = finding.RuleId, RelativePath = finding.RelativePath,
                LineNumber = finding.LineNumber, RemediationKind = "Manual fix verification", Success = true,
                Message = $"{finding.Scanner}: the selected issue was not detected in a successful rescan of current files. Verify fix did not edit files or create a baseline. This result covers the selected rule, not whole-file safety."
            });
        }
        // Persist the successful verification history and its status together.
        await SaveAsync(key, status, CancellationToken.None);
        await audit.RecordAsync(AuditEventType.ScannerExecuted, "FindingVerification", finding.ScanId,
            $"Manual fix verification: {finding.Scanner}, {finding.RelativePath}: {status}. Baseline unchanged.",
            System.Text.Json.JsonSerializer.Serialize(new { findingId, finding.ScanId, finding.Scanner, finding.RelativePath, status, verifiedBy = Environment.UserName }), CancellationToken.None);
        return status;
    }
    private async Task SaveAsync(string key, string status, CancellationToken ct)
    {
        var setting = await db.ApplicationSettings.FirstOrDefaultAsync(s => s.Key == key, ct);
        if (setting is null) db.ApplicationSettings.Add(new ApplicationSetting { Key = key, Value = status, UpdatedUtc = DateTime.UtcNow });
        else { setting.Value = status; setting.UpdatedUtc = DateTime.UtcNow; }
        await db.SaveChangesAsync(ct);
    }
}
