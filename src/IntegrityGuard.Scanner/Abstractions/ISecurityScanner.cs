using IntegrityGuard.Scanner.Models;

namespace IntegrityGuard.Scanner.Abstractions;

public interface ISecurityScanner
{
    string Name { get; }
    Task<ScannerAvailability> DetectAsync(CancellationToken cancellationToken = default);
    Task<SecurityScanResult> ScanAsync(SecurityScanContext context, CancellationToken cancellationToken = default);
}
