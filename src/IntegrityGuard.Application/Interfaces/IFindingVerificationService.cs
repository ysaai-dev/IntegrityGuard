using IntegrityGuard.Application.Models;
namespace IntegrityGuard.Application.Interfaces;
public interface IFindingVerificationService
{
    Task<string> VerifyAsync(Guid findingId, IProgress<SecurityScanProgressReport>? progress = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<string, string>> GetStatusesAsync(CancellationToken cancellationToken = default);
}
