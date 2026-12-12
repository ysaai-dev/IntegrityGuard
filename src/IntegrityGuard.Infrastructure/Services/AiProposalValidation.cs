using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Records checks actually performed; model prose is never validation evidence.</summary>
public sealed record AiProposalValidation(string? RejectionReason, IReadOnlyList<AiCodeValidationCheck> Checks)
{
    public string Summary => string.Join(" · ", Checks.Select(c => c.Name + ": " + c.StatusText));

    public static AiProposalValidation Assess(string proposed, string original, string language, string claim = "", string? flaggedLines = null, string? vulnerabilityType = null, string? behaviorContract = null)
    {
        vulnerabilityType ??= IntegrityGuard.Application.Recommendations.VulnerabilityGuidance.ForFinding(null, null, claim)?.TypeDisplay;
        var integrity = string.IsNullOrWhiteSpace(proposed) ? "No complete replacement code was provided."
            : AiCodeGeneration.KnownDefect(proposed, original) ?? AiBehaviorPreservation.Defect(original, proposed) ?? AiBehaviorPreservation.InputUseDefect(original,proposed,language);
        var checks = new List<AiCodeValidationCheck>
        {
            new(AiCodeCheckKind.SourceIntegrity, integrity == null ? AiCodeCheckStatus.Passed : AiCodeCheckStatus.Failed,
                integrity ?? "The replacement differs from the approved excerpt and does not repeat the complete excerpt. This does not establish remediation.")
        };
        var source = AiCodeGeneration.ExtractCode(original).Code;
        var supported = AiSourceLanguage.FullPhp(source, original) || AiSourceLanguage.JavaScript(original, language);
        var behavior = integrity == null ? AiOrdinaryBehaviorCheck.Run(proposed, original) : AiOrdinaryBehaviorCheck.Outcome.NotApplicable;
        var defect = integrity
            ?? AiProposalChangeCheck.Defect(proposed, original, language, claim)
            ?? AiRepairSubstance.Defect(proposed, original, flaggedLines, vulnerabilityType, behaviorContract)
            ?? behavior.Defect;
        checks.Add(new(AiCodeCheckKind.Syntax, integrity != null ? AiCodeCheckStatus.NotRun
            : defect != null && behavior.Defect == null ? AiCodeCheckStatus.Failed : supported ? AiCodeCheckStatus.Passed : AiCodeCheckStatus.NotRun,
            integrity != null ? "Not attempted after source-integrity rejection."
                : defect != null && behavior.Defect == null ? defect
                : !supported ? "No parser is configured for this language. Generation remains available; syntax and semantics are unverified."
                : "The configured parser and limited rejection checks passed; this is not complete security or data-flow analysis."));
        checks.Add(new(AiCodeCheckKind.ProjectTests,
            !behavior.Applies ? AiCodeCheckStatus.NotRun : behavior.Defect == null ? AiCodeCheckStatus.Passed : AiCodeCheckStatus.Failed,
            !behavior.Applies ? "No project build or functional tests were executed on this proposal." : behavior.Detail));
        checks.Add(new(AiCodeCheckKind.AttackRegression, AiCodeCheckStatus.NotRun, "The reported attack scenario has not been tested against this proposal."));
        checks.Add(new(AiCodeCheckKind.TargetedRescan, AiCodeCheckStatus.NotRun, "The targeted scanner finding has not been rechecked against this proposal."));
        return new(defect, checks.AsReadOnly());
    }

    public static string RevisionQuestion(string reason) =>
        "Revise the rejected proposal for the same approved excerpt. Rejection: " + reason
        + " Provide one complete replacement that addresses the reported operation or data flow, preserves existing protections and unrelated behavior, and does not repeat the old code alongside a new version. Explain the specific change and give distinct normal and adversarial test cases. If a change is unsupported, explain why; ask only for essential missing context. Do not claim tests passed or the finding is resolved.";
}
