using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface ILocalAiReadinessService
{
    Task<LocalAiRuntimeStatus> CheckRuntimeAsync(CancellationToken cancellationToken);
    LocalAiHardwareStatus CheckHardware();
}
