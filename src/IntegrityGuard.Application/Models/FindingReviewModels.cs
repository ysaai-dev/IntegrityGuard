namespace IntegrityGuard.Application.Models;

public enum FindingReviewStatus { Open, AcceptedRisk, FalsePositive }

public sealed class FindingReviewDecision
{
    public FindingReviewStatus Status { get; set; }
    public string Reason { get; set; } = "";
    public string ReviewedBy { get; set; } = "";
    public DateTime ReviewedUtc { get; set; }
    public DateOnly? ReviewDate { get; set; }
    public string Evidence { get; set; } = "";
}

public sealed class FindingReviewEvaluation
{
    public FindingReviewDecision? Decision { get; init; }
    public bool EvidenceChanged { get; init; }
    public bool IsDue { get; init; }
    public string DisplayStatus => EvidenceChanged ? "Needs re-review" : IsDue ? "Review due" : Decision?.Status switch
    { FindingReviewStatus.AcceptedRisk => "Accepted risk", FindingReviewStatus.FalsePositive => "False positive", _ => "Open" };
    public bool IsOpen => EvidenceChanged || IsDue || Decision is null || Decision.Status == FindingReviewStatus.Open;
    public string Details => Decision is null ? "No review decision recorded." :
        $"{DisplayStatus}\n{Decision.Reason}\nReviewed by {Decision.ReviewedBy} on {Decision.ReviewedUtc.ToLocalTime():g}" +
        (Decision.ReviewDate is { } date ? $"\nReview by: {date:d}" : "") +
        (EvidenceChanged ? "\nFile or finding evidence changed; review this decision again." : "");
}

public sealed class BaselineSecurityReviewSummary
{
    public Guid? ScanId { get; init; }
    public DateTime? FindingsAsOfUtc { get; init; }
    public DateTime? IntegrityScanStartedUtc { get; init; }
    public string SourceDisplay => ScanId is null ? "" : $"Latest saved security results: {FindingsAsOfUtc?.ToLocalTime():g} (scan started {IntegrityScanStartedUtc?.ToLocalTime():g}).";
    public int Open { get; init; }
    public int AcceptedRisk { get; init; }
    public int FalsePositive { get; init; }
    public int NeedsReview { get; init; }
    public string Display => ScanId is null ? "No saved security scan results are available for this folder." :
        $"{Open} open, {AcceptedRisk} accepted risk, {FalsePositive} false positive" + (NeedsReview > 0 ? $" ({NeedsReview} due for re-review)" : "");
    public string Guidance => "Based on saved findings, not a new security scan. Open findings need a decision. Accepted risks remain vulnerabilities; a baseline does not prove this folder is secure.";
}
