using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Domain.Entities;

public class OperationJob
{
    public Guid Id { get; set; }
    public OperationType Type { get; set; }
    public OperationStatus Status { get; set; }
    public Guid? MonitoredTargetId { get; set; }
    public int FilesDiscovered { get; set; }
    public int FilesProcessed { get; set; }
    public string? CurrentFile { get; set; }
    public DateTime StartedUtc { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public string? ErrorMessage { get; set; }
    public int ErrorCount { get; set; }
}
