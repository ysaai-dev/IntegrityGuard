using FluentFTP;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class FtpSyncService(
    IExclusionService exclusionService,
    IPathSafetyService pathSafetyService,
    IOptions<IntegrityGuardOptions> options,
    ILogger<FtpSyncService> logger) : IFtpSyncService
{
    public async Task TestConnectionAsync(FtpConnectionSettings connection, CancellationToken cancellationToken = default)
    {
        await using var client = CreateClient(connection);
        await client.Connect(cancellationToken);
        await client.Disconnect(cancellationToken);
    }

    public async Task<IReadOnlyList<FtpRemoteEntry>> ListDirectoryAsync(
        FtpConnectionSettings connection,
        string remotePath,
        CancellationToken cancellationToken = default)
    {
        var path = FtpPathHelper.NormalizeRemotePath(remotePath);

        await using var client = CreateClient(connection);
        await client.Connect(cancellationToken);

        var listing = await client.GetListing(path, FtpListOption.ForceList, cancellationToken);

        return listing
            .Where(i => i.Name is not ("." or ".."))
            .OrderByDescending(i => i.Type == FtpObjectType.Directory)
            .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
            .Select(i => new FtpRemoteEntry
            {
                Name = i.Name,
                FullPath = FtpPathHelper.NormalizeRemotePath(i.FullName),
                IsDirectory = i.Type == FtpObjectType.Directory,
                Size = i.Size
            })
            .ToList();
    }

    public async Task<FtpDownloadResult> DownloadAsync(
        FtpDownloadRequest request,
        IProgress<FtpDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var remoteRoot = FtpPathHelper.NormalizeRemotePath(request.RemoteRootPath);
        var localRoot = Path.GetFullPath(request.LocalRootPath);
        Directory.CreateDirectory(localRoot);

        if (pathSafetyService.IsApplicationDataPath(localRoot, options.Value.DataDirectory))
        {
            throw new InvalidOperationException("Cannot download into the IntegrityGuard application data directory.");
        }

        var exclusionPatterns = request.DownloadExclusions.ToList();
        var filesToDownload = new List<(string RemotePath, string RelativePath)>();

        await using var client = CreateClient(request.Connection);
        await client.Connect(cancellationToken);

        await CollectDownloadFilesAsync(
            client,
            remoteRoot,
            remoteRoot,
            exclusionPatterns,
            filesToDownload,
            progress,
            cancellationToken);

        var skipped = 0;
        var completed = 0;

        foreach (var (remotePath, relativePath) in filesToDownload)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var localFullPath = pathSafetyService.GetSafeFullPath(localRoot, relativePath);
            var localDirectory = Path.GetDirectoryName(localFullPath);
            if (!string.IsNullOrEmpty(localDirectory))
            {
                Directory.CreateDirectory(localDirectory);
            }

            var status = await client.DownloadFile(
                localFullPath,
                remotePath,
                FtpLocalExists.Overwrite,
                FtpVerify.None,
                token: cancellationToken);

            if (status is FtpStatus.Success or FtpStatus.Skipped)
            {
                completed++;
            }
            else
            {
                skipped++;
                logger.LogWarning("FTP download failed for {RemotePath} -> {LocalPath}: {Status}", remotePath, localFullPath, status);
            }

            progress?.Report(new FtpDownloadProgress
            {
                FilesDiscovered = filesToDownload.Count,
                FilesCompleted = completed,
                FilesSkipped = skipped,
                CurrentRelativePath = relativePath
            });
        }

        return new FtpDownloadResult
        {
            FilesDownloaded = completed,
            FilesSkipped = skipped,
            LocalRootPath = localRoot
        };
    }

    private async Task CollectDownloadFilesAsync(
        AsyncFtpClient client,
        string remoteRoot,
        string currentRemotePath,
        IReadOnlyList<string> exclusionPatterns,
        List<(string RemotePath, string RelativePath)> filesToDownload,
        IProgress<FtpDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        var currentPath = FtpPathHelper.NormalizeRemotePath(currentRemotePath);
        var relativeFromRoot = FtpPathHelper.GetRelativePath(remoteRoot, currentPath);

        if (!string.IsNullOrEmpty(relativeFromRoot)
            && exclusionService.IsExcluded(relativeFromRoot.Replace(Path.DirectorySeparatorChar, '/'), exclusionPatterns))
        {
            return;
        }

        var listing = await client.GetListing(currentPath, FtpListOption.ForceList, cancellationToken);

        foreach (var item in listing)
        {
            if (item.Name is "." or "..")
            {
                continue;
            }

            var itemPath = FtpPathHelper.CombineRemote(currentPath, item.Name);
            var relativePath = FtpPathHelper.GetRelativePath(remoteRoot, itemPath);
            var relativeForExclusion = relativePath.Replace(Path.DirectorySeparatorChar, '/');

            if (exclusionService.IsExcluded(relativeForExclusion, exclusionPatterns))
            {
                progress?.Report(new FtpDownloadProgress
                {
                    FilesDiscovered = filesToDownload.Count,
                    FilesSkipped = 1,
                    CurrentRelativePath = relativeForExclusion
                });
                continue;
            }

            if (item.Type == FtpObjectType.Directory)
            {
                await CollectDownloadFilesAsync(
                    client,
                    remoteRoot,
                    itemPath,
                    exclusionPatterns,
                    filesToDownload,
                    progress,
                    cancellationToken);
            }
            else if (item.Type == FtpObjectType.File)
            {
                filesToDownload.Add((itemPath, relativePath));
                progress?.Report(new FtpDownloadProgress
                {
                    FilesDiscovered = filesToDownload.Count,
                    FilesCompleted = 0,
                    CurrentRelativePath = relativeForExclusion
                });
            }
        }
    }

    private static AsyncFtpClient CreateClient(FtpConnectionSettings connection)
    {
        var client = new AsyncFtpClient(connection.Host, connection.Username, connection.Password, connection.Port)
        {
            Config =
            {
                DataConnectionType = connection.UsePassive ? FtpDataConnectionType.PASV : FtpDataConnectionType.PORT,
                EncryptionMode = connection.UseFtps ? FtpEncryptionMode.Explicit : FtpEncryptionMode.None,
                ValidateAnyCertificate = false
            }
        };

        return client;
    }
}
