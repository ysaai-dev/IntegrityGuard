using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Interfaces;

public interface IAuditService
{
    Task RecordAsync(AuditEventType eventType, string entityType, Guid? entityId, string message, string? detailsJson = null, CancellationToken cancellationToken = default);
}
