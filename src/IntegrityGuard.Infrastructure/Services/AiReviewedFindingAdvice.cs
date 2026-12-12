using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Recommendations;

namespace IntegrityGuard.Infrastructure.Services;

internal static class AiReviewedFindingAdvice
{
    public static AiAnswerUpdate Build(AiFindingContext context, bool codeRequested)
    {
        string? Field(string name) => context.Fields.FirstOrDefault(f => f.Name == name)?.Value is { } value
            && !value.Equals("Not recorded", StringComparison.OrdinalIgnoreCase) ? value : null;

        var title = Field("Title") ?? "Selected finding";
        var rule = Field("Rule");
        var message = Field("Scanner message") ?? Field("Description");
        var excerpt = Field("Code excerpt");
        var guidance = VulnerabilityGuidance.ForFinding(Field("Vulnerability type"), message, rule, title);
        var evidence = $"{Field("Scanner") ?? "The scanner"} reports {title}. [F1]"
            + (rule == null ? "" : $"\nRule: {rule}")
            + (string.IsNullOrWhiteSpace(message) || message == title ? "" : $"\nRecorded details: {message}");

        if (AiFindingPrompt.MissingEvalEvidence(context) is { } gap)
            return Answer(evidence + "\n\n" + gap);

        var recommendation = guidance?.Guidance;
        if (Field("Package") is { } package)
        {
            if (Field("Installed version") is { } recordedVersion)
                evidence += $"\nPackage version reported by the scanner: {package} {recordedVersion}. A manifest or lockfile records a declared or resolved version. Check the environment to confirm the installed version.";
            recommendation = $"Check the vendor advisory for {package}"
                + (Field("CVE") is { } cve ? $" ({cve})" : "")
                + " and confirm the installed version and affected range. Choose a supported patched version compatible with the project, update through the package manager, and refresh any lockfile."
                + (Field("Fixed version") is { } version ? $" The scanner records {version} as a fixed version. Confirm it against the advisory before upgrading." : " Look up the patched release in the advisory before choosing an upgrade target.");
        }
        else if (guidance?.Cwe == "CWE-89" && excerpt != null)
        {
            var code = AiCodeGeneration.ExtractCode(excerpt).Code;
            if (AiSourceLanguage.FullPhp(code, excerpt) && ShowsBoundPhpQuery(code))
                recommendation = "The excerpt contains a prepared query with bound values. Keep that protection. Compare the exact scanner match and scanned version with the current query before changing it.";
        }

        recommendation ??= "Review the exact rule match and the code or configuration it refers to. Consult the rule documentation and confirm the affected operation before choosing a change.";
        var next = AiFindingPrompt.HasAutomaticFix(context)
            ? "In Vulnerabilities, choose Check and apply to review the candidate change. Confirm only after checking that it fits your project."
            : "After reviewing and making any justified change, choose Verify fix to rerun the reporting scanner.";
        var scope = excerpt == null ? "The affected code was not included. Confirm the scanner match before choosing a change."
            : "The included code is a current excerpt. Compare it with the recorded scanner match and check the surrounding behavior before changing it.";
        return Answer($"Evidence\n{evidence}\n\nRecommendation\n{recommendation}\n\nWhat to check\n{scope}\n{next}"
            + (codeRequested ? "\n\nA reviewed replacement is unavailable for this excerpt. Use the recommendation to plan a manual change." : ""));
    }

    private static bool ShowsBoundPhpQuery(string code)
    {
        try { return AiPhpSyntax.HasBoundQuery(AiPhpSyntax.Parse(code)); }
        catch (InvalidDataException) { return false; }
    }

    private static AiAnswerUpdate Answer(string text) => new(text, true, Mode: AiResponseMode.Fast,
        Stage: "Reviewed finding advice · local model not used");
}
