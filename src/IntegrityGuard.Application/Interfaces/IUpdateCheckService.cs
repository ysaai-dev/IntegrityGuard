using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface IUpdateCheckService
{
    string GetInstalledVersion();

    Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken = default);

    Task<UpdateDownloadResult> DownloadInstallerAsync(
        UpdateManifest manifest,
        IProgress<UpdateDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default);

    void LaunchInstaller(string installerPath, bool includeAgent = false);
}
