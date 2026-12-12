namespace IntegrityGuard.Application.Services;

/// <summary>Review an existing automatic repair first; otherwise request a proposal. Neither route implies a write.</summary>
public enum FindingRepairVerification { StillDetected, NotDetected, Cancelled, Unverified }

public static class FindingRepairRouting
{
    public static FindingRepairVerification AfterVerification(string status) => status switch {
        "Still detected" => FindingRepairVerification.StillDetected,
        "Not detected in successful rescan" => FindingRepairVerification.NotDetected,
        "Verification cancelled - not confirmed" => FindingRepairVerification.Cancelled,
        _ => FindingRepairVerification.Unverified
    };

    public static Task OpenAsync(bool automaticFixAvailable, Func<Task> reviewAutomaticFix, Func<Task> suggestFix)
        => automaticFixAvailable ? reviewAutomaticFix() : suggestFix();

    /// <summary>
    /// A rescan before a proposal can only change the outcome when the file changed after the scanner recorded
    /// the finding. A missing or unreadable file also needs the check.
    /// </summary>
    public static bool NeedsCurrentCheck(DateTime? fileLastWriteUtc, DateTime findingsRecordedUtc)
        => fileLastWriteUtc is not { } written || written > findingsRecordedUtc;
}
