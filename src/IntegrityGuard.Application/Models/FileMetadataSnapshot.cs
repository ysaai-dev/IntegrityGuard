namespace IntegrityGuard.Application.Models;

public sealed class FileMetadataSnapshot
{
    public required string RelativePath { get; init; }
    public required string FileName { get; init; }
    public required string Extension { get; init; }
    public required string Sha256Hash { get; init; }
    public long FileSize { get; init; }
    public DateTime CreatedUtc { get; init; }
    public DateTime ModifiedUtc { get; init; }
    public string Attributes { get; init; } = string.Empty;
    public string Owner { get; init; } = string.Empty;
    public string AccessControlFingerprint { get; init; } = string.Empty;
}
