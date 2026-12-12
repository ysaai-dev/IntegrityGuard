namespace IntegrityGuard.Application.Interfaces;

/// <summary>
/// Future hook for external remediation systems (ticketing, SOAR, vendor APIs).
/// Phase 13 defines the contract only; no providers are registered yet.
/// </summary>
public interface IRemediationProvider
{
    string ProviderId { get; }

    string DisplayName { get; }
}
