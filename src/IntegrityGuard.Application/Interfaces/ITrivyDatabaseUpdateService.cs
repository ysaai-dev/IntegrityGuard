using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface ITrivyDatabaseUpdateService
{
    /// <summary>Runs <c>trivy db update</c> when Trivy is installed.</summary>
    Task<TrivyDatabaseUpdateResult> UpdateDatabaseAsync(
        bool force,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Refreshes the database when the last successful update is older than
    /// <see cref="Options.IntegrityGuardOptions.TrivyDatabaseUpdateMinIntervalHours"/>.
    /// </summary>
    Task<TrivyDatabaseUpdateResult> UpdateDatabaseIfDueAsync(CancellationToken cancellationToken = default);

    /// <summary>UTC timestamp of the last successful <c>trivy db update</c>, if recorded on this PC.</summary>
    DateTime? GetLastSuccessfulDataUpdateUtc();
}
