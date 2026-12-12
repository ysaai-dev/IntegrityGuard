namespace IntegrityGuard.Application.Options;

public sealed class AgentScheduleOptions
{
    public const string SectionName = "IntegrityGuard:AgentSchedule"; // appsettings: IntegrityGuard:AgentSchedule

    public bool Enabled { get; set; } = true;

    /// <summary>Local time of day in 24-hour HH:mm format.</summary>
    public string DailyRunTimeLocal { get; set; } = "02:00";

    /// <summary>When true, run installed security scanners after each folder's integrity scan.</summary>
    public bool RunSecurityScanners { get; set; } = true;

    /// <summary>
    /// When true, run <c>trivy db update</c> once before the nightly batch (respects
    /// <see cref="IntegrityGuardOptions.TrivyDatabaseUpdateMinIntervalHours"/>).
    /// </summary>
    public bool UpdateTrivyDatabaseBeforeBatch { get; set; } = true;

    /// <summary>
    /// Before the batch, run <c>dependency-check --updateonly</c> when Dependency-Check scanning is enabled.
    /// Default off (slow); enable for unattended NVD refresh.
    /// </summary>
    public bool UpdateDependencyCheckDatabaseBeforeBatch { get; set; }
}
