using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Interfaces;

public interface IOperationService
{
    Task<OperationJob> StartOperationAsync(OperationType type, Guid? monitoredTargetId, CancellationToken cancellationToken = default);
    Task UpdateProgressAsync(Guid operationId, int filesDiscovered, int filesProcessed, string? currentFile, CancellationToken cancellationToken = default);
    Task CompleteOperationAsync(Guid operationId, OperationStatus status, string? errorMessage = null, CancellationToken cancellationToken = default);
    Task<OperationJob?> GetOperationAsync(Guid operationId, CancellationToken cancellationToken = default);
}
