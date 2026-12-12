using System.Text.RegularExpressions;
using System.Text.Json;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

public sealed record ProductKnowledgeDocument(string Name, string Text);

/// <summary>One product-help section ranked for an unmatched question. <see cref="CoversQuestion"/> is true when every question word appears in that section.</summary>
public sealed record RankedProductSection(AiDocumentationSource Source, double Score, bool CoversQuestion);

/// <summary>Searches allowlisted, compiled product docs. Never reads scans, settings or arbitrary files.</summary>
public sealed class ProductKnowledgeService : IProductKnowledgeService
{
    private readonly IReadOnlyList<AiDocumentationSource> _chunks;
    private readonly IReadOnlyDictionary<string, string> _questionTitles;
    private sealed record SearchEntry(AiDocumentationSource Source, HashSet<string> Title, HashSet<string> Text);
    private sealed record IndexData(IReadOnlyList<AiDocumentationSource> Chunks, IReadOnlyList<SearchEntry> Entries,
        IReadOnlyDictionary<string, string> Questions);
    private readonly IReadOnlyList<SearchEntry> _entries;
    private static readonly Lazy<IndexData> BundledIndex = new(() => BuildIndex(LoadDocuments()));
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    { "the", "and", "how", "what", "does", "with", "that", "this", "can", "for", "are", "have", "from", "about", "please", "would", "could", "should", "you", "your", "our", "will", "when", "where", "why", "not", "any", "help", "tell", "using" };

    public ProductKnowledgeService() : this(BundledIndex.Value) { }

    private ProductKnowledgeService(IndexData index)
    { _chunks = index.Chunks; _entries = index.Entries; _questionTitles = index.Questions; }

    private static IndexData BuildIndex(IEnumerable<ProductKnowledgeDocument> documents)
    {
        var chunks = new List<AiDocumentationSource>();
        foreach (var doc in documents)
        {
            var sectionIndex = 0;
            foreach (var section in Regex.Split(doc.Text, @"(?m)(?=^## )"))
            {
                if (string.IsNullOrWhiteSpace(section)) continue;
                var title = section.Split('\n')[0].Trim().TrimStart('#').Trim();
                var index = sectionIndex++;
                // Reviewed task answers must stay intact; slicing can hide a
                // limitation or verification boundary from an exact help query.
                if (doc.Name == "ASK_AI_PRODUCT_HELP.md")
                {
                    chunks.Add(new("", $"{doc.Name}:{index}:0", title, section));
                    continue;
                }
                for (var offset = 0; offset < section.Length; offset += 1800)
                    chunks.Add(new("", $"{doc.Name}:{index}:{offset / 1800}", title,
                        section.Substring(offset, Math.Min(1800, section.Length - offset))));
            }
        }
        var questions = ProductQuestionBank.Load().SelectMany(topic => topic.Questions
            .Select(question => new KeyValuePair<string, string>(ProductQuestionBank.NormalizeQuestion(question), topic.Title)))
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        foreach (var topic in ProductQuestionBank.Load())
        {
            var title = ProductQuestionBank.NormalizeQuestion(topic.Title);
            if (!questions.ContainsKey(title)) questions.Add(title, topic.Title);
        }
        return new(chunks, chunks.Select(c => new SearchEntry(c, Tokens(c.Title), Tokens(c.Text))).ToArray(), questions);
    }

    private static readonly HashSet<string> RankStopWords = new(StringComparer.Ordinal)
    { "explain", "detail", "information", "mean", "means", "really", "just", "specifically", "exactly", "currently", "page" };

