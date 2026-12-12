namespace IntegrityGuard.Domain.Entities;

public class Baseline
{
    public Guid Id { get; set; }
    public Guid MonitoredTargetId { get; set; }
    public DateTime CreatedUtc { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int FileCount { get; set; }
    public long TotalBytes { get; set; }
    public string ManifestHash { get; set; } = string.Empty;
    public string? ManifestPath { get; set; }
    public string? StoragePath { get; set; }

    public MonitoredTarget? MonitoredTarget { get; set; }
    public ICollection<BaselineFile> Files { get; set; } = [];
    public ICollection<Scan> Scans { get; set; } = [];
    public ICollection<RestoreOperation> RestoreOperations { get; set; } = [];
}
