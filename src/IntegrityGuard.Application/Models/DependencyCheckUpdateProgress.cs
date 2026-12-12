namespace IntegrityGuard.Application.Models;

/// <summary>Live status while <c>dependency-check --updateonly</c> runs.</summary>
public sealed class DependencyCheckUpdateProgress
{
    public TimeSpan Elapsed { get; init; }

    /// <summary>0–100 when known; otherwise null (use indeterminate bar).</summary>
    public double? PercentComplete { get; init; }

    public long DataDirectoryBytes { get; init; }

    public string StatusLine { get; init; } = string.Empty;

    public string DetailLine { get; init; } = string.Empty;
}
