using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface IDependencyCheckDatabaseUpdateService
{
    /// <summary>True while <c>--updateonly</c> is still running, including after the Settings page is closed.</summary>
    bool IsUpdateInProgress { get; }

    /// <summary>Latest progress snapshot for an in-progress update, if one has been reported.</summary>
    DependencyCheckUpdateProgress? CurrentUpdateProgress { get; }

    event EventHandler<DependencyCheckUpdateProgress>? UpdateProgressChanged;

    event EventHandler? UpdateCompleted;

    /// <summary>True when the CLI is on PATH/config and Java is available (does not require EnableDependencyCheckScanner).</summary>
    bool CanUpdateDatabase();

    /// <summary>Runs <c>dependency-check --updateonly</c> when the CLI and Java are available.</summary>
    Task<TrivyDatabaseUpdateResult> UpdateDatabaseAsync(
        bool force,
        IProgress<DependencyCheckUpdateProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Refreshes NVD data when due (interval + only when Dependency-Check scanning is enabled).
    /// </summary>
    Task<TrivyDatabaseUpdateResult> UpdateDatabaseIfDueAsync(CancellationToken cancellationToken = default);

    /// <summary>UTC timestamp of the last successful <c>--updateonly</c> run, if recorded on this PC.</summary>
    DateTime? GetLastSuccessfulDataUpdateUtc();
}
