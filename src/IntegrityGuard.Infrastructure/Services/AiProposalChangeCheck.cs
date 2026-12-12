using System.Text;
using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Conservative rejection checks, not a parser or proof of remediation.</summary>
public static class AiProposalChangeCheck
{
    public static string? Defect(string replacement, string original, string language, string finding = "")
    {
        var exact = AiCodeGeneration.KnownDefect(replacement, original);
        if (exact != null) return exact;
        if(AiWebFormsProposalCheck.UnchangedXssDefect(replacement,original,finding) is { } webForms)return webForms;
        if (AiBehaviorPreservation.Defect(original,replacement) is { } behaviorLoss) return behaviorLoss;
        if (AiBehaviorPreservation.InputUseDefect(original,replacement,language) is { } inputLoss) return inputLoss;
        var approvedCode = AiCodeGeneration.ExtractCode(original).Code;
        if (AiSourceLanguage.FullPhp(approvedCode, original) || AiSourceLanguage.HeaderExtension(original) is "php" or "phtml")
        {
            var beforePhp = PhpStructure(approvedCode);
            var afterPhp = PhpStructure(replacement);
            const string prepare = @"(?:->\s*prepare|\bmysqli_prepare)\s*\(";
            const string bind = @"(?:->\s*bind_param|\bmysqli_stmt_bind_param)\s*\(";
            const string direct = @"(?:\bmysqli_(?:query|multi_query|real_query)|->\s*(?:query|multi_query|real_query|exec))\s*\(";
            if (Regex.IsMatch(beforePhp, prepare, RegexOptions.IgnoreCase) && Regex.IsMatch(beforePhp, bind, RegexOptions.IgnoreCase)
                && (!Regex.IsMatch(afterPhp, prepare, RegexOptions.IgnoreCase) || !Regex.IsMatch(afterPhp, bind, RegexOptions.IgnoreCase)
                    || (!Regex.IsMatch(beforePhp, direct, RegexOptions.IgnoreCase) && Regex.IsMatch(afterPhp, direct, RegexOptions.IgnoreCase))))
                return "The proposal removes existing prepared-statement/bound-parameter protection or introduces direct SQL execution. It cannot be accepted as a fix without review of the changed data flow.";
        }
        return AiProposalSyntaxCheck.Defect(replacement, original, language, finding);
    }

    // Keep identifiers/API calls outside quoted strings and comments. This is a
    // conservative structural guard, not PHP parsing, data-flow analysis or verification.
    private static string PhpStructure(string code) => Regex.Replace(code,
        """'(?:\\.|[^'\\])*'|"(?:\\.|[^"\\])*"|//[^\r\n]*|/\*.*?\*/|#[^\r\n]*""",
        match => match.Value[0] is '\'' or '"' ? "\"\"" : " ", RegexOptions.Singleline);

}
