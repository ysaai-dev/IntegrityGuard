using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

public sealed record AiValidationResultRow(string Name,string Status,string Detail,string NextAction);
public static class AiValidationPresentation
{
    public static IReadOnlyList<AiValidationResultRow> Rows(IReadOnlyList<AiCodeValidationCheck> checks)=>Enum.GetValues<AiCodeCheckKind>().Select(kind=>
    {
        var matches=checks.Where(c=>c.Kind==kind).ToArray();
        var check=matches.Length==1?matches[0]:new(kind,AiCodeCheckStatus.NotRun,matches.Length==0?"No result was recorded.":"Conflicting results need a fresh validation run.");
        var next=check.Status==AiCodeCheckStatus.NotRun?kind switch
        {
            AiCodeCheckKind.SourceIntegrity=>"Recheck the approved source and replacement before relying on this proposal.",
            AiCodeCheckKind.Syntax=>"Choose an installed project compiler/linter in Choose checks…, then run Test proposed fix….",
            AiCodeCheckKind.ProjectTests=>"Select meaningful normal/failure tests in Choose checks…, then run them on the project copy.",
            AiCodeCheckKind.AttackRegression=>"Configure an attack test that reproduces on the original and proves blocking on the candidate.",
            _=>"Configure the reporting scanner for the affected rule/file, then inspect a fresh result."
        }:check.Status==AiCodeCheckStatus.Passed?"Passed within the stated check scope; changed code needs fresh evidence.":kind switch
        {
            AiCodeCheckKind.SourceIntegrity=>"Review the source mismatch or rejected replacement; refresh the snapshot or revise the proposal.",
            AiCodeCheckKind.Syntax=>"Select the project's compiler/linter and correct the reported syntax or build failure.",
            AiCodeCheckKind.ProjectTests=>"Configure meaningful normal/failure assertions; inspect original and candidate output when comparison is enabled.",
            AiCodeCheckKind.AttackRegression=>"Reproduce the original attack, then assert it is blocked on the candidate. A crash is not success.",
            _=>"Run the reporting scanner for the affected rule/file and inspect its current result."
        };
        return new AiValidationResultRow(check.Name,check.StatusText,check.Detail,next);
    }).ToArray();
    public static string Outcome(IReadOnlyList<AiCodeValidationCheck> checks)
    {
        var rows=Rows(checks);
        var build=rows[(int)AiCodeCheckKind.Syntax];var tests=rows[(int)AiCodeCheckKind.ProjectTests];
        var attack=rows[(int)AiCodeCheckKind.AttackRegression];var rescan=rows[(int)AiCodeCheckKind.TargetedRescan];
        var security=attack.Status=="Passed" && rescan.Status=="Passed"
            ? "Attack test and targeted rescan passed within their tested scope."
            : attack.Status=="Failed" || rescan.Status=="Failed"
                ? "Security fix not verified: a security check failed."
                : "Security fix not verified: " + string.Join(" and ",new[]{attack.Status!="Passed"?"attack test has not passed":null,rescan.Status!="Passed"?"targeted rescan has not passed":null}.Where(s=>s!=null)) + ".";
        return (rows[(int)AiCodeCheckKind.SourceIntegrity].Status=="Passed"?"":"Approved source check: "+rows[(int)AiCodeCheckKind.SourceIntegrity].Status+". ") + $"Build/syntax: {build.Status}. Existing tests: {tests.Status}. {security}";
    }
    public static string NextStep(IReadOnlyList<AiCodeValidationCheck> checks)
    {
        if(AiCodeValidation.State(checks)==AiCodeValidationState.ValidatedForFinding)return "All configured required checks passed within their tested scope. Review the replacement before applying it; this is not whole-application safety.";
        var failed=checks.FirstOrDefault(c=>c.Status==AiCodeCheckStatus.Failed);
        var rows=Rows(checks);
        return failed!=null?rows.First(r=>r.Name==failed.Name).NextAction:rows.First(r=>r.Status!="Passed").NextAction;
    }
}