    /// <summary>Best product-help sections for an unmatched question. Common words weigh less than words that appear in few sections.</summary>
    public IReadOnlyList<RankedProductSection> RankProductHelp(string question)
    {
        var tokens = Tokens(question);
        tokens.ExceptWith(RankStopWords);
        if (tokens.Count == 0) return [];
        var sections = _entries
            .Where(entry => entry.Source.StableId.StartsWith("ASK_AI_PRODUCT_HELP.md:", StringComparison.Ordinal))
            .GroupBy(entry => entry.Source.Title, StringComparer.Ordinal)
            .ToArray();
        var frequency = tokens.ToDictionary(token => token, token => sections.Count(group =>
            group.Any(entry => entry.Title.Contains(token) || entry.Text.Contains(token))), StringComparer.Ordinal);
        var titleFrequency = tokens.ToDictionary(token => token, token => sections.Count(group =>
            group.Any(entry => entry.Title.Contains(token))), StringComparer.Ordinal);
        var known = frequency.Where(pair => pair.Value > 0).Select(pair => pair.Key).ToArray();
        if (known.Length == 0) return [];
        var titled = known.Where(token => titleFrequency[token] > 0).ToArray();
        // A word that never appears in a heading is the specific subject. A heading word such as "create" must not hide it.
        var bodyOnly = known.Where(token => titleFrequency[token] == 0).ToArray();
        var rarestBody = bodyOnly.Length > 0 ? bodyOnly.Min(token => frequency[token]) : 0;
        return sections
            .Select(group =>
            {
                var present = known.Where(token => group.Any(entry => entry.Title.Contains(token) || entry.Text.Contains(token))).ToArray();
                var kept = bodyOnly.Length > 0
                    ? bodyOnly.Any(token => frequency[token] == rarestBody && group.Any(entry => entry.Title.Contains(token) || entry.Text.Contains(token)))
                    : titled.Any(token => group.Any(entry => entry.Title.Contains(token)));
                if (present.Length == 0 || !kept)
                    return ((RankedProductSection Rank, int Focus)?)null;
                double score = 0;
                foreach (var token in present)
                {
                    var weight = 1d / frequency[token];
                    var inTitle = group.Any(entry => entry.Title.Contains(token));
                    score += inTitle ? weight * 2 : weight;
                }
                var source = group.OrderBy(entry => entry.Source.StableId, StringComparer.Ordinal).First().Source;
                var focus = FocusOnRarestTerms(group, bodyOnly, frequency, rarestBody);
                return (Rank: new RankedProductSection(source, score, present.Length == known.Length), Focus: focus);
            })
            .Where(section => section != null)
            .Select(section => section!.Value)
            .OrderByDescending(section => section.Rank.Score)
            .ThenByDescending(section => section.Focus)
            .ThenBy(section => section.Rank.Source.Title, StringComparer.Ordinal)
            .Take(3).Select(section => section.Rank).ToArray();
    }

    /// <summary>Equal inverse-frequency scores stay tied. Prefer the section that uses the rare subject word, including registration-style variants, so a passing mention does not sort ahead of the procedure.</summary>
    private static int FocusOnRarestTerms(IGrouping<string, SearchEntry> group, string[] bodyOnly,
        Dictionary<string, int> frequency, int rarestBody)
    {
        if (bodyOnly.Length == 0 || rarestBody == 0) return 0;
        var text = string.Concat(group.Select(entry => entry.Source.Text));
        var focus = 0;
        foreach (var token in bodyOnly)
        {
            if (frequency[token] != rarestBody) continue;
            focus += Regex.Matches(text, @"\b" + Regex.Escape(token), RegexOptions.IgnoreCase).Count;
        }
        return focus;
    }

    public IReadOnlyList<AiDocumentationSource> Search(string question)
    {
        // Exact reviewed tasks take precedence over broad workflow keywords,
        // while retaining related references in the ranked search results.
        _questionTitles.TryGetValue(ProductQuestionBank.NormalizeQuestion(question), out var knownTitle);
        knownTitle ??= ReviewedTaskRouter.ResolveTitle(question);
        knownTitle ??= AiProposalButtonHelp.ResolveTitle(question);
        var fieldTitle = AiFieldHelp.ResolveTitle(question);
        if (knownTitle == null && fieldTitle != null)
            return _chunks.Where(s => s.Title == fieldTitle && s.StableId.StartsWith("FIELD_HELP:", StringComparison.Ordinal))
                .Take(1).Select(s => s with { Reference = "D1" }).ToArray();
        // Basic product links need one focused source, not unrelated lexical matches.
        if (knownTitle == "Official IntegrityGuard website, support, download and registration links")
            return _chunks.Where(s => s.Title == knownTitle && s.StableId.StartsWith("ASK_AI_PRODUCT_HELP.md:", StringComparison.Ordinal))
                .Take(1).Select(s => s with { Reference = "D1" }).ToArray();
        var workflowTitle = ReviewedHelpIntent.FeatureHelpTitle(question) is { } featureTitle ? featureTitle
            : ReviewedHelpIntent.ScannerDefinitionTitle(question) is { } scannerTitle ? scannerTitle
            : ReviewedHelpIntent.IsRestoreWorkflow(question) ? ReviewedHelpIntent.RestoreTitle
            : ReviewedHelpIntent.IsScanResultsHelp(question) ? ReviewedHelpIntent.ScanResultsTitle
            : ReviewedHelpIntent.IsDashboardOverview(question) ? ReviewedHelpIntent.DashboardTitle
            : ReviewedHelpIntent.IsSmtpAlternatives(question) ? ReviewedHelpIntent.SmtpProvidersTitle
            : SourceProfileHelpWorkflow.IsRequested(question) ? SourceProfileHelpWorkflow.Title
            : AgentHelpWorkflow.Title(AgentHelpWorkflow.Classify(question));
        if (knownTitle != null && knownTitle != workflowTitle) workflowTitle = null;
        if (workflowTitle != null)
            return _chunks.Where(s => s.Title == workflowTitle && s.StableId.StartsWith("ASK_AI_PRODUCT_HELP.md:", StringComparison.Ordinal))
                .Take(1).Select(s => s with { Reference = "D1" }).ToArray();
        var tokens = Tokens(question);
        if (tokens.Count == 0 && knownTitle == null) return [];
        return _entries.Select(entry => new
            {
                Source = entry.Source,
                Score = entry.Source.Title == knownTitle && entry.Source.StableId.StartsWith("ASK_AI_PRODUCT_HELP.md:", StringComparison.Ordinal)
                    ? 1000 : knownTitle == "Review file changes and create a reviewed baseline"
                        && entry.Source.Title == "Create a baseline" && entry.Source.StableId.StartsWith("ASK_AI_PRODUCT_HELP.md:", StringComparison.Ordinal)
                        ? 900 : fieldTitle != null && entry.Source.Title == fieldTitle && entry.Source.StableId.StartsWith("FIELD_HELP:", StringComparison.Ordinal)
                            ? 800 : Score(entry, tokens)
            }).Where(x => x.Score > 0).OrderByDescending(x => x.Score).ThenBy(x => x.Source.StableId, StringComparer.Ordinal)
            .Take(3).Select((x, i) => x.Source with { Reference = $"D{i + 1}" }).ToArray();
    }

