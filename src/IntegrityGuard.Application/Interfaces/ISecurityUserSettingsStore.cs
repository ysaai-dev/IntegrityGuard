namespace IntegrityGuard.Application.Interfaces;

public interface ISecurityUserSettingsStore
{
    /// <summary>Key saved in IntegrityGuard user settings on this PC, or null if none.</summary>
    string? GetDependencyCheckNvdApiKey();

    Task SaveDependencyCheckNvdApiKeyAsync(string? apiKey, CancellationToken cancellationToken = default);

    /// <summary>User override for running Dependency-Check in scans; null when unset (use appsettings).</summary>
    bool? GetEnableDependencyCheckScanner();

    Task SaveEnableDependencyCheckScannerAsync(bool enabled, CancellationToken cancellationToken = default);
}
