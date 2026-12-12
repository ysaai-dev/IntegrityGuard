using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Domain.Entities;

public class FileChange
{
    public Guid Id { get; set; }
    public Guid ScanId { get; set; }
    public string RelativePath { get; set; } = string.Empty;
    public string? PreviousRelativePath { get; set; }
    public FileChangeType ChangeType { get; set; }
    public string? BaselineHash { get; set; }
    public string? CurrentHash { get; set; }
    public long? BaselineSize { get; set; }
    public long? CurrentSize { get; set; }
    public DateTime? BaselineModifiedUtc { get; set; }
    public DateTime? CurrentModifiedUtc { get; set; }
    public string? DiffText { get; set; }
    public Severity Severity { get; set; } = Severity.Informational;
    public bool IsReviewed { get; set; }

    public Scan? Scan { get; set; }
}
