using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Models;

/// <summary>
/// Options for <see cref="Interfaces.IIntegrityScanService.RunScanAsync"/>.
/// </summary>
public sealed class IntegrityScanOptions
{
    /// <summary>
    /// When null or empty, only file integrity (FIM) runs â€” no security scanners.
    /// When set, only the named installed scanners run after FIM completes.
    /// </summary>
    public IReadOnlyList<string>? SecurityScannerNamesToRun { get; init; }

    public string? AgentJobName { get; init; }

    public ScanTriggerSource TriggerSource { get; init; } = ScanTriggerSource.Manual;
}
