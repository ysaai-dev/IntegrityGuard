using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Domain.Entities;

public class AuditEvent
{
    public Guid Id { get; set; }
    public DateTime TimestampUtc { get; set; }
    public AuditEventType EventType { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? DetailsJson { get; set; }
}
