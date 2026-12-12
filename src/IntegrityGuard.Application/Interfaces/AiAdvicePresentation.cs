namespace IntegrityGuard.Application.Interfaces;

/// <summary>UI disclosure derived from included context and application-owned check results, never answer text.</summary>
public sealed record AiAdvicePresentation(string Status, string Evidence, string Assumptions, string Checks)
{
    public string Details => $"Evidence\n{Evidence}\n\nAssumptions and missing context\n{Assumptions}\n\nVerification scope\n{Checks}";
    public string Export => $"Status: {Status}\n\n{Details}";

    public static string RecordedDependencyFix(AiFindingContext? context)
    {
        if (context is null || context.IsScan) return "";

        var fields = context.Sanitize().Fields;
        string? Recorded(string name) => fields.FirstOrDefault(f =>
            f.Name == name && !f.Value.Equals("Not recorded", StringComparison.OrdinalIgnoreCase))?.Value;

        var package = Recorded("Package");
        var fixedVersion = Recorded("Fixed version");
        if (package is null || fixedVersion is null) return "";

        var affectedVersion = Recorded("Installed version");
        var affected = affectedVersion is null ? package : $"{package} {affectedVersion}";
        return $"{affected} → {fixedVersion}\n"
            + "A manifest entry alone establishes the declared dependency version. Confirm the installed version separately, then test and rescan after updating.";
    }

    public static AiAdvicePresentation Build(AiFindingContext context, AiCodeProposalReview? proposal = null,
        bool applied = false, bool scannerRecheckPassed = false, bool sourceNeedsRefresh = false, bool proposalWithheld = false)
    {
        var fields = context.Sanitize().Fields;
        string? Get(string name) => fields.FirstOrDefault(f => f.Name == name)?.Value;
        var evidence = string.Join("\n", new[] { "Title", "Scanner", "Rule", "Vulnerability type", "Relative path", "Line" }
            .Where(name => Get(name) != null).Select(name => $"{name}: {Get(name)}"));
        if (evidence.Length == 0) evidence = "No identifying scanner fields included.";
        evidence += Get("Code excerpt") == null
            ? "\nNo code excerpt included; the affected code has not been inspected in this answer context."
            : "\nA limited code snapshot is included; it may differ from the historical scan or current disk content.";
        evidence += "\nRecorded scanner claims are not proof of exploitability.";
        var assumptions = (Get("Project details") == null ? "Framework, runtime and database details: not included."
            : "Project details: supplied in included context, not independently verified.")
            + (Get("Behavior to preserve") == null ? "\nIntended behavior: not explicitly supplied. Confirm it before changing code."
            : "\nIntended behavior: supplied in included context; confirm the proposal preserves it.")
            + "\nAny answer-specific assumptions must be reviewed before using a suggested change.";
        if (context.HasOmittedEvidence) assumptions += "\nSome included evidence was shortened; missing details remain unknown.";
        var status = sourceNeedsRefresh ? "Context changed or unavailable — verification does not cover current files"
            : applied && scannerRecheckPassed ? "Scanner recheck passed — application behavior unverified"
            : applied ? "Proposal applied — verification pending"
            : proposal?.ValidationState == AiCodeValidationState.Rejected ? "Proposed code — validation failed"
            : proposal?.NeedsCompletion == true ? "Proposed code — incomplete; not verified"
            : proposal?.ValidationState == AiCodeValidationState.ValidatedForFinding ? "Verified against specified checks — proposal copy only"
            : proposal != null ? "Proposed code — fix unverified"
            : proposalWithheld ? "Proposal withheld — no accepted code"
            : "Recommendation — suggestion only";
        var checks = proposal == null ? "This answer provides no project-test or attack-test result."
            : string.Join("\n", proposal.ValidationChecks.Select(c => $"{c.Name}: {c.StatusText} — {c.Detail}"));
        if (string.IsNullOrWhiteSpace(checks)) checks = "No validation results recorded.";
        if (applied && scannerRecheckPassed)
            checks += "\nThe linked finding was not detected in a successful scanner recheck. That recheck did not run functional or attack tests.";
        checks += "\nA completed answer, user statement, applied change or clean scan alone does not establish a verified fix or overall security.";
        return new(status, evidence, assumptions, checks);
    }
}
