using System.Security.Cryptography;
using System.Text;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;

namespace IntegrityGuard.Application.Services;

public static class FileMetadataFingerprint
{
    public static string FromBaselineFile(BaselineFile file)
        => Compute(file.Attributes, file.Owner, file.AccessControlFingerprint);

    public static string FromSnapshot(FileMetadataSnapshot snapshot)
        => Compute(snapshot.Attributes, snapshot.Owner, snapshot.AccessControlFingerprint);

    private static string Compute(string attributes, string owner, string accessControlFingerprint)
    {
        var composite = $"{attributes}|{owner}|{accessControlFingerprint}";
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(composite));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
