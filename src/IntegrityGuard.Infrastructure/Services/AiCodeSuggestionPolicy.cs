using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

public static class AiCodeSuggestionPolicy
{
    public const int AnswerLimit = 12000;
    public static bool IsExplicitlyRequested(string question, AiFindingContext? context) => IsRequested(question, context)
        && Regex.IsMatch(ProductQuestionBank.NormalizeQuestion(question),
            @"\b(?:replacement (?:code|block)|(?:show|write|generate|provide|propose) (?:the |a |some )?(?:fixed |updated |replacement )?code|(?:show|provide|propose) (?:a |the )?(?:complete )?replacement|(?:show|write|provide) (?:a |the )?patch)\b");
    public static bool IsRequested(string question, AiFindingContext? context)
    {
        var text = ProductQuestionBank.NormalizeQuestion(question);
        if (Regex.IsMatch(text, @"\b(?:(?:do not|don t) (?:generate|write|show|provide)|no) (?:replacement )?code\b")) return false;
        return context?.Fields.Any(f => f.Name == "Code excerpt" && !string.IsNullOrWhiteSpace(f.Value)) == true
            && Regex.IsMatch(question, @"\b(fix|repair|patch|replace\w*|show|examples?|suggest\w*|how)\b", RegexOptions.IgnoreCase);
    }

    public static bool HasCompleteCodeBlocks(string answer) =>
        Regex.Matches(answer, @"(?m)^\s*```").Count % 2 == 0;

    // Presence checks only: never a security or executable-correctness verdict.
    public static AiCodeProposalReview Review(string answer, AiFindingContext context, string? replacementCode = null, string? language = null)
    {
        var original = context.Fields.FirstOrDefault(f => f.Name == "Code excerpt")?.Value ?? "";
        var blocks = Regex.Matches(answer, @"(?ms)^\s*```[^\r\n]*\r?\n(?<code>.*?)^\s*```");
        var code = replacementCode ?? string.Join("\n\n", blocks.Select(m => m.Groups["code"].Value.TrimEnd('\r', '\n')));
        var prose = Regex.Replace(answer, @"(?ms)^\s*```[^\r\n]*\r?\n.*?^\s*```", "");
        var missing = new List<string>();
        if (code.Length == 0) missing.Add("replacement code in a fenced block");
        if (!Regex.IsMatch(prose, @"\b(replace|replacement|affected (?:lines|block))\b", RegexOptions.IgnoreCase))
            missing.Add("which original lines or block to replace");
        if (!Regex.IsMatch(prose, @"\btest\w*\b", RegexOptions.IgnoreCase)) missing.Add("functional test steps");
        if (!prose.Contains("Verify fix", StringComparison.OrdinalIgnoreCase)) missing.Add("Verify fix guidance");
        var question = "Complete this fix for the same approved excerpt. Return one complete replacement block, a brief explanation of what it replaces, and short test steps plus Verify fix. Address these missing pieces: "
            + (missing.Count > 0 ? string.Join("; ", missing) : "review the previous proposal for defects or omissions") + ". Preserve the original language, APIs and behavior. Do not invent unseen code.";
        var validation = AiProposalValidation.Assess(code, original, language ?? "",
            string.Join("\n", context.Fields.Where(f => f.Name is "Title" or "Rule" or "Description" or "Vulnerability type").Select(f => f.Value)),
            context.Fields.FirstOrDefault(f => f.Name == "Flagged lines")?.Value ?? context.Fields.FirstOrDefault(f => f.Name == "Line")?.Value,
            context.Fields.FirstOrDefault(f => f.Name == "Vulnerability type")?.Value);
        if (validation.RejectionReason != null) missing.Add(validation.RejectionReason);
        return new(original, code, missing.AsReadOnly(), question)
        { ValidationSummary = validation.Summary, ValidationChecks = validation.Checks };
    }

}
