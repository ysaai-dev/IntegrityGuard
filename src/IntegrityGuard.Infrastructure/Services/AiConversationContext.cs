using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Infrastructure.Services;

public static class AiConversationContext
{
    private static bool HasTopic(string question) => Regex.IsMatch(question,
        @"\b(baselines?|folders?|director(?:y|ies)|scans?|licen[cs]\w*|email|smtp|agent|jobs?|restore|models?|ollama|ftp|github|uploads?|vulnerabilit\w*|findings?|selected file|reports?|dashboard|audit|semgrep|trivy|dependency[- ]?check|sql|injection|php|xss)\b", RegexOptions.IgnoreCase);
    public static bool IsObjectlessAction(string question) => Regex.IsMatch(question.Trim(),
        @"^(?:how\s+(?:(?:do|can|should)\s+i\s+|to\s+)?)?(?:delete|remove|edit|disable|enable)(?:\s+(?:it|that|this|them))?[?!.\s]*$", RegexOptions.IgnoreCase);
    public static IReadOnlyList<AiConversationTurn> Bound(IReadOnlyList<AiConversationTurn>? history)
    {
        var session = new AiConversationSession();
        foreach (var turn in history?.TakeLast(2) ?? []) session.Add(turn.Question, turn.Answer, turn.Topic, turn.HelpTopicIds);
        return session.Snapshot();
    }

    // Only a resolved follow-up needs old answers. Standalone questions start fresh.
    public static bool NeedsHistory(string question, IReadOnlyList<AiConversationTurn> history) =>
        (history.Count > 0 && (question.StartsWith("Complete this fix for the same approved excerpt.", StringComparison.Ordinal)
            || question.StartsWith("Revise the rejected proposal for the same approved excerpt.", StringComparison.Ordinal)
            || question.StartsWith("Revise the same approved proposal using these", StringComparison.Ordinal)))
        || IsHelpChoice(question, history) || RetrievalQuestion(question, history) != question;

    public static IReadOnlyList<AiConversationTurn> ForQuestion(string question, IReadOnlyList<AiConversationTurn>? history)
    {
        var recent = Bound(history);
        return NeedsHistory(question, recent) ? recent : [];
    }

    public static bool IsScannerRequirementFollowUp(string question) => Regex.IsMatch(
        ProductQuestionBank.NormalizeQuestion(question), @"^(?:do i need (?:it|this|that|them)|is (?:it|this|that) required|should i (?:use|install) (?:it|this|that))$");

    public static string? ReviewedScannerFollowUp(string question, IReadOnlyList<AiConversationTurn> history)
    {
        if (!IsScannerRequirementFollowUp(question) || history.Count == 0) return null;
        var anchor = history[^1].Topic ?? history[^1].Question;
        var tools = Regex.Matches(anchor, @"\b(?:dependency[- ]?check|semgrep|trivy)\b", RegexOptions.IgnoreCase)
            .Select(m => m.Value.ToLowerInvariant().Replace(" ", "-").Replace("dependencycheck", "dependency-check")).Distinct().ToArray();
        return tools.Length == 1 ? "do i need " + tools[0] : null;
    }

    public static string? ReviewedTaskFollowUp(string question, IReadOnlyList<AiConversationTurn> history)
    {
        if (ReviewedScannerFollowUp(question, history) is { } required) return required;
        if (history.Count == 0) return null;
        var task = Regex.Match(ProductQuestionBank.NormalizeQuestion(question),
            @"^(?:how (?:to|do i|can i) )?(?<action>install|set up|setup|configure|use|read|view|understand|interpret) (?:it|this|that|them)$");
        if (!task.Success) return null;
        var anchor = history[^1].Topic ?? history[^1].Question;
        var subjects = Regex.Matches(anchor,
            @"\b(?:dependency[- ]?check|semgrep|trivy|scan results|dashboard|monitored folders|reports|email|smtp|baseline)\b", RegexOptions.IgnoreCase)
            .Select(m => ProductQuestionBank.NormalizeQuestion(m.Value)).Distinct().ToArray();
        if (subjects.Length != 1) return null;
        var resolved = task.Groups["action"].Value + " " + subjects[0];
        return (ReviewedTaskRouter.ResolveTitle(resolved) ?? ReviewedHelpIntent.FeatureHelpTitle(resolved)) != null ? resolved : null;
    }

    public static bool IsHelpChoice(string question, IReadOnlyList<AiConversationTurn> history) =>
        history.Count > 0 && history[^1].HelpTopicIds is { Count: > 0 }
        && Regex.IsMatch(question.Trim(), @"^(?:(?:option|topic|number)\s+)?[0-9]{1,2}[.)]?$", RegexOptions.IgnoreCase);

    public static string RetrievalQuestion(string question, IReadOnlyList<AiConversationTurn> history)
    {
        if (history.Count == 0) return question;
        if(AiFieldHelp.ResolveTitle(question,history) is { } fieldTitle)return fieldTitle;
        if(ProductFollowUpHelp.ResolveTitle(question,history) is { } followUpTitle)return followUpTitle;
        if(AiProposalButtonHelp.ResolveTitle(question,history) is { } buttonTitle)return buttonTitle;
        if (IsHelpChoice(question, history))
        {
            var number = int.Parse(Regex.Match(question, @"[0-9]+").Value);
            var ids = history[^1].HelpTopicIds!;
            if (number > 0 && number <= ids.Count)
                return ProductQuestionBank.Load().FirstOrDefault(t => t.Id == ids[number - 1] && t.Kind == "product-help")?.Title ?? question;
            return question;
        }
        if (ReviewedTaskFollowUp(question, history) is { } reviewed) return reviewed;
        // Explicit product topics start a fresh retrieval. Vague follow-ups retain
        // the previous question's topic; this is a lexical bridge, not semantic search.
        if (ReviewedTaskRouter.ResolveTitle(question) is not null
            || ReviewedHelpIntent.FeatureHelpTitle(question) is not null
            || HasTopic(question))
            return question;
        var anchor = history[^1].Topic ?? (history.LastOrDefault(t => HasTopic(t.Question)) ?? history[^1]).Question;
        if (IsObjectlessAction(question))
        {
            var topic = Regex.Match(anchor, @"\b(baselines?|monitored folders?|folders?|jobs?|models?|reports?|scans?)\b", RegexOptions.IgnoreCase);
            var action = Regex.Match(question, @"\b(delete|remove|edit|disable|enable)\b", RegexOptions.IgnoreCase);
            return topic.Success ? $"how to {action.Value} {topic.Value}" : question;
        }
        var followUp = Regex.IsMatch(question, @"\b(it|that|this|those|them|there|again|next|more|examples?|sample|demonstrate|explain|elaborate)\b|\bnew key\b|\bwhere do i\b|\bthe service\b", RegexOptions.IgnoreCase);
        return followUp && question.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 14
            ? anchor + " " + question : question;
    }

    public static string EvidenceOnlyHistory(IReadOnlyList<AiConversationTurn> history) =>
        System.Text.Json.JsonSerializer.Serialize(history.Select(t => new
        {
            question = t.Question,
            topic = t.Topic,
            answer = Regex.Replace(t.Answer, @"\[[DF]\d+\]", "")
        }));
}
