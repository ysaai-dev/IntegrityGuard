using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;

namespace IntegrityGuard.Application.Interfaces;

public interface IMonitoredTargetService
{
    Task<IReadOnlyList<MonitoredTarget>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<MonitoredTarget?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MonitoredTarget> AddAsync(AddMonitoredTargetRequest request, CancellationToken cancellationToken = default);
    Task SetEnabledAsync(Guid id, bool isEnabled, CancellationToken cancellationToken = default);
    Task RenameAsync(Guid id, string name, CancellationToken cancellationToken = default);
    Task SetExclusionsAsync(Guid id, IReadOnlyList<string> patterns, CancellationToken cancellationToken = default);
    Task SetIncludeInScheduledScansAsync(Guid id, bool includeInScheduledScans, CancellationToken cancellationToken = default);
    Task RemoveAsync(Guid id, CancellationToken cancellationToken = default);
}
