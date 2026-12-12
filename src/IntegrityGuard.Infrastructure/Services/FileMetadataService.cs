using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Infrastructure.Services;

[SupportedOSPlatform("windows")]
public sealed class FileMetadataService(
    IFileHashService hashService,
    IPathSafetyService pathSafetyService) : IFileMetadataService
{
    public async Task<FileMetadataSnapshot?> TryGetMetadataAsync(
        string monitoredRootPath,
        string fullFilePath,
        CancellationToken cancellationToken = default)
    {
        var canonicalRoot = Path.GetFullPath(monitoredRootPath);
        var canonicalFile = Path.GetFullPath(fullFilePath);

        if (!pathSafetyService.IsPathUnderRoot(canonicalRoot, canonicalFile))
        {
            return null;
        }

        var fileInfo = new FileInfo(canonicalFile);
        if (!fileInfo.Exists)
        {
            return null;
        }

        var relativePath = Path.GetRelativePath(canonicalRoot, canonicalFile);
        var normalizedRelative = pathSafetyService.NormalizeRelativePath(relativePath);

        var sha256 = await hashService.ComputeSha256Async(canonicalFile, cancellationToken);

        return new FileMetadataSnapshot
        {
            RelativePath = normalizedRelative,
            FileName = fileInfo.Name,
            Extension = fileInfo.Extension,
            Sha256Hash = sha256,
            FileSize = fileInfo.Length,
            CreatedUtc = fileInfo.CreationTimeUtc,
            ModifiedUtc = fileInfo.LastWriteTimeUtc,
            Attributes = fileInfo.Attributes.ToString(),
            Owner = TryGetOwner(fileInfo),
            AccessControlFingerprint = TryGetAccessControlFingerprint(fileInfo)
        };
    }

    private static string TryGetOwner(FileInfo fileInfo)
    {
        if (!OperatingSystem.IsWindows())
        {
            return string.Empty;
        }

        try
        {
            var owner = fileInfo.GetAccessControl().GetOwner(typeof(SecurityIdentifier));
            return owner?.Value ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string TryGetAccessControlFingerprint(FileInfo fileInfo)
    {
        if (!OperatingSystem.IsWindows())
        {
            return string.Empty;
        }

        try
        {
            var security = fileInfo.GetAccessControl();
            var sddl = security.GetSecurityDescriptorSddlForm(AccessControlSections.All);
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(sddl));
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }
        catch
        {
            return string.Empty;
        }
    }
}
