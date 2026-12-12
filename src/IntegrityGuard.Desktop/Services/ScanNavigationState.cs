namespace IntegrityGuard.Desktop.Services;

public sealed class ScanNavigationState
{
    public string? PendingTargetRootPath { get; set; }
    public bool PendingBaselineReview { get; set; }
    public bool PendingAddLocalFolder { get; set; }
    public Guid? PendingCreateBaselineTargetId { get; set; }
    public Guid? PendingScanId { get; set; }

    public Guid? TakePendingScanId()
    {
        var id = PendingScanId;
        PendingScanId = null;
        return id;
    }
}
