namespace IntegrityGuard.Domain.Enums;

public enum AuditEventType
{
    ApplicationStarted = 0,
    ApplicationShutdown = 1,
    TargetAdded = 2,
    TargetRemoved = 3,
    BaselineCreated = 4,
    BaselineActivated = 5,
    BaselineDeleted = 6,
    ScanStarted = 7,
    ScanCompleted = 8,
    ScanFailed = 9,
    RestoreRequested = 10,
    RestoreCompleted = 11,
    RestoreFailed = 12,
    ScannerExecuted = 13,
    SettingsChanged = 14,
    ReportGenerated = 15,
    RemediationApplied = 16,
    RemediationFailed = 17,
    ScheduledScanBatchCompleted = 18,
    LicenseActivated = 19,
    LicenseActivationRejected = 20,
    LicenseActivationReported = 21,
    LicenseActivationReportDeferred = 22,
    FindingVerificationSkipped = 23
}
