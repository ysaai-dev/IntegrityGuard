namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Shared discovery rules for the bundled Help catalog. Does not call a model.</summary>
public static class ProductHelpDiscovery
{
    public static string Group(string id) => id == "task-129" ? "Help & windows" : id.StartsWith("task-", StringComparison.Ordinal) && int.TryParse(id.AsSpan(5), out var n) ? n switch
    {
        174 or 175 or 176 or 177 or 178 or 179 or 180 => "Ask yAI",
        169 or 170 => "Installation & updates",
        171 => "Ask yAI",
        172 or 173 => "Agent & notifications",
        >= 184 and <= 192 => "Settings",
        182 => "Agent & notifications",
        157 or 158 or 159 or 160 => "Folders & scans",
        161 => "Reports & audit",
        162 => "Security & findings",
        163 => "Restore & recovery",
        164 or 167 => "Ask yAI",
        165 => "Agent & notifications",
        166 or 168 or 183 => "Settings",
        141 or 147 => "Security & findings",
        >= 142 and <= 146 or 155 or 156 => "Ask yAI",
        148 or 149 or 150 => "Help & windows",
        151 => "Sources",
        152 => "Email & notifications",
        153 => "Agent & notifications",
        154 => "Reports & audit",
        1 or 37 or 181 or 193 or >= 196 and <= 199 or >= 123 and <= 125 => "Installation & updates",
        9 or 194 or >= 52 and <= 56 => "Getting started",
        2 or 3 or 4 or 10 or >= 11 and <= 16 or >= 57 and <= 63 or 67 or 74 or >= 82 and <= 87 => "Folders & scans",
        17 or 18 or 19 or >= 88 and <= 90 => "Restore & recovery",
        5 or >= 20 and <= 24 or >= 69 and <= 73 or >= 75 and <= 78 or 81 or 126 or 127 => "Security & findings",
        25 or 26 or 132 or 200 or >= 91 and <= 94 => "Reports & audit",
        >= 134 and <= 140 or 6 or 7 or 8 or >= 38 and <= 42 or 68 or 79 or 80 or >= 112 and <= 115 or 128 => "Ask yAI",
        29 or 30 or 31 or 49 or 133 or >= 64 and <= 66 or >= 100 and <= 102 => "Sources",
        32 or 33 or 36 or >= 44 and <= 48 or >= 103 and <= 106 or 119 => "Agent & notifications",
        34 or 35 or 50 or 51 or >= 107 and <= 109 => "Email & notifications",
        27 or 28 or 130 or 131 or 195 or >= 95 and <= 99 or 110 or 111 => "Settings",
        43 or 116 or 117 or 118 or 120 or 121 or 122 => "Help & windows",
        _ => "Other help"
    } : "Other help";

    private static readonly Lazy<IReadOnlyList<ProductHelpTopic>> Topics = new(ProductQuestionBank.Load);

    public static string? PreferredTitle(string query)
    {
        var normalized = ProductQuestionBank.NormalizeQuestion(query);
        return Topics.Value.FirstOrDefault(t => t.Questions.Any(q =>
                   ProductQuestionBank.NormalizeQuestion(q) == normalized))?.Title
               ?? ReviewedTaskRouter.ResolveTitle(query) ?? ReviewedHelpIntent.FeatureHelpTitle(query);
    }

    private static readonly HashSet<string> SearchScaffolding = new(StringComparer.Ordinal)
        { "how", "to", "do", "does", "i", "can", "could", "you", "please", "the", "a", "an", "my", "is", "are", "what", "where", "me", "tell", "show", "about" };

    public static int SearchScore(string query, string title, string description, string terms,
        string key = "", string group = "", string? preferredTitle = null)
    {
        var normalized = ProductQuestionBank.NormalizeQuestion(query);
        if (normalized.Length == 0) return 0;
        if (title == preferredTitle) return 1000;
        var titleText = ProductQuestionBank.NormalizeQuestion(title);
        var fullText = ProductQuestionBank.NormalizeQuestion($"{key} {title} {group} {description} {terms}");
        if (titleText.Contains(normalized, StringComparison.Ordinal)) return 300;
        if (fullText.Contains(normalized, StringComparison.Ordinal)) return 200;
        // Non-contiguous words still match. No fuzzy correction or removal of negation/evidence.
        var tokens = normalized.Split(' ').Where(t => !SearchScaffolding.Contains(t)).Distinct().ToArray();
        var available = fullText.Split(' ').ToHashSet(StringComparer.Ordinal);
        return tokens.Length > 0 && tokens.All(available.Contains)
            ? 100 + tokens.Count(t => titleText.Split(' ').Contains(t)) : 0;
    }
}
