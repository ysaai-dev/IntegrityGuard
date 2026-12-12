using System.Text.RegularExpressions;
using IntegrityGuard.Application.Services;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using IntegrityGuard.Reporting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed partial class ReportService(
    IntegrityGuardDbContext dbContext,
    IAuditService auditService,
    IOptions<IntegrityGuardOptions> options,
    ILogger<ReportService> logger,
    IFindingReviewService reviewService,
    IVulnerabilityFindingService findingService) : IReportService
{
    private const string ReportFilePrefix = "integrity-report_";

    public async Task<GeneratedReportResult> GenerateHtmlReportForScanAsync(
        Guid scanId,
        CancellationToken cancellationToken = default)
    {
        var reportData = await LoadReportDataAsync(scanId, cancellationToken);
        var generatedUtc = DateTime.UtcNow;
        var html = ScanHtmlReportBuilder.Build(reportData, generatedUtc);
        var fileName = BuildFileName(scanId, generatedUtc, "html");
        var filePath = await SaveReportFileAsync(fileName, html, cancellationToken);
        var attachmentPath = await SaveFindingsAttachmentAsync(scanId, reportData, generatedUtc, cancellationToken);

        await RecordReportGeneratedAsync(scanId, fileName, "HTML", cancellationToken);
        logger.LogInformation("Generated HTML report for scan {ScanId} at {FilePath}.", scanId, filePath);

        return new GeneratedReportResult
        {
            FilePath = filePath,
            ScanId = scanId,
            GeneratedUtc = generatedUtc,
            Format = ReportExportFormat.Html,
            AttachmentPaths = attachmentPath is null ? [] : [attachmentPath]
        };
    }

    public async Task<GeneratedReportResult> GeneratePdfReportForScanAsync(
        Guid scanId,
        CancellationToken cancellationToken = default)
    {
        var reportData = await LoadReportDataAsync(scanId, cancellationToken);
        var generatedUtc = DateTime.UtcNow;
        var pdfBytes = ScanPdfReportBuilder.Build(reportData, generatedUtc);
        var fileName = BuildFileName(scanId, generatedUtc, "pdf");
        var filePath = await SaveReportFileAsync(fileName, pdfBytes, cancellationToken);
        var attachmentPath = await SaveFindingsAttachmentAsync(scanId, reportData, generatedUtc, cancellationToken);

        await RecordReportGeneratedAsync(scanId, fileName, "PDF", cancellationToken);
        logger.LogInformation("Generated PDF report for scan {ScanId} at {FilePath}.", scanId, filePath);

        return new GeneratedReportResult
        {
            FilePath = filePath,
            ScanId = scanId,
            GeneratedUtc = generatedUtc,
            Format = ReportExportFormat.Pdf,
            AttachmentPaths = attachmentPath is null ? [] : [attachmentPath]
        };
    }

    public async Task<IReadOnlyList<SavedReportListItem>> GetSavedReportsAsync(
        CancellationToken cancellationToken = default)
    {
        var reportsDirectory = options.Value.ReportsDirectory;
        if (!Directory.Exists(reportsDirectory))
        {
            return [];
        }

        var files = Directory.EnumerateFiles(reportsDirectory, $"{ReportFilePrefix}*.*").ToList();
        var scanIds = new List<Guid>();
        var parsed = new List<(string Path, Guid ScanId, DateTime GeneratedUtc, long Size, ReportExportFormat Format)>();

        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            var match = ReportFileNameRegex().Match(name);
            if (!match.Success)
            {
                continue;
            }

            if (!Guid.TryParse(match.Groups["scanId"].Value, out var scanId))
            {
                continue;
            }

            if (!DateTime.TryParseExact(
                    match.Groups["timestamp"].Value,
                    "yyyyMMddHHmmss",
                    null,
                    System.Globalization.DateTimeStyles.AssumeUniversal,
                    out var generatedUtc))
            {
                generatedUtc = File.GetCreationTimeUtc(file);
            }

            var extension = match.Groups["extension"].Value;
            var format = extension.Equals("pdf", StringComparison.OrdinalIgnoreCase)
                ? ReportExportFormat.Pdf
                : ReportExportFormat.Html;

            var info = new FileInfo(file);
            scanIds.Add(scanId);
            parsed.Add((file, scanId, generatedUtc, info.Length, format));
        }

        var scanLookup = await dbContext.Scans
            .AsNoTracking()
            .Where(s => scanIds.Contains(s.Id))
            .Include(s => s.MonitoredTarget)
            .ToDictionaryAsync(s => s.Id, cancellationToken);

        return parsed
            .OrderByDescending(p => p.GeneratedUtc)
            .Select(p =>
            {
                scanLookup.TryGetValue(p.ScanId, out var scan);
                return new SavedReportListItem
                {
                    FilePath = p.Path,
                    ScanId = p.ScanId,
                    MonitoredTargetId = scan?.MonitoredTargetId,
                    TargetName = scan?.MonitoredTarget?.Name ?? "(Unknown target)",
                    ScanStartedUtc = scan?.StartedUtc ?? p.GeneratedUtc,
                    GeneratedUtc = p.GeneratedUtc,
                    FileSizeBytes = p.Size,
                    Format = p.Format
                };
            })
            .ToList();
    }

    private async Task<string> SaveReportFileAsync(string fileName, string textContent, CancellationToken cancellationToken)
    {
        var reportsDirectory = options.Value.ReportsDirectory;
        Directory.CreateDirectory(reportsDirectory);
        var filePath = Path.Combine(reportsDirectory, fileName);
        await File.WriteAllTextAsync(filePath, textContent, cancellationToken);
        return filePath;
    }

    private async Task<string> SaveReportFileAsync(string fileName, byte[] binaryContent, CancellationToken cancellationToken)
    {
        var reportsDirectory = options.Value.ReportsDirectory;
        Directory.CreateDirectory(reportsDirectory);
        var filePath = Path.Combine(reportsDirectory, fileName);
        await File.WriteAllBytesAsync(filePath, binaryContent, cancellationToken);
        return filePath;
    }

    private static string BuildFileName(Guid scanId, DateTime generatedUtc, string extension) =>
        $"{ReportFilePrefix}{scanId:N}_{generatedUtc:yyyyMMddHHmmss}.{extension}";

    private static string BuildFindingsAttachmentFileName(Guid scanId, DateTime generatedUtc) =>
        $"{ReportFilePrefix}{scanId:N}_{generatedUtc:yyyyMMddHHmmss}-findings.json";

    private async Task<string?> SaveFindingsAttachmentAsync(
        Guid scanId,
        ScanReportData reportData,
        DateTime generatedUtc,
        CancellationToken cancellationToken)
    {
        if (reportData.Findings.Count == 0)
        {
            return null;
        }

        var json = ScanFindingsAttachmentBuilder.BuildJson(reportData, generatedUtc);
        var fileName = BuildFindingsAttachmentFileName(scanId, generatedUtc);
        var filePath = await SaveReportFileAsync(fileName, json, cancellationToken);
        logger.LogInformation(
            "Generated findings attachment for scan {ScanId} at {FilePath} ({Count} finding(s)).",
            scanId,
            filePath,
            reportData.Findings.Count);
        return filePath;
    }

    private Task RecordReportGeneratedAsync(
        Guid scanId,
        string fileName,
        string formatLabel,
        CancellationToken cancellationToken) =>
        auditService.RecordAsync(
            AuditEventType.ReportGenerated,
            nameof(Scan),
            scanId,
            $"{formatLabel} report saved to {fileName}.",
            cancellationToken: cancellationToken);

    public Task DeleteSavedReportAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.GetFullPath(filePath);
        var reportsRoot = Path.GetFullPath(options.Value.ReportsDirectory);
        if (!fullPath.StartsWith(reportsRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Report file is outside the reports directory.");
        }

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            logger.LogInformation("Deleted report file {FilePath}.", fullPath);
        }

        return Task.CompletedTask;
    }

    private async Task<ScanReportData> LoadReportDataAsync(Guid scanId, CancellationToken cancellationToken)
    {
        var scan = await dbContext.Scans
            .AsNoTracking()
            .Include(s => s.MonitoredTarget)
            .FirstOrDefaultAsync(s => s.Id == scanId, cancellationToken)
            ?? throw new InvalidOperationException("Scan not found.");

        var changes = await dbContext.FileChanges
            .AsNoTracking()
            .Where(c => c.ScanId == scanId && c.ChangeType != FileChangeType.Unchanged)
            .OrderBy(c => c.ChangeType)
            .ThenBy(c => c.RelativePath)
            .ToListAsync(cancellationToken);

        var rows = changes.Select(c => new ScanReportChangeRow
        {
            ChangeType = FormatChangeType(c.ChangeType),
            RelativePath = c.RelativePath,
            PreviousRelativePath = c.PreviousRelativePath,
            BaselineHash = c.BaselineHash,
            CurrentHash = c.CurrentHash,
            SizeSummary = FormatSizeSummary(c.BaselineSize, c.CurrentSize)
        }).ToList();

        var findings = await dbContext.VulnerabilityFindings
            .Where(f=>f.Scanner.Trim().ToLower()!=IntegrityGuard.Application.Security.FindingEvidenceOrigin.RemovedSampleScannerName.ToLower())
            .AsNoTracking()
            .Where(f => f.ScanId == scanId)
            .OrderByDescending(f => f.Severity)
            .ThenBy(f => f.RelativePath)
            .ToListAsync(cancellationToken);

        var reviewItems = await findingService.GetFindingsAsync(scanId, cancellationToken: cancellationToken);
        var reviews = await reviewService.EvaluateAsync(reviewItems, cancellationToken);
        var root = scan.MonitoredTarget?.RootPath ?? "";
        var verificationKeys = findings.Select(f => FindingVerificationIdentity.Key(root, f.Scanner, f.RuleId, f.RelativePath, f.Cve, f.PackageName)).Distinct().ToList();
        var verificationStatuses = await dbContext.ApplicationSettings.AsNoTracking()
            .Where(s => verificationKeys.Contains(s.Key)).ToDictionaryAsync(s => s.Key, cancellationToken);
        var fixes = await dbContext.FindingRemediationHistory.AsNoTracking().Where(h => h.ScanId == scanId)
            .OrderByDescending(h => h.AppliedUtc).ToListAsync(cancellationToken);
        var checks = await dbContext.AuditEvents.AsNoTracking()
            .Where(a => a.EntityType == "FindingVerification" && a.EntityId == scanId)
            .OrderByDescending(a => a.TimestampUtc).ToListAsync(cancellationToken);

        var findingRows = findings.Select(f => new ScanReportFindingRow
        {
            Scanner = f.Scanner,
            Severity = f.Severity.ToString(),
            RuleId = f.RuleId,
            Title = f.Title,
            Description = f.Description,
            RelativePath = f.RelativePath,
            LineNumber = f.LineNumber,
            Cve = f.Cve,
            PackageName = f.PackageName,
            Recommendation = f.Recommendation,
            ReviewDetails = reviews.TryGetValue(f.Id, out var review) ? review.Details : "No review decision recorded.",
            VerificationDetails = verificationStatuses.TryGetValue(FindingVerificationIdentity.Key(root, f.Scanner, f.RuleId, f.RelativePath, f.Cve, f.PackageName), out var verification)
                ? $"{verification.Value} (last check: {verification.UpdatedUtc.ToLocalTime():g})" : "No verification recorded."
        }).ToList();

        return new ScanReportData
        {
            ScanId = scan.Id,
            TargetName = scan.MonitoredTarget?.Name ?? "Unknown",
            TargetRootPath = scan.MonitoredTarget?.RootPath ?? "—",
            BaselineId = scan.BaselineId,
            ScanStartedUtc = scan.StartedUtc,
            ScanCompletedUtc = scan.CompletedUtc,
            ScanStatus = scan.Status.ToString(),
            AddedCount = scan.AddedCount,
            ModifiedCount = scan.ModifiedCount,
            DeletedCount = scan.DeletedCount,
            RenamedCount = scan.RenamedCount,
            PermissionChangedCount = scan.PermissionChangedCount,
            UnchangedCount = scan.UnchangedCount,
            ErrorCount = scan.ErrorCount,
            VulnerabilityCount = scan.VulnerabilityCount,
            Changes = rows,
            Findings = findingRows,
            FixAttempts = fixes.Select(h => new ScanReportActivityRow {
                RecordedUtc = h.AppliedUtc, Actor = h.AppliedBy,
                Subject = $"{h.Scanner} · {h.RuleId} · {h.RelativePath}" + (h.LineNumber is { } line ? $":{line}" : ""),
                Outcome = h.Success ? "Fix attempt reported success" : "Fix attempt failed",
                Details = $"{h.RemediationKind}: {h.Message}" }).ToArray(),
            VerificationHistory = checks.Select(a => new ScanReportActivityRow {
                RecordedUtc = a.TimestampUtc, Subject = "Saved verification check", Outcome = a.Message,
                Details = "Historical scanner result; not a guarantee about later file changes." }).ToArray()
        };
    }

    private static string FormatChangeType(FileChangeType changeType) => changeType switch
    {
        FileChangeType.Added => "Added",
        FileChangeType.Modified => "Modified",
        FileChangeType.Deleted => "Deleted",
        FileChangeType.Renamed => "Renamed",
        FileChangeType.PermissionChanged => "Permissions",
        _ => changeType.ToString()
    };

    private static string? FormatSizeSummary(long? baselineSize, long? currentSize)
    {
        if (baselineSize is null && currentSize is null)
        {
            return null;
        }

        if (baselineSize is null)
        {
            return FormatBytes(currentSize!.Value);
        }

        if (currentSize is null)
        {
            return FormatBytes(baselineSize.Value);
        }

        return $"{FormatBytes(baselineSize.Value)} → {FormatBytes(currentSize.Value)}";
    }

    private static string FormatBytes(long bytes) =>
        bytes switch
        {
            < 1024 => $"{bytes} B",
            < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
            _ => $"{bytes / (1024.0 * 1024.0):F1} MB"
        };

    [GeneratedRegex(
        @"^integrity-report_(?<scanId>[0-9a-fA-F]{32})_(?<timestamp>\d{14})\.(?<extension>html|pdf)$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ReportFileNameRegex();
}
