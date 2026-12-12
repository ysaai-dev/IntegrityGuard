using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface IFtpSyncService
{
    Task TestConnectionAsync(FtpConnectionSettings connection, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FtpRemoteEntry>> ListDirectoryAsync(
        FtpConnectionSettings connection,
        string remotePath,
        CancellationToken cancellationToken = default);

    Task<FtpDownloadResult> DownloadAsync(
        FtpDownloadRequest request,
        IProgress<FtpDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
