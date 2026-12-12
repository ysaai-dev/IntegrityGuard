using System.Text.Json;
using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Scoped field definitions share the same resource as Desktop's information icons.</summary>
public static class AiFieldHelp
{
    private sealed record Field(string Key, string Title, string Description, string[] Aliases);
    private static readonly Lazy<IReadOnlyList<Field>> Fields = new(() =>
    {
        using var stream = typeof(ProductKnowledgeService).Assembly.GetManifestResourceStream("IntegrityGuard.Knowledge.field-help-topics.json")
            ?? throw new InvalidDataException("Bundled field help is missing.");
        var definitions = JsonSerializer.Deserialize<Dictionary<string, string>>(stream)
            ?? throw new InvalidDataException("Bundled field help is invalid.");
        return definitions.Select(p =>
        {
            var title = Regex.Replace(p.Key.Replace(".", " — "), "(?<=[a-z])(?=[A-Z])", " ");
            return new Field(p.Key, title, p.Value,
                [ProductQuestionBank.NormalizeQuestion(p.Key), ProductQuestionBank.NormalizeQuestion(title)]);
        }).ToArray();
    });

    private static Field? Resolve(string question)
    {
        var q = ProductQuestionBank.NormalizeQuestion(question);
        q = Regex.Replace(q, @"^(?:what (?:is|does)|explain|what should i enter (?:in|for)|how do i fill in) (?:the )?", "");
        q = Regex.Replace(q, @" (?:field|mean)$", "");
        var matches = Fields.Value.Where(f => f.Aliases.Contains(q, StringComparer.Ordinal)).Take(2).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }

    private static Field? ResolveForQuestion(string question, IReadOnlyList<AiConversationTurn>? history)
    {
        if(Resolve(question) is { } exact)return exact;
        if(ProductFollowUpHelp.Intent(question)==null || history is not {Count:>0})return null;
        return Fields.Value.FirstOrDefault(f=>f.Title==(history[^1].Topic??history[^1].Question));
    }
    public static string? ResolveTitle(string question,IReadOnlyList<AiConversationTurn>? history=null) => ResolveForQuestion(question,history)?.Title;
    public static bool IsHelpAnswer(AiAnswerUpdate answer) => answer.IsDirectDocumentation
        && answer.Sources?.Any(s => s.StableId.StartsWith("field-help:", StringComparison.Ordinal)) == true;

    public static AiAnswerUpdate? TryAnswer(string question,IReadOnlyList<AiConversationTurn>? history=null)
    {
        if (ReviewedTaskRouter.ResolveTitle(question) != null) return null;
        var field = ResolveForQuestion(question,history); if (field == null) return null;
        var answer=field.Description;
        if(Resolve(question)==null && ProductFollowUpHelp.Intent(question) is { } intent)
        {
            string Section(string label)=>field.Description.Split("\n\n").First(p=>p.StartsWith(label+": ",StringComparison.Ordinal))[(label.Length+2)..];
            answer=intent switch
            {
                "benefit"=>field.Description.Split("\n\n")[0],
                "required"=>Section("Requirement"),
                "example"=>Section("Example")+"\n\n"+Section("Common mistake"),
                "failure"=>Section("Common mistake")+"\n\nCheck the exact dialog message and saved state before retrying. Do not share credentials with yAI.",
                "undo"=>"You can correct a pending field value before submitting its form. If you already saved settings or started an operation, name that dialog/action: editing a field is not an undo of files already transferred or changed.",
                "disabled"=>"A field may be read-only or depend on its dialog and busy state. Name the page and visible status; this field definition does not reveal your current screen or prove why it is unavailable.",
                _=>field.Key.StartsWith("MonitoredFolder.",StringComparison.Ordinal)
                    ?"Review the Add Monitored Folder form, then choose Add Folder when ready. Baseline capture and scanning are separate steps."
                    :"Are you editing a saved profile or importing/downloading files? Saving a profile does not transfer files. Review the complete form and its intended operation before submitting."
            };
        }
        return new(field.Title + "\n\n" + answer + "\n\nSources: [D1]", true,
            [new("D1", "field-help:" + field.Key, field.Title, field.Description+"\n\n"+answer)],
            ContextQuestion: field.Title, IsDirectDocumentation: true, Mode: AiResponseMode.Fast,
            Stage: "Reviewed field help · local model not used");
    }
}
