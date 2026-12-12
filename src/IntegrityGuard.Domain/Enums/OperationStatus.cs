namespace IntegrityGuard.Domain.Enums;

public enum OperationStatus
{
    Queued = 0,
    Running = 1,
    Completed = 2,
    Failed = 3,
    Cancelled = 4
}
