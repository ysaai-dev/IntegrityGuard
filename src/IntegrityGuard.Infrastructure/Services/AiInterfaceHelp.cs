using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Exact reviewed interface help stays product help even with attached scanner evidence.</summary>
public static class AiInterfaceHelp
{
    private static readonly Lazy<IReadOnlyDictionary<string, ProductHelpTopic>> Topics = new(() =>
        ProductQuestionBank.Load().Where(t => t.Kind == "product-help").ToDictionary(t => t.Title, StringComparer.Ordinal));

    public static bool IsHelpAnswer(AiAnswerUpdate answer) => answer.IsDirectDocumentation
        && answer.Sources?.Any(s => s.StableId.StartsWith("interface-help:", StringComparison.Ordinal)) == true;

    public static AiAnswerUpdate? TryAnswer(string question, IProductKnowledgeService knowledge)
    {
        // No fuzzy detection: retain qualifiers, negation and supplied code. Ordinary finding/code
        // requests continue through their evidence-aware route. New error answers explain scope,
        // not the cause or state of a particular user's run.
        var title = ReviewedTaskRouter.ResolveTitle(question);
        if (title == null || !Topics.Value.TryGetValue(title, out var topic)) return null;
        var addedReference = int.TryParse(topic.Id.AsSpan(5), out var id) && (id >= 141 || id is 27 or 76 or 130 or 131);
        if (!addedReference && !Regex.IsMatch(question,
                @"\b(button|control|page|tab|field|settings|columns|checkbox|greyed|disabled|dialog|export excel)\b",
                RegexOptions.IgnoreCase)) return null;
        var source = knowledge.Search(question).FirstOrDefault(s => s.Title == title
            && s.StableId.StartsWith("ASK_AI_PRODUCT_HELP.md:", StringComparison.Ordinal));
        if (source == null) return null;
        return new(LocalAiAnswerText.FormatForDisplay(topic.Answer) + "\n\nSources: [D1]", true,
            [source with { Reference = "D1", StableId = "interface-help:" + topic.Id }],
            ContextQuestion: topic.Title, IsDirectDocumentation: true, Mode: AiResponseMode.Fast,
            Stage: "Reviewed interface help · local model not used",
            DecisionReason: "Explaining documented controls and recovery; not analysing attached code.");
    }
}
