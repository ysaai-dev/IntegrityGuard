namespace IntegrityGuard.Application.Interfaces;

public enum AiCodeCheckKind { SourceIntegrity, Syntax, ProjectTests, AttackRegression, TargetedRescan }
public enum AiCodeCheckStatus { NotRun, Passed, Failed }
public enum AiCodeValidationState { Proposed, PartiallyChecked, ValidatedForFinding, Rejected }
public sealed record AiCodeValidationCheck(AiCodeCheckKind Kind, AiCodeCheckStatus Status, string Detail)
{
    public string Name => Kind switch
    {
        AiCodeCheckKind.SourceIntegrity => "Source integrity",
        AiCodeCheckKind.Syntax => "Syntax / compiler checks",
        AiCodeCheckKind.ProjectTests => "Project build and functional tests",
        AiCodeCheckKind.AttackRegression => "Attack regression test",
        _ => "Targeted vulnerability rescan"
    };
    public string StatusText => Status == AiCodeCheckStatus.NotRun ? "Not run" : Status.ToString();
}

public static class AiCodeValidation
{
    public static AiCodeValidationState State(IReadOnlyList<AiCodeValidationCheck> checks)
    {
        if (checks.Any(c => c.Status == AiCodeCheckStatus.Failed)) return AiCodeValidationState.Rejected;
        // Every required check must have one unambiguous result supplied by trusted validators.
        if (Enum.GetValues<AiCodeCheckKind>().All(kind => checks.Count(c => c.Kind == kind) == 1
            && checks.Any(c => c.Kind == kind && c.Status == AiCodeCheckStatus.Passed)))
            return AiCodeValidationState.ValidatedForFinding;
        return checks.Any(c => c.Status == AiCodeCheckStatus.Passed)
            ? AiCodeValidationState.PartiallyChecked : AiCodeValidationState.Proposed;
    }
    public static string Label(AiCodeValidationState state) => state switch
    {
        AiCodeValidationState.Rejected => "Rejected — proposal needs revision",
        AiCodeValidationState.PartiallyChecked => "Partially checked — fix unverified",
        AiCodeValidationState.ValidatedForFinding => "Validated for this finding — within the tested scope",
        _ => "Proposed — validation pending"
    };
}
