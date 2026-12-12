using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Services;
using IntegrityGuard.Domain.Entities;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class BaselineManifestBuilder : IBaselineManifestBuilder
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public BaselineManifest CreateManifest(Baseline baseline, IEnumerable<BaselineFile> files)
    {
        var entries = files
            .OrderBy(f => f.RelativePath, StringComparer.Ordinal)
            .Select(f => new BaselineManifestEntry
            {
                RelativePath = f.RelativePath,
                Sha256Hash = f.Sha256Hash,
                FileSize = f.FileSize,
                ModifiedUtc = f.ModifiedUtc,
                MetadataFingerprint = FileMetadataFingerprint.FromBaselineFile(f)
            })
            .ToList();

        return new BaselineManifest
        {
            BaselineId = baseline.Id,
            MonitoredTargetId = baseline.MonitoredTargetId,
            CreatedUtc = baseline.CreatedUtc,
            Files = entries
        };
    }

    public string SerializeManifest(BaselineManifest manifest)
    {
        return JsonSerializer.Serialize(manifest, SerializerOptions);
    }

    public string ComputeManifestHash(string manifestJson)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(manifestJson));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    public async Task WriteManifestAsync(string manifestPath, BaselineManifest manifest, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(manifestPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = SerializeManifest(manifest);
        await File.WriteAllTextAsync(manifestPath, json, cancellationToken);
    }

}
