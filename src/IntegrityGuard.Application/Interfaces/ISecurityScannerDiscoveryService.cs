using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface ISecurityScannerDiscoveryService
{
    Task<IReadOnlyList<ScannerStatusItem>> GetScannerStatusesAsync(
        CancellationToken cancellationToken = default);
}
