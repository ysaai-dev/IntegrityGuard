namespace IntegrityGuard.Application.Interfaces;

public interface ILicenseWorkGate
{
    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> when no valid license is activated,
    /// or when an expired license is past the grace period.
    /// </summary>
    void ThrowIfNewWorkBlocked();
}
