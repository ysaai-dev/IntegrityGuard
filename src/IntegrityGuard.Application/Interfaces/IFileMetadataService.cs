using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface IFileMetadataService
{
    Task<FileMetadataSnapshot?> TryGetMetadataAsync(
        string monitoredRootPath,
        string fullFilePath,
        CancellationToken cancellationToken = default);
}
