using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Scheduling;
using IntegrityGuard.Application.Security;
using IntegrityGuard.Domain.Enums;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class AgentJobRunner(IMonitoredTargetService targets, IBaselineService baselines, ISourceProfileService profiles,
    IFtpSyncService ftp, IIntegrityScanService scans, ISecurityScannerDiscoveryService scanners,
    ISecurityUserSettingsStore settings, IOptions<IntegrityGuardOptions> options, IAuditService audit, ITargetScannerSettingsStore targetScanners)
{
    public async Task<AgentJobState> RunAsync(AgentJob job, CancellationToken cancellationToken, Action<AgentJobState>? onProgress = null)
    {
        var state = new AgentJobState { JobName = job.Name, FolderName = job.FolderName, Revision = job.Revision, LastRun = DateTimeOffset.UtcNow, Status = "Failed" };
        void Report(string message)
        {
            state.Status = "Running"; state.Message = message;
            onProgress?.Invoke(state);
        }
        var lastProgress = DateTimeOffset.MinValue;
        void ReportThrottled(string message)
        {
            if (DateTimeOffset.UtcNow - lastProgress < TimeSpan.FromSeconds(1)) return;
            lastProgress = DateTimeOffset.UtcNow; Report(message);
        }
        try
        {
            Report("Checking monitored folder and baseline...");
            AgentJobPlanner.Validate(job);
            var target = await targets.GetByIdAsync(job.TargetId, cancellationToken) ?? throw new InvalidOperationException("Monitored folder no longer exists.");
            if (!target.IsEnabled) throw new InvalidOperationException("The monitored folder is disabled.");
            if (await baselines.GetActiveBaselineAsync(target.Id, cancellationToken) is null)
                throw new InvalidOperationException("Create a trusted baseline before running this job. No files were downloaded.");
            var downloaded = 0;
            if (job.Source == "FTP download")
            {
                ResolvedFtpSiteContext? source;
                if (job.FtpProfileId is Guid profileId)
                {
                    var profile = await profiles.GetFtpProfileAsync(profileId, cancellationToken)
                        ?? throw new InvalidOperationException("The selected FTP profile was removed.");
                    source = new ResolvedFtpSiteContext { ProfileId = profileId, ProfileName = profile.Name,
                        Connection = await profiles.GetFtpConnectionSettingsAsync(profileId, cancellationToken),
                        RemoteRootPath = job.FtpRemoteRootPath, DownloadExclusions = profile.DownloadExclusions };
                }
                else source = await profiles.ResolveFtpForTargetAsync(target.Id, cancellationToken);
                if (source is null || string.IsNullOrWhiteSpace(source.RemoteRootPath))
                    throw new InvalidOperationException("Link an FTP profile and remote root in Monitored Folders > Link source profiles.");
                Report("Downloading FTP files...");
                var result = await ftp.DownloadAsync(new FtpDownloadRequest
                { Connection = source.Connection, RemoteRootPath = source.RemoteRootPath, LocalRootPath = target.RootPath, DownloadExclusions = source.DownloadExclusions }, new InlineProgress<FtpDownloadProgress>(p => ReportThrottled($"FTP: {p.FilesCompleted}/{p.FilesDiscovered} files downloaded; {p.CurrentRelativePath}")), cancellationToken: cancellationToken);
                downloaded = result.FilesDownloaded;
                if (result.FilesSkipped > 0)
                    throw new IOException($"FTP failed to download {result.FilesSkipped} file(s). Local files may be partially updated; no scan was started.");
            }
            Report($"FTP finished ({downloaded} files downloaded). Checking enabled scanners...");
            IReadOnlyList<string>? selected = null;
            var skippedScanners = new List<string>();
            if (job.SecurityScans)
            {
                var folderScanners = targetScanners.Get(target.Id);
                var statuses = options.Value.EnableSecurityScans
                    ? await scanners.GetScannerStatusesAsync(cancellationToken) : [];
                selected = statuses.Where(s => folderScanners.Contains(s.Name, StringComparer.OrdinalIgnoreCase)
                    && SecurityScannerVisibility.CanSelectForRerun(s, options.Value, settings)).Select(s => s.Name).ToList();
                foreach (var name in folderScanners.Except(selected, StringComparer.OrdinalIgnoreCase))
                {
                    var status = statuses.FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                    var reason = !options.Value.EnableSecurityScans ? "Security scans disabled globally."
                        : status is null ? "Scanner was not discovered by the Agent."
                        : !status.IsInstalled ? status.StatusMessage ?? "Scanner or required runtime not available."
                        : "Scanner disabled for scans in Settings > Security.";
                    skippedScanners.Add($"{name}: skipped - {reason}");
                }
            }
            Report("Running integrity scan...");
            var scan = await scans.RunScanAsync(target.Id,
            progress: new InlineProgress<FileScanProgress>(p => ReportThrottled($"Integrity scan: {p.FilesProcessed}/{p.FilesDiscovered} files; {p.CurrentFile}")), options: new IntegrityScanOptions
            { AgentJobName = job.Name, TriggerSource = ScanTriggerSource.ScheduledAgent, SecurityScannerNamesToRun = selected },
            securityScanProgress: new InlineProgress<SecurityScanProgressReport>(p => Report(p.LogLine ?? string.Join("; ", p.Scanners.Select(s => $"{s.ScannerName}: {s.State}")))), cancellationToken: cancellationToken);
            state.ScanId = scan.Id;
            foreach (var skipped in skippedScanners)
                await audit.RecordAsync(AuditEventType.ScannerExecuted, "Scan", scan.Id, skipped, detailsJson: JsonSerializer.Serialize(new { ExecutionSource = ScannerRunOrigin.Agent.ToString() }), cancellationToken: cancellationToken);
            state.Status = scan.Status == ScanStatus.Completed ? "Completed" : "Failed";
            state.Message = $"{downloaded} file(s) downloaded; integrity scan {scan.Status}. " +
                (job.SecurityScans ? $"{selected?.Count ?? 0} enabled security scanner(s) requested. Review scan diagnostics for scanner errors." : "Security scans off.");
            if (skippedScanners.Count > 0)
            {
                if (state.Status == "Completed") state.Status = "Completed with warnings";
                state.Message += " " + string.Join(" ", skippedScanners);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        { state.Status = "Cancelled"; state.Message = "Job cancelled; downloaded files may be partially updated. Scan before trusting changes."; }
        catch (System.Security.Cryptography.CryptographicException)
        { state.Status = "Failed"; state.Message = "The Agent cannot decrypt this Windows account's FTP credentials. Run the Agent with the account that saved the profile. No scan was started."; }
        catch (Exception ex) { state.Status = "Failed"; state.Message = ex.Message + " Job stopped; no fallback scan of stale files was started."; }
        await audit.RecordAsync(AuditEventType.ScheduledScanBatchCompleted, "AgentJob", job.Id,
            $"Job '{job.Name}': {state.Status}.", JsonSerializer.Serialize(state), CancellationToken.None);
        return state;
    }
    private sealed class InlineProgress<T>(Action<T> callback) : IProgress<T>
    { public void Report(T value) => callback(value); }
}
