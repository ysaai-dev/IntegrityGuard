using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

public static class ReviewedProductAnswer
{
    private static readonly Lazy<IReadOnlyDictionary<string, ProductHelpTopic>> FeatureTopics = new(() =>
        ProductQuestionBank.Load().Where(t => t.Kind == "product-help").ToDictionary(t => t.Title, StringComparer.Ordinal));

    private static readonly Lazy<IReadOnlyDictionary<string, ProductHelpTopic>> Topics = new(() =>
        ProductQuestionBank.Load().Where(t => t.Kind == "product-help")
            .SelectMany(t => t.Questions.Select(q => new KeyValuePair<string, ProductHelpTopic>(MatchKey(q), t)))
            .GroupBy(p => p.Key, StringComparer.Ordinal)
            .Where(g => g.Select(p => p.Value.Id).Distinct().Count() == 1)
            .ToDictionary(g => g.Key, g => g.First().Value, StringComparer.Ordinal));

    // Controlled wording equivalence; preserve negations and extra qualifiers.
    private static string MatchKey(string question)
    {
        if (ReviewedHelpIntent.ScannerDefinitionTitle(question) is { } scannerTitle) return "scanner definition: " + scannerTitle;
        if (ReviewedHelpIntent.IsRestoreWorkflow(question)) return "restore files from baseline";
        if (ReviewedHelpIntent.IsScanResultsHelp(question)) return "reviewed scan results workflow";
        if (ReviewedHelpIntent.IsDashboardOverview(question)) return "reviewed dashboard overview";
        if (ReviewedHelpIntent.IsSmtpAlternatives(question)) return "reviewed smtp alternatives";
        var normalized = ProductQuestionBank.NormalizeQuestion(question);
        normalized = Regex.Replace(normalized, @"\bset up\b", "setup");
        normalized = Regex.Replace(normalized, @"^how (?:do|can) i ", "how to ");
        var key = string.Join(" ", normalized.Split(' ').Select(token => token switch
        {
            "baselines" => "baseline", "folders" => "folder", "scans" => "scan",
            "jobs" => "job", "profiles" => "profile", "models" => "model", "reports" => "report",
            "notifications" => "notification", "setup" or "configuring" or "configuration" => "configure",
            _ => token
        }));
        // This complete task phrase is equivalent to email/SMTP notification setup.
        // Provider-specific, troubleshooting and qualified requests do not match.
        if (Regex.IsMatch(key, @"^(?:how to )?configure (?:email|smtp)(?: notification)?$"))
            return "configure email";
        return key;
    }

    public static AiAnswerUpdate? TryGet(string question, IReadOnlyList<AiDocumentationSource> sources)
    {
        // Curated exact questions retain precedence; generic feature help uses the
        // same resolved title as retrieval, rather than depending on an alias seed.
        Topics.Value.TryGetValue(MatchKey(question), out var topic);
        if (topic == null && (ReviewedTaskRouter.ResolveTitle(question) ?? ReviewedHelpIntent.FeatureHelpTitle(question)) is { } title)
            FeatureTopics.Value.TryGetValue(title, out topic);
        if (topic == null) FeatureTopics.Value.TryGetValue(question.Trim(), out topic);
        if (topic == null) return null;
        var source = sources.FirstOrDefault(s => s.Title == topic.Title && s.StableId.StartsWith("ASK_AI_PRODUCT_HELP.md:", StringComparison.Ordinal));
        if (source == null) return null;
        return Format(question, topic, source);
    }

    public static AiAnswerUpdate? ForTitle(string question, AiDocumentationSource source) =>
        source.StableId.StartsWith("ASK_AI_PRODUCT_HELP.md:", StringComparison.Ordinal)
        && FeatureTopics.Value.TryGetValue(source.Title, out var topic) ? Format(question, topic, source) : null;

    private static AiAnswerUpdate Format(string question, ProductHelpTopic topic, AiDocumentationSource source)
    {
        var text = Regex.Replace(topic.Answer, @"(?m)^Q:[^\r\n]*(?:\r?\n)?", "").Trim();
        text = Regex.Replace(text, @"(?m)^A:\s*", "");
        return new(LocalAiAnswerText.FormatForDisplay(text) + $"\n\nSources: [{source.Reference}]", true, [source],
            ContextQuestion: question, IsDirectDocumentation: true);
    }
}
