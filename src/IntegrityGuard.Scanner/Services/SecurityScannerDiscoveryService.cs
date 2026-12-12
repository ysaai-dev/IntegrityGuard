using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Scanner.Abstractions;

namespace IntegrityGuard.Scanner.Services;

public sealed class SecurityScannerDiscoveryService(IEnumerable<ISecurityScanner> scanners)
    : ISecurityScannerDiscoveryService
{
    public async Task<IReadOnlyList<ScannerStatusItem>> GetScannerStatusesAsync(
        CancellationToken cancellationToken = default)
    {
        var scannerList = scanners.ToList();
        var detectTasks = scannerList.Select(async scanner =>
        {
            try
            {
                var availability = await scanner.DetectAsync(cancellationToken);
                return new ScannerStatusItem
                {
                    Name = availability.Name,
                    IsInstalled = availability.IsInstalled,
                    Version = availability.Version,
                    ExecutablePath = availability.ExecutablePath,
                    StatusMessage = availability.StatusMessage
                };
            }
            catch (Exception ex)
            {
                return new ScannerStatusItem
                {
                    Name = scanner.Name,
                    IsInstalled = false,
                    StatusMessage = $"Detection failed: {ex.Message}"
                };
            }
        });

        var results = await Task.WhenAll(detectTasks);

        return results
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
