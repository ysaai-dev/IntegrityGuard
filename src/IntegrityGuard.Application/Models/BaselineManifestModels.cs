namespace IntegrityGuard.Application.Models;

public sealed class BaselineManifest
{
    public Guid BaselineId { get; init; }
    public Guid MonitoredTargetId { get; init; }
    public DateTime CreatedUtc { get; init; }
    public required IReadOnlyList<BaselineManifestEntry> Files { get; init; }
}

public sealed class BaselineManifestEntry
{
    public required string RelativePath { get; init; }
    public required string Sha256Hash { get; init; }
    public long FileSize { get; init; }
    public DateTime ModifiedUtc { get; init; }
    public required string MetadataFingerprint { get; init; }
}

public sealed class BaselineListItem
{
    public Guid Id { get; init; }
    public Guid MonitoredTargetId { get; init; }
    public required string TargetName { get; init; }
    public DateTime CreatedUtc { get; init; }
    public string Description { get; init; } = string.Empty;
    public int FileCount { get; init; }
    public long TotalBytes { get; init; }
    public required string ManifestHash { get; init; }
    public bool IsActive { get; init; }
    public bool HasFileCopies { get; init; }
}
