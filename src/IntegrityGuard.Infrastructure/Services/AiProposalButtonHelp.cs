using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Reviewed product instructions, available even when finding evidence is attached.</summary>
public static class AiProposalButtonHelp
{
    public static bool IsTopic(ProductHelpTopic topic)=>topic.Id is "task-134" or "task-135" or "task-136" or "task-137" or "task-138" or "task-139" or "task-140";
    public static bool IsHelpAnswer(AiAnswerUpdate answer)=>answer.IsDirectDocumentation && answer.Sources?.Any(s=>s.StableId.StartsWith("button-help:",StringComparison.Ordinal))==true;
    private static readonly Lazy<IReadOnlyList<ProductHelpTopic>> Topics=new(()=>ProductQuestionBank.Load().Where(IsTopic).ToArray());
    private static readonly Lazy<HashSet<string>> ReferenceTitles=new(()=>ProductQuestionBank.Load().Where(t=>int.TryParse(t.Id.AsSpan(5),out var id) && id>=141).Select(t=>t.Title).ToHashSet(StringComparer.Ordinal));
    // Bounded conversational wording, including the user's natural "what the benefit?".
    // Extra subjects, claims and actions must not be dropped to fit this intent.
    private static bool IsBenefitQuestion(string question) => Regex.IsMatch(
        ProductQuestionBank.NormalizeQuestion(question),
        @"^(?:what(?: s| is| are)? (?:the )?(?:benefit|benefits|advantage|advantages)(?: (?:of|for) (?:it|this|that))?|how (?:does|will) (?:it|this|that) help(?: me)?|why (?:should|would) i use (?:it|this|that))$");

    public static string? ResolveTitle(string question,IReadOnlyList<AiConversationTurn>? history=null)
    {
        if(question.Contains("```",StringComparison.Ordinal) || question.Contains("<?php",StringComparison.OrdinalIgnoreCase))return null;
        var q=ProductQuestionBank.NormalizeQuestion(question);
        if(q.StartsWith("complete this fix",StringComparison.Ordinal) || q.StartsWith("revise the rejected proposal",StringComparison.Ordinal)
            || q.StartsWith("revise the same approved proposal",StringComparison.Ordinal))return null;
        var exact=ReviewedTaskRouter.ResolveTitle(question);
        if(exact!=null && Topics.Value.Any(t=>t.Title==exact))return exact;
        if(exact!=null && ReferenceTitles.Value.Contains(exact))return null;
        if(Regex.IsMatch(q,@"^(?:what|why|how|where|when|does|do|is|are|can|will|explain|help)\b") || q.Contains("button",StringComparison.Ordinal))
        {
            var named=new[]{("apply proposed fix","task-135"),("advanced validation","task-136"),("review and fix","task-140"),("choose checks","task-136"),("test proposed fix","task-137"),("repair context","task-134"),("review code comparison","task-135"),("set up validation","task-136"),("setup validation","task-136"),("validate project copy","task-137"),("revise this fix","task-138")}
                .Where(p=>q.Contains(p.Item1,StringComparison.Ordinal)).Select(p=>p.Item2).Distinct().ToArray();
            if(named.Length>0)return Topics.Value.Single(t=>t.Id==(named.Length==1?named[0]:"task-140")).Title;
        }
        if(history is not {Count:>0})return null;
        // Resolve only bounded factual follow-ups to a known button topic; never infer a code action.
        if(!IsBenefitQuestion(question) && !Regex.IsMatch(q,@"^(?:is (?:it|this|that) (?:optional|required|safe)|what (?:should|do) i (?:fill in|enter)|does (?:it|this|that) (?:run the model|use ai|change files|edit my files|apply the fix|run commands)|will it apply the fix|how do i use it|what happens when i click it|does it cost credits)$"))return null;
        var anchor=history[^1].Topic??history[^1].Question;
        // Topic is normally the canonical title. Older turns may retain the original question.
        var anchorTitle=Topics.Value.Any(t=>t.Title==anchor)?anchor:ResolveTitle(anchor);
        return Topics.Value.FirstOrDefault(t=>t.Title==anchorTitle)?.Title;
    }
    public static AiAnswerUpdate? TryAnswer(string question,IReadOnlyList<AiConversationTurn>? history=null)
    {
        var title=ResolveTitle(question,history);if(title==null)return null;
        var topic=Topics.Value.Single(t=>t.Title==title);
        var answer=IsBenefitQuestion(question)
            ? topic.Answer.Split("\n\n").First(p=>p.StartsWith("Benefit: ",StringComparison.Ordinal))["Benefit: ".Length..]
            : topic.Answer;
        return new(answer+"\n\nSources: [D1]",true,[new("D1","button-help:"+topic.Id,topic.Title,topic.Answer)],
            ContextQuestion:topic.Title,IsDirectDocumentation:true,Mode:AiResponseMode.Fast,
            Stage:"Reviewed button help · local model not used",DecisionReason:"Explaining shipped product behavior from bundled help.");
    }
}
