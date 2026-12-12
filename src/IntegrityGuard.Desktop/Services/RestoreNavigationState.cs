namespace IntegrityGuard.Desktop.Services;

public sealed class RestoreNavigationState
{
    public Guid? PendingTargetId { get; set; }
    public Guid? PendingBaselineId { get; set; }

    public PendingRestoreNavigation? TakePending()
    {
        if (PendingTargetId is null || PendingBaselineId is null)
        {
            return null;
        }

        var pending = new PendingRestoreNavigation(
            PendingTargetId.Value,
            PendingBaselineId.Value);

        PendingTargetId = null;
        PendingBaselineId = null;
        return pending;
    }
}

public sealed record PendingRestoreNavigation(
    Guid MonitoredTargetId,
    Guid BaselineId);
