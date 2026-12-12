using System.Text.Json;
using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

public sealed record ProductFollowUpTopic(string TopicId, string Title, string Profile, string Scope,
    Dictionary<string, string> Answers);

/// <summary>Reviewed conversational facets. Resolves only a bounded intent and the latest known task.</summary>
public static class ProductFollowUpHelp
{
    private sealed record Bank(int SchemaVersion, ProductFollowUpTopic[] Topics);
    private static readonly Lazy<IReadOnlyList<ProductHelpTopic>> Canonical = new(ProductQuestionBank.Load);
    private static readonly Lazy<IReadOnlyList<ProductFollowUpTopic>> Topics = new(() =>
    {
        using var stream = typeof(ProductFollowUpHelp).Assembly.GetManifestResourceStream("IntegrityGuard.Knowledge.ASK_AI_FOLLOW_UP_HELP.json")
            ?? throw new InvalidDataException("Bundled follow-up help is missing.");
        var bank = JsonSerializer.Deserialize<Bank>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (bank is not { SchemaVersion: 1, Topics.Length: > 0 })
            throw new InvalidDataException("Bundled follow-up help is invalid.");
        return bank.Topics;
    });
    public static IReadOnlyList<ProductFollowUpTopic> Load() => Topics.Value;
    public static bool IsHelpAnswer(AiAnswerUpdate answer) => answer.IsDirectDocumentation
        && answer.Sources?.Any(s => s.StableId.StartsWith("followup-help:", StringComparison.Ordinal)) == true
        || answer.IsClarification && answer.Stage == "Reviewed follow-up clarification · local model not used";

    public static string? Intent(string question)
    {
        var q = ProductQuestionBank.NormalizeQuestion(question);
        if (Match(@"^(?:what(?: s| is| are)? (?:the )?(?:benefit|benefits|advantage|advantages)(?: (?:of|for) (?:it|this|that))?|how (?:does|will) (?:it|this|that) help(?: me)?|why (?:should|would) i use (?:it|this|that))$")) return "benefit";
        if (Match(@"^(?:is (?:it|this|that) (?:required|optional|mandatory|necessary)|do i (?:really )?need (?:it|this|that|them)|can i skip (?:it|this|that))$")) return "required";
        if (Match(@"^(?:(?:please )?(?:give|show)(?: me)? (?:an? |some )?examples?(?: (?:of|for) (?:it|this|that))?|can you (?:give|show)(?: me)? (?:an? |some )?examples?|do you have (?:an? )?examples?|what (?:should|do) i (?:fill in|enter)|for example)$")) return "example";
        if (Match(@"^(?:what(?: s| is)? next|what (?:do|should) i do next|what happens next|what after that|then what|what is the next step)$")) return "next";
        if (Match(@"^(?:can i (?:undo|reverse)(?: (?:it|this|that))?|can (?:it|this|that) be undone|is (?:it|this|that) reversible|how do i undo (?:it|this|that))$")) return "undo";
        if (Match(@"^(?:what if (?:it|this|that) (?:fails|does not work|doesn t work)|what (?:happens|should i do) if (?:it|this|that) fails|how do i recover if (?:it|this|that) fails)$")) return "failure";
        if (Match(@"^(?:why is (?:it|this|that|the button) (?:disabled|greyed out|grayed out|unavailable|missing)|why can t i (?:click|use) (?:it|this|that)|why is (?:it|this|that) not available)$")) return "disabled";
        return null;
        bool Match(string pattern) => Regex.IsMatch(q, pattern);
    }

    private static ProductFollowUpTopic? Resolve(string question, IReadOnlyList<AiConversationTurn>? history)
    {
        var intent = Intent(question);
        if (intent == null || history is not { Count: > 0 }) return null;
        var last = history[^1];
        if (last.HelpTopicIds is { Count: > 0 }) return null; // A choice list is not a selected feature.
        var anchor = last.Topic ?? last.Question;
        var title = Canonical.Value.FirstOrDefault(t => t.Title == anchor)?.Title
            ?? ReviewedTaskRouter.ResolveTitle(anchor) ?? ReviewedHelpIntent.FeatureHelpTitle(anchor);
        if (title == null || !Canonical.Value.Any(t => t.Title == title && t.Kind == "product-help")) return null;
        return Topics.Value.FirstOrDefault(t => t.Title == title);
    }

    public static string? ResolveTitle(string question, IReadOnlyList<AiConversationTurn>? history)
        // Preserve the existing tool-specific retrieval query for callers using the general
        // conversation pipeline; TryAnswer still serves the reviewed facet with attachments.
        => Intent(question) == "required" && history is { Count: > 0 }
            && AiConversationContext.ReviewedScannerFollowUp(question, history) != null
                ? null : Resolve(question, history)?.Title;

    public static AiAnswerUpdate? TryAnswer(string question, IReadOnlyList<AiConversationTurn>? history, AiFindingContext? finding = null)
    {
        var intent = Intent(question); if (intent == null) return null;
        if (Resolve(question, history) is not { } topic)
        {
            // Unknown evidence/code topics stay on their existing route. A product-help
            // clarification must not swallow a request for an example of attached code.
            if (history is not { Count: > 0 } && finding is { Fields.Count: > 0 }) return null;
            if (history is { Count: > 0 } && history[^1].HelpTopicIds is not { Count: > 0 })
            {
                var anchor = history[^1].Topic ?? history[^1].Question;
                if (!Canonical.Value.Any(t => t.Title == anchor)
                    && ReviewedTaskRouter.ResolveTitle(anchor) == null && ReviewedHelpIntent.FeatureHelpTitle(anchor) == null)
                    return null;
            }
            return new("Which IntegrityGuard feature or button do you mean? Name the page and exact action so I can explain its requirements, effects or next step.",
                true, [], ContextQuestion: question, IsClarification: true, Mode: AiResponseMode.Fast,
                Stage: "Reviewed follow-up clarification · local model not used");
        }
        // Retain the shipped seven-button benefit response and its source identity.
        if (intent == "benefit" && Canonical.Value.Any(t => t.Id == topic.TopicId && AiProposalButtonHelp.IsTopic(t)))
            return AiProposalButtonHelp.TryAnswer(question, history);
        if (!topic.Answers.TryGetValue(intent, out var answer))
            throw new InvalidDataException("Reviewed follow-up facet is missing.");
        var text = "For " + topic.Scope + ":\n\n" + answer;
        return new(text + "\n\nSources: [D1]", true,
            [new("D1", "followup-help:" + topic.TopicId + ":" + intent, topic.Title, text)],
            ContextQuestion: topic.Title, IsDirectDocumentation: true, Mode: AiResponseMode.Fast,
            Stage: "Reviewed follow-up help · local model not used",
            DecisionReason: "Using the latest reviewed task and its scoped " + intent + " answer; no current screen or project state was inspected.");
    }
}
