using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Catalog-wide wording equivalence. Never discards task constraints or evidence.</summary>
public static class ReviewedTaskRouter
{
    private static readonly Lazy<IReadOnlyDictionary<string, string>> TopicIds = new(() =>
        ProductQuestionBank.Load().Where(t => t.Kind == "product-help").ToDictionary(t => t.Title, t => t.Id, StringComparer.Ordinal));

    private static readonly Lazy<IReadOnlyDictionary<string, string>> Titles = new(() =>
        ProductQuestionBank.Load().Where(t => t.Kind == "product-help")
            .SelectMany(t => t.Questions.Append(t.Title).Select(q => (Key: TaskKey(q), t.Title)))
            .GroupBy(p => p.Key, StringComparer.Ordinal)
            .Where(g => g.Select(p => p.Title).Distinct().Count() == 1)
            .ToDictionary(g => g.Key, g => g.First().Title, StringComparer.Ordinal));

    public static string? ResolveTitle(string question) => Titles.Value.GetValueOrDefault(TaskKey(question));

    public static string TaskKey(string question)
    {
        var text = ProductQuestionBank.NormalizeQuestion(question);
        text = Regex.Replace(text, @"^please | please$", "");
        text = Regex.Replace(text, @"^where (?:(?:can|do|should) i|to) (?:find|locate) ", "where to find ");
        text = Regex.Replace(text, @"^(?:(?:can|could|would) you (?:please )?(?:walk|guide) me through |walk me through |guide me through |i (?:would|d) like to )", "");
        // Complete leading scaffolding is interchangeable, not arbitrary stop words.
        text = Regex.Replace(text, @"^(?:(?:can|could) you (?:please )?(?:tell|show) me how to |tell me how to |show me how to |explain how to |i (?:want|need) to |how (?:do|can) i |(?:can|could|may) i (?=(?:create|delete|remove|install|configure|export|view|restore|scan|schedule|disable|enable|select|switch|open|add)\b)|how to |steps to |instructions to )", "");
        text = Regex.Replace(text, @"\bset up\b", "configure");
        text = Regex.Replace(text, @"\bsetup\b", "configure");
        return string.Join(" ", text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t is not ("a" or "an" or "the"))
            .Select(t => t switch
            {
                "baselines" => "baseline", "folders" => "folder", "directories" => "directory",
                "scans" => "scan", "jobs" => "job", "models" => "model", "reports" => "report",
                "notifications" => "notification", "profiles" => "profile", _ => t
            }));
    }

    private static readonly string[] EverydayTopicTitles =
    [
        "Getting started: what does IntegrityGuard do?",
        "How the license works: saved activation and expiry",
        "Ask yAI capabilities and privacy"
    ];

    public static IReadOnlyList<AiDocumentationSource> EverydaySources(IProductKnowledgeService knowledge) =>
        EverydayTopicTitles.Select(title => knowledge.Search(title).FirstOrDefault(s =>
                s.Title == title && s.StableId.StartsWith("ASK_AI_PRODUCT_HELP.md:", StringComparison.Ordinal)))
            .Where(s => s != null)
            .Select((s, i) => s! with { Reference = $"D{i + 1}" })
            .ToArray();

    /// <summary>
    /// Answer a single reviewed section when it contains every word of the question and leads by at least double.
    /// Otherwise offer the closest sections. Words the leading section does not contain, including a constraint or a typo, stay a choice.
    /// </summary>
    public static AiAnswerUpdate ChooseUnmatched(string question, IReadOnlyList<RankedProductSection> ranked, IProductKnowledgeService knowledge)
    {
        var lead = ranked.Count > 0 ? ranked[0] : null;
        var constrained = Regex.IsMatch(ProductQuestionBank.NormalizeQuestion(question), @"\b(not|no|without|except|fail|failed|error|cannot)\b");
        if (!constrained && lead is { CoversQuestion: true } && (ranked.Count == 1 || lead.Score >= ranked[1].Score * 2))
        {
            var cited = lead.Source with { Reference = "D1" };
            if (ReviewedProductAnswer.ForTitle(question, cited) is { } direct)
                return direct with
                {
                    Mode = AiResponseMode.Fast,
                    Stage = "Reviewed help · local model not used",
                    DecisionReason = "One reviewed section contained every word of the question and ranked ahead of the others."
                };
        }
        IReadOnlyList<AiDocumentationSource> sources = ranked.Count == 0
            ? EverydaySources(knowledge)
            : ranked.Select((section, index) => section.Source with { Reference = $"D{index + 1}" }).ToArray();
        return Clarify(question, sources);
    }

    public static AiAnswerUpdate Clarify(string question, IReadOnlyList<AiDocumentationSource> sources)
    {
        var choices = sources.Where(s => s.StableId.StartsWith("ASK_AI_PRODUCT_HELP.md:", StringComparison.Ordinal) && TopicIds.Value.ContainsKey(s.Title))
            .DistinctBy(s => s.Title).Take(3).ToArray();
        var text = choices.Length == 0
            ? "Which IntegrityGuard feature or task do you mean? Name the page and what you want to do."
            : "I couldn't confidently match your question to a reviewed procedure. Which topic do you mean?\n\n"
                + string.Join("\n", choices.Select((s, i) => $"{i + 1}. {s.Title} [{s.Reference}]"))
                + "\n\nReply with a topic number, open a source below for its instructions, or name the task and include any error message. For a question about specific scan results or a vulnerability, use Ask yAI from that selected item to attach its evidence.";
        return new(text, true, choices, ContextQuestion: question, Mode: AiResponseMode.Fast,
            Stage: "Choose a help topic · local model not used",
            DecisionReason: "No unambiguous reviewed task matched; asking for clarification.", IsClarification: true,
            HelpTopicIds: choices.Select(s => TopicIds.Value[s.Title]).ToArray());
    }
}
