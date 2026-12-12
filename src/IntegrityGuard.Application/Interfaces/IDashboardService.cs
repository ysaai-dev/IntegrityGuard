using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummary> GetSummaryAsync(CancellationToken cancellationToken = default);
}
