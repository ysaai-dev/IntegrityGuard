using System.Text.Json;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class LicenseActivationAudit(IServiceScopeFactory scopes, ILogger<LicenseActivationAudit> logger)
{
    public async Task<bool> RecordAsync(AuditEventType type, string? licenseId, string outcome,
        DateTime? expiresUtc = null, Guid? reportEventId = null, CancellationToken ct = default)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IntegrityGuardDbContext>();
            // Reuse the outbox event ID so a retried portal acknowledgement cannot duplicate the audit entry.
            var id = reportEventId ?? Guid.NewGuid();
            if (await db.AuditEvents.AnyAsync(x => x.Id == id, ct)) return true;
            var message = type switch
            {
                AuditEventType.LicenseActivated => "License activated on this Windows account.",
                AuditEventType.LicenseActivationRejected => "License activation rejected; the saved license was not replaced.",
                AuditEventType.LicenseActivationReported => "The portal accepted the license activation report.",
                AuditEventType.LicenseActivationReportDeferred => $"Activation report deferred ({outcome}). Pending for retry while the app is running.",
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
            db.AuditEvents.Add(new AuditEvent
            {
                Id = id, TimestampUtc = DateTime.UtcNow, EventType = type, EntityType = "License", Message = message,
                DetailsJson = JsonSerializer.Serialize(new { LicenseId = licenseId, Outcome = outcome, ExpiresUtc = expiresUtc, ReportEventId = reportEventId })
            });
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            // Audit failure must never undo a valid local activation or expose a pasted key in a log.
            logger.LogWarning("License audit entry could not be saved ({FailureType}).", ex.GetType().Name);
            return false;
        }
    }
}
