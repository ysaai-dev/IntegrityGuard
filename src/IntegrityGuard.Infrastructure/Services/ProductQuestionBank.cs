using System.Text.Json;
using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

public sealed record ProductHelpTopic(string Id, string Title, string Kind,
    string[] Questions, string Answer, string[] RequiredFacts);

public static class ProductQuestionBank
{
    public static IReadOnlyList<ProductHelpTopic> Load()
    {
        using var stream = typeof(ProductQuestionBank).Assembly
            .GetManifestResourceStream("IntegrityGuard.Knowledge.ASK_AI_QUESTION_BANK.json")
            ?? throw new InvalidDataException("Bundled product question bank is missing.");
        var bank = JsonSerializer.Deserialize<Bank>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Bundled product question bank is invalid.");
        if (bank.SchemaVersion != 1 || bank.Topics is not { Length: > 0 })
            throw new InvalidDataException("Unsupported product question bank version.");
        return bank.Topics;
    }

    public static string NormalizeQuestion(string question) =>
        string.Join(" ", Regex.Matches(question.ToLowerInvariant(), @"[a-z0-9]+")
            .Select(x => x.Value == "yai" ? "ai" : x.Value));

    private sealed record Bank(int SchemaVersion, ProductHelpTopic[] Topics);
}
