using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Domain.Entities;

public class RestoreOperation
{
    public Guid Id { get; set; }
    public Guid MonitoredTargetId { get; set; }
    public Guid? BaselineId { get; set; }
    public DateTime StartedUtc { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public OperationStatus Status { get; set; }
    public int FilesRequested { get; set; }
    public int FilesRestored { get; set; }
    public string RequestedBy { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public bool RemoveAddedFiles { get; set; }

    public MonitoredTarget? MonitoredTarget { get; set; }
    public Baseline? Baseline { get; set; }
    public ICollection<RestoreOperationItem> Items { get; set; } = [];
}
