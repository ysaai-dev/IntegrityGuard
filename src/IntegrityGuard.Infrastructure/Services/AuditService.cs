using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.Extensions.Logging;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class AuditService(
    IntegrityGuardDbContext dbContext,
    ILogger<AuditService> logger) : IAuditService
{
    public async Task RecordAsync(
        AuditEventType eventType,
        string entityType,
        Guid? entityId,
        string message,
        string? detailsJson = null,
        CancellationToken cancellationToken = default)
    {
        var auditEvent = new AuditEvent
        {
            Id = Guid.NewGuid(),
            TimestampUtc = DateTime.UtcNow,
            EventType = eventType,
            EntityType = entityType,
            EntityId = entityId,
            Message = message,
            DetailsJson = detailsJson
        };

        dbContext.AuditEvents.Add(auditEvent);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Audit: {EventType} - {Message}", eventType, message);
    }
}
