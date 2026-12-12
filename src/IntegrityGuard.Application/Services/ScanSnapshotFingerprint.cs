using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;

namespace IntegrityGuard.Application.Services;

public static class ScanSnapshotFingerprint
{
    public static string Key(Guid scanId) => "ScanReviewSnapshot:" + scanId.ToString("N");
    public static string Compute(IEnumerable<FileMetadataSnapshot> files) => Hash(files.Select(f =>
        (f.RelativePath, f.Sha256Hash, f.FileSize, Metadata: FileMetadataFingerprint.FromSnapshot(f))));
    public static string Compute(IEnumerable<BaselineFile> files) => Hash(files.Select(f =>
        (f.RelativePath, f.Sha256Hash, f.FileSize, Metadata: FileMetadataFingerprint.FromBaselineFile(f))));
    private static string Hash(IEnumerable<(string Path, string Hash, long Size, string Metadata)> files)
    {
        var rows = files.OrderBy(f => f.Path, StringComparer.OrdinalIgnoreCase)
            .Select(f => new object[] { f.Path.ToUpperInvariant(), f.Hash.ToUpperInvariant(), f.Size, f.Metadata });
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(rows))));
    }
}
