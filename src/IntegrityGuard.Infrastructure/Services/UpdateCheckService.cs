using System.Diagnostics;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Cryptography;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Updates;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class UpdateCheckService(
    HttpClient httpClient,
    IOptions<IntegrityGuardOptions> appOptions,
    IOptions<UpdateCheckOptions> updateOptions,
    ILogger<UpdateCheckService> logger) : IUpdateCheckService
{
    public string GetInstalledVersion()
    {
        var informational = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            var plus = informational.IndexOf('+', StringComparison.Ordinal);
            return plus > 0 ? informational[..plus] : informational;
        }

        return Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "0.0.0";
    }

    public async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
    {
        var installed = GetInstalledVersion();
        var options = updateOptions.Value;

        if (!options.Enabled)
        {
            return new UpdateCheckResult
            {
                InstalledVersion = installed,
                UserMessage = "Update checks are disabled in configuration."
            };
        }

        if (string.IsNullOrWhiteSpace(options.UpdateManifestUrl))
        {
            return new UpdateCheckResult
            {
                InstalledVersion = installed,
                UserMessage = "No update manifest URL is configured (IntegrityGuard:UpdateCheck:UpdateManifestUrl)."
            };
        }

        try
        {
            var manifest = await httpClient.GetFromJsonAsync<UpdateManifest>(
                options.UpdateManifestUrl,
                cancellationToken);

            if (manifest is null || string.IsNullOrWhiteSpace(manifest.LatestVersion))
            {
                return new UpdateCheckResult
                {
                    InstalledVersion = installed,
                    ErrorMessage = "Update manifest was empty or invalid."
                };
            }

            var updateAvailable = ApplicationVersionComparer.IsNewer(manifest.LatestVersion, installed);
            var belowMin = !string.IsNullOrWhiteSpace(manifest.MinSupportedVersion)
                && ApplicationVersionComparer.IsNewer(manifest.MinSupportedVersion, installed);

            var message = updateAvailable
                ? $"Version {manifest.LatestVersion} is available (you have {installed})."
                : $"You are up to date ({installed}).";

            if (belowMin)
            {
                message = $"This build ({installed}) is below the minimum supported version ({manifest.MinSupportedVersion}). Please upgrade.";
            }

            return new UpdateCheckResult
            {
                InstalledVersion = installed,
                LatestVersion = manifest.LatestVersion,
                UpdateAvailable = updateAvailable || belowMin,
                IsBelowMinimumSupported = belowMin,
                Manifest = manifest,
                UserMessage = message
            };
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Update check failed.");
            return new UpdateCheckResult
            {
                InstalledVersion = installed,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<UpdateDownloadResult> DownloadInstallerAsync(
        UpdateManifest manifest,
        IProgress<UpdateDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(manifest.DownloadUrl))
        {
            throw new InvalidOperationException("Update manifest does not include downloadUrl.");
        }

        if (string.IsNullOrWhiteSpace(manifest.Sha256))
        {
            throw new InvalidOperationException("Update manifest must include sha256 before download is allowed.");
        }

        var paths = appOptions.Value;
        Directory.CreateDirectory(paths.TempDirectory);
        var fileName = Path.GetFileName(new Uri(manifest.DownloadUrl).LocalPath);
        if (string.IsNullOrWhiteSpace(fileName) || !fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            fileName = $"IntegrityGuard-Setup-{manifest.LatestVersion}.exe";
        }

        var targetPath = Path.Combine(paths.TempDirectory, fileName);
        progress?.Report(new UpdateDownloadProgress { Message = "Downloading update…" });

        try
        {
            using var response = await httpClient.GetAsync(
                manifest.DownloadUrl,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            response.EnsureSuccessStatusCode();

            var total = response.Content.Headers.ContentLength;
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var file = File.Create(targetPath);
            var buffer = new byte[81920];
            long received = 0;
            int read;
            while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
            {
                await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                received += read;
                if (total is > 0)
                {
                    var percent = Math.Min(100, received * 100d / total.Value);
                    progress?.Report(new UpdateDownloadProgress
                    {
                        Message = $"Downloading update… {percent:0}%",
                        Percent = percent
                    });
                }
            }
        }
        catch
        {
            if (File.Exists(targetPath))
            {
                File.Delete(targetPath);
            }

            throw;
        }

        progress?.Report(new UpdateDownloadProgress { Message = "Verifying download…" });
        var hash = await ComputeSha256HexAsync(targetPath, cancellationToken);
        if (!hash.Equals(manifest.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(targetPath);
            throw new InvalidOperationException("Downloaded installer hash did not match the manifest.");
        }

        return new UpdateDownloadResult
        {
            InstallerPath = targetPath,
            ExpectedSha256 = manifest.Sha256
        };
    }

    public void LaunchInstaller(string installerPath, bool includeAgent = false)
    {
        if (!File.Exists(installerPath))
        {
            throw new FileNotFoundException("Installer not found.", installerPath);
        }

        var start = new ProcessStartInfo
        {
            FileName = installerPath,
            UseShellExecute = true
        };
        if (includeAgent)
        {
            start.ArgumentList.Add("/COMPONENTS=core,agent");
            start.ArgumentList.Add("/MERGETASKS=installagent,agentautostart");
        }
        Process.Start(start);
    }

    private static async Task<string> ComputeSha256HexAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexString(hash);
    }
}
