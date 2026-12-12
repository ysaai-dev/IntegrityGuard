using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using IntegrityGuard.Scanner.Abstractions;
using IntegrityGuard.Scanner.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class SecurityScanOrchestrator(
    IntegrityGuardDbContext dbContext,
    IEnumerable<ISecurityScanner> scanners,
    ISecurityCorrelationService correlationService,
    IRemediationRecommendationService recommendationService,
    IAuditService auditService,
    IOptions<IntegrityGuardOptions> options,
    ILogger<SecurityScanOrchestrator> logger) : ISecurityScanOrchestrator
{
    public Task<IReadOnlyList<ScannerRunSummary>> RunForScanAsync(
        Guid scanId,
        string targetRootPath,
        IProgress<SecurityScanProgressReport>? progress = null,
        CancellationToken cancellationToken = default) =>
        RunForScanAsync(scanId, targetRootPath, scannerNamesToRun: null, progress, cancellationToken);

    public async Task<IReadOnlyList<ScannerRunSummary>> RunForScanAsync(
        Guid scanId,
        string targetRootPath,
        IReadOnlyList<string>? scannerNamesToRun,
        IProgress<SecurityScanProgressReport>? progress = null,
        CancellationToken cancellationToken = default,
        ScannerRunOrigin origin = ScannerRunOrigin.ManualRerun)
    {
        await ScanSecurityCoverageStore.SaveAsync(dbContext, scanId, new() { State = "Running" }, cancellationToken);
        try
        {
            var outcomes = (await RunCoreAsync(scanId, targetRootPath, scannerNamesToRun, progress, cancellationToken, origin)).ToList();
            var requested = scannerNamesToRun is { Count: > 0 } ? scannerNamesToRun : scanners.Select(s => s.Name).ToList();
            foreach (var name in requested.Distinct(StringComparer.OrdinalIgnoreCase))
                if (!outcomes.Any(s => string.Equals(s.ScannerName, name, StringComparison.OrdinalIgnoreCase)))
                    outcomes.Add(new ScannerRunSummary { ScannerName = name, Message = options.Value.EnableSecurityScans
                        ? "Requested scanner was not available. Check Settings → Security scanners."
                        : "Security scans are disabled. Check Settings → Security scanners." });
            await ScanSecurityCoverageStore.SaveAsync(dbContext, scanId, new() { State = "Recorded", Scanners = outcomes }, cancellationToken);
            progress?.Report(new SecurityScanProgressReport
            {
                Phase = SecurityScanProgressPhase.Completed, TotalCount = outcomes.Count, CompletedCount = outcomes.Count,
                Scanners = outcomes.Select(s => new SecurityScannerProgressEntry
                {
                    ScannerName = s.ScannerName,
                    State = s.Ran && s.Success ? SecurityScannerProgressState.Completed
                        : s.Ran ? SecurityScannerProgressState.Failed : SecurityScannerProgressState.Skipped,
                    Detail = s.Message
                }).ToList()
            });
            return outcomes;
        }
        catch (OperationCanceledException)
        {
            await ScanSecurityCoverageStore.SaveAsync(dbContext, scanId, new() { State = "Cancelled" }, CancellationToken.None);
            throw;
        }
        catch (Exception ex)
        {
            await ScanSecurityCoverageStore.SaveAsync(dbContext, scanId, new() { State = "Failed",
                Scanners = [new() { ScannerName = "Security scan", Ran = true, Message = ex.Message }] }, CancellationToken.None);
            throw;
        }
    }

    private async Task<IReadOnlyList<ScannerRunSummary>> RunCoreAsync(
        Guid scanId, string targetRootPath, IReadOnlyList<string>? scannerNamesToRun,
        IProgress<SecurityScanProgressReport>? progress, CancellationToken cancellationToken, ScannerRunOrigin origin)
    {
        var runSummaries = new List<ScannerRunSummary>();

        if (!options.Value.EnableSecurityScans)
        {
            logger.LogDebug("Security scans are disabled; skipping scan {ScanId}.", scanId);
            return runSummaries;
        }

        var scannerList = scanners.ToList();
        if (scannerList.Count == 0)
        {
            logger.LogDebug("No security scanners registered; skipping scan {ScanId}.", scanId);
            return runSummaries;
        }

        if (scannerNamesToRun is { Count: > 0 })
        {
            var nameFilter = new HashSet<string>(scannerNamesToRun, StringComparer.OrdinalIgnoreCase);
            scannerList = scannerList
                .Where(s => nameFilter.Contains(s.Name))
                .ToList();

            if (scannerList.Count == 0)
            {
                logger.LogWarning(
                    "No registered scanners matched the requested names for scan {ScanId}.",
                    scanId);
                return runSummaries;
            }
        }

        var scan = await dbContext.Scans
            .FirstOrDefaultAsync(s => s.Id == scanId, cancellationToken)
            ?? throw new InvalidOperationException($"Scan {scanId} was not found.");

        var existingFindings = await dbContext.VulnerabilityFindings
            .Where(f => f.ScanId == scanId)
            .ToListAsync(cancellationToken);

        var context = new SecurityScanContext
        {
            ScanId = scanId,
            TargetRootPath = targetRootPath
        };

        var pendingNewFindings = new List<VulnerabilityFinding>();
        var retainedFindingCount = existingFindings.Count;
        var scannerOrder = scannerList.Select(s => s.Name).ToList();
        var progressStates = scannerOrder.ToDictionary(
            name => name,
            _ => SecurityScannerProgressState.Pending,
            StringComparer.OrdinalIgnoreCase);
        ReportSecurityProgress(progress, scannerOrder, progressStates, SecurityScanProgressPhase.Running);

        foreach (var scanner in scannerList)
        {
            cancellationToken.ThrowIfCancellationRequested();
            progressStates[scanner.Name] = SecurityScannerProgressState.Running;
            ReportSecurityProgress(
                progress,
                scannerOrder,
                progressStates,
                SecurityScanProgressPhase.Running,
                $"{scanner.Name}: running...");

            ScannerAvailability availability;
            try
            {
                availability = await scanner.DetectAsync(cancellationToken);
            }
            catch (OperationCanceledException){throw;}
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Scanner {ScannerName} detection failed.", scanner.Name);
                var message = ex.Message;
                await auditService.RecordAsync(
                    AuditEventType.ScannerExecuted,
                    nameof(Scan),
                    scanId,
                    $"{scanner.Name}: detection failed - {message}",
                detailsJson: System.Text.Json.JsonSerializer.Serialize(new { ExecutionSource = origin.ToString() }),

                    cancellationToken: cancellationToken);
                runSummaries.Add(new ScannerRunSummary
                {
                    ScannerName = scanner.Name,
                    Ran = false,
                    FindingCount = 0,
                    Message = message
                });
                progressStates[scanner.Name] = SecurityScannerProgressState.Failed;
                ReportSecurityProgress(
                    progress,
                    scannerOrder,
                    progressStates,
                    SecurityScanProgressPhase.Running,
                    $"{scanner.Name}: detection failed - {message}");
                continue;
            }

            if (!availability.IsInstalled)
            {
                logger.LogInformation(
                    "Scanner {ScannerName} is not installed; skipping. {Message}",
                    scanner.Name,
                    availability.StatusMessage);
                runSummaries.Add(new ScannerRunSummary
                {
                    ScannerName = scanner.Name,
                    Ran = false,
                    FindingCount = 0,
                    Message = availability.StatusMessage
                });
                progressStates[scanner.Name] = SecurityScannerProgressState.Skipped;
                ReportSecurityProgress(
                    progress,
                    scannerOrder,
                    progressStates,
                    SecurityScanProgressPhase.Running,
                    $"{scanner.Name}: skipped - {availability.StatusMessage}");
                continue;
            }

            SecurityScanResult result;
            try
            {
                result = await scanner.ScanAsync(context, cancellationToken);
            }
            catch (OperationCanceledException){throw;}
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Scanner {ScannerName} failed for scan {ScanId}.", scanner.Name, scanId);
                var message = ex.Message;
                await auditService.RecordAsync(
                    AuditEventType.ScannerExecuted,
                    nameof(Scan),
                    scanId,
                    $"{scanner.Name}: scan failed - {message}",
                detailsJson: System.Text.Json.JsonSerializer.Serialize(new { ExecutionSource = origin.ToString() }),

                    cancellationToken: cancellationToken);
                runSummaries.Add(new ScannerRunSummary
                {
                    ScannerName = scanner.Name,
                    Ran = true,
                    FindingCount = 0,
                    Message = message
                });
                progressStates[scanner.Name] = SecurityScannerProgressState.Failed;
                ReportSecurityProgress(
                    progress,
                    scannerOrder,
                    progressStates,
                    SecurityScanProgressPhase.Running,
                    $"{scanner.Name}: failed - {message}");
                continue;
            }

            if (!result.Success)
            {
                var failMessage = result.ErrorMessage ?? "unknown error";
                await auditService.RecordAsync(
                    AuditEventType.ScannerExecuted,
                    nameof(Scan),
                    scanId,
                    $"{scanner.Name}: failed - {failMessage}",
                detailsJson: System.Text.Json.JsonSerializer.Serialize(new { ExecutionSource = origin.ToString() }),

                    cancellationToken: cancellationToken);
                runSummaries.Add(new ScannerRunSummary
                {
                    ScannerName = scanner.Name,
                    Ran = true,
                    FindingCount = 0,
                    Message = failMessage
                });
                progressStates[scanner.Name] = SecurityScannerProgressState.Failed;
                ReportSecurityProgress(
                    progress,
                    scannerOrder,
                    progressStates,
                    SecurityScanProgressPhase.Running,
                    $"{scanner.Name}: failed - {failMessage}");
                logger.LogWarning(
                    "Scanner {ScannerName} did not succeed for scan {ScanId}; keeping prior findings. {Message}",
                    scanner.Name,
                    scanId,
                    failMessage);
                continue;
            }

            var findings = DeduplicateFindings(result.Findings
                .Select(f => MapFinding(scanId, scanner.Name, f, recommendationService)));

            var toRemove = existingFindings
                .Where(f => string.Equals(f.Scanner, scanner.Name, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (toRemove.Count > 0)
            {
                dbContext.VulnerabilityFindings.RemoveRange(toRemove);
                retainedFindingCount -= toRemove.Count;
                foreach (var removed in toRemove)
                {
                    existingFindings.Remove(removed);
                }
            }

            pendingNewFindings.AddRange(findings);
            dbContext.VulnerabilityFindings.AddRange(findings);
            scan.VulnerabilityCount=retainedFindingCount+pendingNewFindings.Count;
            scan.LastSecurityScanUtc=DateTime.UtcNow;
            await CurrentSecurityFindings.RecordAsync(dbContext,scan.MonitoredTargetId,scanner.Name,scanId,DateTime.UtcNow,cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);

            await auditService.RecordAsync(
                AuditEventType.ScannerExecuted,
                nameof(Scan),
                scanId,
                $"{scanner.Name}: {findings.Count} finding(s).",
                detailsJson: System.Text.Json.JsonSerializer.Serialize(new { ExecutionSource = origin.ToString() }),

                cancellationToken: cancellationToken);

            runSummaries.Add(new ScannerRunSummary
            {
                ScannerName = scanner.Name,
                Ran = true,
                FindingCount = findings.Count,
                Success = true
            });
            progressStates[scanner.Name] = SecurityScannerProgressState.Completed;
            ReportSecurityProgress(
                progress,
                scannerOrder,
                progressStates,
                SecurityScanProgressPhase.Running,
                $"{scanner.Name}: completed - {findings.Count} finding(s).");

            logger.LogInformation(
                "Scanner {ScannerName} completed for scan {ScanId} with {FindingCount} finding(s).",
                scanner.Name,
                scanId,
                findings.Count);
        }

        var newFindings = DeduplicateFindings(pendingNewFindings);


        scan.VulnerabilityCount = retainedFindingCount + newFindings.Count;
        if (runSummaries.Any(s => s.Ran))
        {
            scan.LastSecurityScanUtc = DateTime.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            await correlationService.CorrelateFindingsForScanAsync(scanId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Security correlation failed for scan {ScanId}; findings were saved.", scanId);
        }
        try
        {
            await recommendationService.EnrichFindingsForScanAsync(scanId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Remediation recommendations failed for scan {ScanId}.", scanId);
        }

        return runSummaries;
    }

    private static void ReportSecurityProgress(
        IProgress<SecurityScanProgressReport>? progress,
        IReadOnlyList<string> scannerOrder,
        IReadOnlyDictionary<string, SecurityScannerProgressState> states,
        SecurityScanProgressPhase phase,
        string? logLine = null)
    {
        if (progress is null || scannerOrder.Count == 0)
        {
            return;
        }
        var entries = scannerOrder
            .Select(name => new SecurityScannerProgressEntry
            {
                ScannerName = name,
                State = states[name],
                Detail = states[name] switch
                {
                    SecurityScannerProgressState.Completed => "Completed",
                    SecurityScannerProgressState.Running => "Running",
                    SecurityScannerProgressState.Pending => "Pending",
                    SecurityScannerProgressState.Failed => "Failed",
                    SecurityScannerProgressState.Skipped => "Skipped",
                    _ => states[name].ToString()
                }
            })
            .ToList();
        var finishedCount = entries.Count(e =>
            e.State is SecurityScannerProgressState.Completed
                or SecurityScannerProgressState.Failed
                or SecurityScannerProgressState.Skipped);
        progress.Report(new SecurityScanProgressReport
        {
            Scanners = entries,
            CompletedCount = finishedCount,
            TotalCount = entries.Count,
            Phase = phase,
            LogLine = logLine
        });
    }

    private static List<VulnerabilityFinding> DeduplicateFindings(IEnumerable<VulnerabilityFinding> findings) =>
        findings
            .GroupBy(f => (
                Scanner: f.Scanner,
                RuleId: f.RuleId,
                Path: f.RelativePath,
                Line: f.LineNumber))
            .Select(g => g.First())
            .ToList();

    private static VulnerabilityFinding MapFinding(
        Guid scanId,
        string scannerName,
        NormalizedFinding finding,
        IRemediationRecommendationService recommendationService)
    {
        var entity = new VulnerabilityFinding
        {
            Id = Guid.NewGuid(),
            ScanId = scanId,
            Scanner = scannerName,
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
            CvssScore = finding.CvssScore,
            RawResultJson = finding.RawResultJson
        };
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
            ScannerRecommendation = finding.Recommendation
        };
        var recommendation = recommendationService.Evaluate(request);
        recommendationService.ApplyToEntity(entity, recommendation);
        return entity;
    }
}

