using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Desktop.Helpers;

public static class AuditEventDisplayNames
{
    private static readonly IReadOnlyDictionary<AuditEventType, string> Labels =
        new Dictionary<AuditEventType, string>
        {
            [AuditEventType.ApplicationStarted] = "Application started",
            [AuditEventType.ApplicationShutdown] = "Application shutdown",
            [AuditEventType.TargetAdded] = "Monitored folder added",
            [AuditEventType.TargetRemoved] = "Monitored folder removed",
            [AuditEventType.BaselineCreated] = "Baseline created",
            [AuditEventType.BaselineActivated] = "Baseline activated",
            [AuditEventType.BaselineDeleted] = "Baseline deleted",
            [AuditEventType.ScanStarted] = "Scan started",
            [AuditEventType.ScanCompleted] = "Scan completed",
            [AuditEventType.ScanFailed] = "Scan failed",
            [AuditEventType.RestoreRequested] = "Restore requested",
            [AuditEventType.RestoreCompleted] = "Restore completed",
            [AuditEventType.RestoreFailed] = "Restore failed",
            [AuditEventType.ScannerExecuted] = "Security scanner run",
            [AuditEventType.SettingsChanged] = "Settings changed",
            [AuditEventType.ReportGenerated] = "Report generated",
            [AuditEventType.RemediationApplied] = "Finding fix applied",
            [AuditEventType.RemediationFailed] = "Finding fix failed",
            [AuditEventType.ScheduledScanBatchCompleted] = "Scheduled scan batch",
            [AuditEventType.LicenseActivated] = "License activated",
            [AuditEventType.LicenseActivationRejected] = "License activation rejected",
            [AuditEventType.LicenseActivationReported] = "Activation reported to portal",
            [AuditEventType.LicenseActivationReportDeferred] = "Activation report deferred"
        };

    public static string Get(AuditEventType eventType) =>
        Labels.TryGetValue(eventType, out var label) ? label : eventType.ToString();
}
