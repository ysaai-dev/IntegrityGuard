using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface IAuditLogQueryService
{
    Task<IReadOnlyList<AuditLogEntryDto>> QueryAsync(AuditLogQuery query, CancellationToken cancellationToken = default);

    Task<PagedResult<AuditLogEntryDto>> QueryPageAsync(AuditLogQuery query, CancellationToken cancellationToken = default);
}
