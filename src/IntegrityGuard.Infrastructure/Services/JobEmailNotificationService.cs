using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class JobEmailNotificationService(IEmailSettingsStore store, IEmailNotificationSender sender, IAuditService audit,
    ILogger<JobEmailNotificationService> logger) : IJobEmailNotificationService
{
    public async Task SendTestAsync(CancellationToken cancellationToken = default)
    {
        var settings = store.Load();
        await sender.SendAsync(settings, "IntegrityGuard by YSAAI - test email", "Your saved email settings can send email. This test does not enable Agent notifications.\n\nIntegrityGuard by YSAAI\nDetect Changes. Find Vulnerabilities. Fix with Confidence.\nComputer: " + Environment.MachineName, cancellationToken);
        try { await audit.RecordAsync(AuditEventType.SettingsChanged, "Email", null, "Test email accepted by the configured provider.", cancellationToken: cancellationToken); }
        catch (Exception) { logger.LogWarning("Test email was accepted, but its audit event could not be recorded."); }
    }
    public async Task NotifyAsync(AgentJob job, AgentJobState result, CancellationToken cancellationToken = default)
    {
        try
        {
            var settings = store.Load();
            var success = result.Status == "Completed";
            if (!settings.Enabled || (success ? !settings.NotifySuccess : !settings.NotifyFailures)) return;
            await sender.SendAsync(settings, "IntegrityGuard by YSAAI - " + (success ? "job completed" : "job needs attention"),
                $"Job: {job.Name}\nFolder: {job.FolderName}\nComputer: {Environment.MachineName}\nStatus: {result.Status}\nRun started (UTC): {result.LastRun:O}\n\n{result.Message}\n\nReview IntegrityGuard job history for scanner diagnostics. Files are not attached.\n\nIntegrityGuard by YSAAI\nFile Integrity Monitoring • Vulnerability Scanning • Guided Remediation\nDetect Changes. Find Vulnerabilities. Fix with Confidence.", cancellationToken);
            await audit.RecordAsync(AuditEventType.SettingsChanged, "AgentJob", job.Id, "Email notification accepted by configured provider.", cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception)
        {
            // Keep SMTP responses/credentials out of persistent logs; notification failure never changes the scan outcome.
            logger.LogWarning("Email notification failed for Agent job {JobId}; scan results are unchanged.", job.Id);
            try { await audit.RecordAsync(AuditEventType.SettingsChanged, "AgentJob", job.Id, "Email notification failed. Check Settings > Email and send a test email.", cancellationToken: CancellationToken.None); }
            catch (Exception) { logger.LogWarning("Could not record email delivery failure for job {JobId}.", job.Id); }
        }
    }
}
