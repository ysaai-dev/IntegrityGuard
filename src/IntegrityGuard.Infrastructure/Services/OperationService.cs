using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class OperationService(IntegrityGuardDbContext dbContext) : IOperationService
{
    public async Task<OperationJob> StartOperationAsync(
        OperationType type,
        Guid? monitoredTargetId,
        CancellationToken cancellationToken = default)
    {
        var job = new OperationJob
        {
            Id = Guid.NewGuid(),
            Type = type,
            Status = OperationStatus.Running,
            MonitoredTargetId = monitoredTargetId,
            StartedUtc = DateTime.UtcNow
        };

        dbContext.OperationJobs.Add(job);
        await dbContext.SaveChangesAsync(cancellationToken);
        return job;
    }

    public async Task UpdateProgressAsync(
        Guid operationId,
        int filesDiscovered,
        int filesProcessed,
        string? currentFile,
        CancellationToken cancellationToken = default)
    {
        var job = await dbContext.OperationJobs.FindAsync([operationId], cancellationToken)
            ?? throw new KeyNotFoundException($"Operation {operationId} was not found.");

        job.FilesDiscovered = filesDiscovered;
        job.FilesProcessed = filesProcessed;
        job.CurrentFile = currentFile;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task CompleteOperationAsync(
        Guid operationId,
        OperationStatus status,
        string? errorMessage = null,
        CancellationToken cancellationToken = default)
    {
        var job = await dbContext.OperationJobs.FindAsync([operationId], cancellationToken)
            ?? throw new KeyNotFoundException($"Operation {operationId} was not found.");

        job.Status = status;
        job.CompletedUtc = DateTime.UtcNow;
        job.ErrorMessage = errorMessage;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<OperationJob?> GetOperationAsync(Guid operationId, CancellationToken cancellationToken = default)
    {
        return await dbContext.OperationJobs.AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == operationId, cancellationToken);
    }
}
