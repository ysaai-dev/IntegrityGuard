namespace IntegrityGuard.Application.Models;

public class AgentJob
{
    public Guid Id { get; set; }
    public Guid TargetId { get; set; }
    public string Name { get; set; } = "";
    public string FolderName { get; set; } = "";
    public string FolderPath { get; set; } = "";
    public string Source { get; set; } = "Local files";
    public Guid? FtpProfileId { get; set; }
    public string? FtpRemoteRootPath { get; set; }
    public string Schedule { get; set; } = "Daily";
    public string Time { get; set; } = "02:00";
    public int IntervalHours { get; set; } = 4;
    public bool SecurityScans { get; set; }
    public bool EmailNotification { get; set; }
    public bool Enabled { get; set; }
    public bool ScheduleReviewRequired { get; set; }
    public DateTimeOffset Revision { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class AgentJobState
{
    public string JobName { get; set; } = "";
    public string FolderName { get; set; } = "";
    public DateTimeOffset Revision { get; set; }
    public DateTimeOffset? NextRun { get; set; }
    public DateTimeOffset? LastRun { get; set; }
    public string Status { get; set; } = "Ready";
    public string Message { get; set; } = "";
    public Guid? ScanId { get; set; }
}
