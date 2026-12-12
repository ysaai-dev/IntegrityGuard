namespace IntegrityGuard.Domain.Entities;

public class BaselineFile
{
    public Guid Id { get; set; }
    public Guid BaselineId { get; set; }
    public string RelativePath { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public string Sha256Hash { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime ModifiedUtc { get; set; }
    public string Attributes { get; set; } = string.Empty;
    public string Owner { get; set; } = string.Empty;
    public string AccessControlFingerprint { get; set; } = string.Empty;
    public string? BackupStoragePath { get; set; }

    public Baseline? Baseline { get; set; }
}
