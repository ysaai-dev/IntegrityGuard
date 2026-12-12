using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Domain.Entities;

public class RestoreOperationItem
{
    public Guid Id { get; set; }
    public Guid RestoreOperationId { get; set; }
    public string RelativePath { get; set; } = string.Empty;
    public OperationStatus Status { get; set; }
    public string? ErrorMessage { get; set; }
    public string? VerifiedHash { get; set; }

    public RestoreOperation? RestoreOperation { get; set; }
}