    private static double Score(SearchEntry entry, HashSet<string> query)
    {
        var title = entry.Title;
        var titleMatches = title.Intersect(query).Count();
        var titleWeight = title.Intersect(query).Sum(TokenWeight);
        // Prefer a focused task heading to a broad heading that merely mentions
        // the same word (for example Install IntegrityGuard versus scanner setup).
        return titleWeight * 5 + entry.Text.Intersect(query).Sum(TokenWeight)
            + (title.Count == 0 ? 0 : titleWeight / title.Count)
            + (titleMatches > 0 && entry.Source.StableId.StartsWith("ASK_AI_PRODUCT_HELP.md:", StringComparison.Ordinal) ? 0.25 : 0);
    }

    private static double TokenWeight(string token) => token == "configure" ? 0.25 : 1;

    /// <summary>Two-letter tokens are normally noise, but product phrases like "local AI" need them.</summary>
    private static readonly HashSet<string> SignificantShortTokens = new(StringComparer.Ordinal) { "ai" };

    private static HashSet<string> Tokens(string value)
    {
        var lowered = Regex.Replace(value.ToLowerInvariant(), @"\bset\s+up\b", "setup");
        var tokens = Regex.Matches(lowered, @"[a-z0-9]+")
            .Select(x => x.Value)
            .Where(x => (x.Length > 2 || SignificantShortTokens.Contains(x)) && !StopWords.Contains(x))
            .Select(x => x is "setup" or "configuration" or "configuring" or "configure" ? "configure" : x)
            .Select(x => x.Length > 4 && x.EndsWith('s') ? x[..^1] : x)
            .ToHashSet(StringComparer.Ordinal);
        // "AI" is stored as yAI/Ollama/assistant in docs; keep those subject words so "local AI" cannot collapse to folder "local".
        if (tokens.Contains("ai") || Regex.IsMatch(lowered, @"\bai\b"))
        {
            tokens.Add("ai");
            tokens.Add("yai");
            tokens.Add("ollama");
            tokens.Add("assistant");
            tokens.Add("model");
        }
        return tokens;
    }

    private static IEnumerable<ProductKnowledgeDocument> LoadDocuments()
    {
        var assembly = typeof(ProductKnowledgeService).Assembly;
        foreach (var name in new[] { "USER_GUIDE.md", "ASK_AI_PRODUCT_HELP.md", "APPLICATION_UI_REFERENCE.md" })
        {
            using var stream = assembly.GetManifestResourceStream("IntegrityGuard.Knowledge." + name)
                ?? throw new InvalidDataException("Bundled product documentation is missing.");
            using var reader = new StreamReader(stream);
            yield return new(name, reader.ReadToEnd());
        }
        using var fields = assembly.GetManifestResourceStream("IntegrityGuard.Knowledge.field-help-topics.json")
            ?? throw new InvalidDataException("Bundled field help is missing.");
        var descriptions = JsonSerializer.Deserialize<Dictionary<string,string>>(fields)
            ?? throw new InvalidDataException("Bundled field help is invalid.");
        foreach (var field in descriptions.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            var title = Regex.Replace(field.Key.Replace(".", " — "), "(?<=[a-z])(?=[A-Z])", " ");
            yield return new("FIELD_HELP:" + field.Key, "## " + title + "\n\n" + field.Value);
        }
    }
}
