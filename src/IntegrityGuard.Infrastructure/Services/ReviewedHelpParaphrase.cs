using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Reviewed intent + complete known subject; unknown qualifiers remain unmatched.</summary>
public static class ReviewedHelpParaphrase
{
    public static AiAnswerUpdate? TryAnswer(string question,IProductKnowledgeService knowledge)
    {
        // Specific reviewed questions take precedence over a broader shared feature facet.
        if(ReviewedTaskRouter.ResolveTitle(question)!=null)return null;
        var text=ProductQuestionBank.NormalizeQuestion(question);
        text=Regex.Replace(text,@"^please | please$","");
        var match=Regex.Match(text,@"^(?:what (?:would|will|do) i gain from|what (?:are the benefits of|is the benefit of)|why (?:would|should) i use) (?<subject>.+)$");
        var facet="benefit";
        if(!match.Success)
        {
            match=Regex.Match(text,@"^(?:is|are) (?<subject>.+) (?:required|necessary|optional)$");
            facet="required";
        }
        if(!match.Success)return null;
        var subject=Regex.Replace(match.Groups["subject"].Value,@"^using |^the ","");
        subject=Regex.Replace(subject,@"^setting up ","set up ");
        var title=ReviewedTaskRouter.ResolveTitle(subject)??ReviewedHelpIntent.FeatureHelpTitle("what is "+subject);
        if(title==null)return null;
        var topic=ProductQuestionBank.Load().SingleOrDefault(t=>t.Title==title);
        var facets=ProductFollowUpHelp.Load().SingleOrDefault(t=>t.TopicId==topic?.Id);
        if(topic==null || facets==null || !facets.Answers.TryGetValue(facet,out var answer))return null;
        var source=knowledge.Search(title).FirstOrDefault(s=>s.Title==title && s.StableId.StartsWith("ASK_AI_PRODUCT_HELP.md:",StringComparison.Ordinal));
        if(source==null)return null;
        return new(answer+"\n\nSources: [D1]",true,[source with {Reference="D1",StableId="interface-help:"+topic.Id}],
            ContextQuestion:title,IsDirectDocumentation:true,Mode:AiResponseMode.Fast,
            Stage:"Reviewed product guidance · local model not used");
    }
}
