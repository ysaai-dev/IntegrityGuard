namespace IntegrityGuard.Domain.Entities;

public class ScanError
{
    public Guid Id { get; set; }
    public Guid ScanId { get; set; }
    public string RelativePath { get; set; } = string.Empty;
    public string ErrorCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public Scan? Scan { get; set; }
}
