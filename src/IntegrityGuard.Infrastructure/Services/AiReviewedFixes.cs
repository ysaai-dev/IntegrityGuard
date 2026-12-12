using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>A reviewed, deterministic repair for one recognized code shape.</summary>
public sealed record ReviewedFix(string Code, string Explanation, string[] Assumptions, string[] Tests);

/// <summary>What a recipe may inspect: the approved excerpt (display numbering removed) and the recorded finding.</summary>
/// <param name="WholeFile">The excerpt starts at line 1 and nothing was omitted, so file-level edits (imports, helpers) are safe.</param>
public sealed record ReviewedFixInput(string Code, string Extension, string? Cwe, string Rule, string Claim, string? Flagged, bool WholeFile)
{
    public string? BehaviorContract { get; init; }
}

/// <summary>
/// Reviewed repairs for common weakness shapes across languages. Each recipe only fires when the code matches a shape it fully
/// understands and returns null otherwise. Ask yAI then uses reviewed advice or, for an explicit Propose request, one Fast
/// model attempt with the same withhold checks—never a guessed recipe edit.
/// </summary>
public static partial class AiReviewedFixes
{
    private static readonly Func<ReviewedFixInput, ReviewedFix?>[] Recipes =
    [
        JavaScriptValidatedMerge, CSharpSqlCommandText, GoFormattedSql, PythonFormattedSql, RubyInterpolatedSql,
        JavaShellCommand, NodeShellCommand, PhpShellCommand, RubyShellCommand, CCommandArguments, ScalaCommandArguments,
        JavaLdapFilter, SwiftBoundSql, PhpMysqliConcatenatedQuery, PhpBooleanAssert, JavaScriptRegExp,
        AspEncodedOutput, PhpEncodedOutput, JavaScriptAdjacentText, JavaScriptInnerText, JavaScriptRedirect, AspRedirect, AspxRedirect,
        CSharpZipSlip, JavaZipSlip, PhpFilePath, PythonUrlFetch, PhpPdoConcatenatedQuery, KotlinPreparedSql,
        PythonPathRead, PythonLiteralTransport, ConfigSecretValuesCleared,
        CloudResourceAttribute, DockerfileSecretRemoved, DockerfileNonRootUser, DockerfileHealthcheck,
        JavaWeakCipher, JavaPasswordHash, PythonPasswordHash, CSharpFixedSeedRandom,
        CSharpBinaryFormatter, JavaObjectInputStream, PythonSimpleYamlLoad
    ];

    private static ReviewedFix? PythonSimpleYamlLoad(ReviewedFixInput input)
    {
        if (!Ext(input, "py") || !Is(input, "CWE-502") || !input.WholeFile) return null;
        // Match a complete import-and-loader module so the yaml name and parser contract are visible.
        var match = Find(input.Code, @"\A(?:[ \t]*\#[^\n]*\n|[ \t]*\n)*import[ \t]+yaml[ \t]*\n(?:[ \t]*\n)*def[ \t]+[A-Za-z_]\w*\((?<arg>[A-Za-z_]\w*)\):[ \t]*\n[ \t]+return[ \t]+(?<load>yaml\.load\([ \t]*\k<arg>[ \t]*,[ \t]*Loader[ \t]*=[ \t]*yaml\.(?:UnsafeLoader|Loader)[ \t]*\))[ \t\n]*\z");
        if (!match.Success) return null;
        return new(Splice(input.Code, match.Groups["load"], $"yaml.safe_load({match.Groups["arg"].Value})"),
            "Use PyYAML's data-only safe_load for the same input. The function keeps its existing signature and returns the parsed data directly.",
            ["The caller expects standard YAML data and does not require Python object tags or application-specific constructors."],
            ["Check representative mappings, lists, scalars and an empty document.", "Verify the resulting data still meets the application's preferences schema.", "After applying the reviewed change, use Verify fix to recheck the finding."]);
    }

    public static ReviewedFix? TryCreate(ReviewedFixInput input)
    {
        input = input with { Code = input.Code.Replace("\r\n", "\n").Replace("\r", "\n"), Extension = input.Extension.TrimStart('.').ToLowerInvariant() };
        foreach (var recipe in Recipes)
        {
            ReviewedFix? fix;
            try { fix = recipe(input); }
            catch (RegexMatchTimeoutException) { fix = null; }
            if (fix != null && fix.Code != input.Code) return fix;
        }
        return null;
    }

    /// <summary>Code-fence language for an excerpt's file extension.</summary>
    public static string LanguageFor(string extension) => extension.TrimStart('.').ToLowerInvariant() switch
    {
        "cs" => "csharp", "java" => "java", "py" => "python", "rb" => "ruby", "go" => "go", "php" => "php",
        "js" or "mjs" or "cjs" => "javascript", "ts" => "typescript", "asp" => "vbscript", "aspx" or "ascx" => "aspx",
        "yml" or "yaml" => "yaml", "ini" => "ini", "env" => "dotenv", "properties" => "properties", "" => "dockerfile",
        var other => other
    };

    private static bool Is(ReviewedFixInput input, params string[] cwes) =>
        input.Cwe != null && cwes.Any(cwe => Regex.IsMatch(input.Cwe, $@"\b{Regex.Escape(cwe)}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
    private static bool Ext(ReviewedFixInput input, params string[] extensions) => extensions.Contains(input.Extension);
    private static Match Find(string code, string pattern, RegexOptions options = RegexOptions.None) =>
        Regex.Match(code, pattern, options | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
    private static int Count(string code, string pattern) => Regex.Matches(code, pattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)).Count;
    private static string Splice(string code, Match match, string replacement) => code[..match.Index] + replacement + code[(match.Index + match.Length)..];
    private static string Splice(string code, Group group, string replacement) => code[..group.Index] + replacement + code[(group.Index + group.Length)..];

    /// <summary>Inserts lines before the line that contains <paramref name="position"/>.</summary>
    private static string InsertBeforeLine(string code, int position, string lines)
    {
        var start = code.LastIndexOf('\n', Math.Max(0, position - 1)) + 1;
        return code[..start] + lines + code[start..];
    }

    /// <summary>Inserts lines after the line that contains <paramref name="position"/>.</summary>
    private static string InsertAfterLine(string code, int position, string lines)
    {
        var end = code.IndexOf('\n', position);
        return end < 0 ? code + "\n" + lines.TrimEnd('\n') : code[..(end + 1)] + lines + code[(end + 1)..];
    }

    /// <summary>Start of the column-0 declaration (function/def/class) that encloses <paramref name="position"/>.</summary>
    private static int? TopLevelDeclarationBefore(string code, int position, string keywordPattern)
    {
        var declarations = Regex.Matches(code[..position], $@"(?m)^(?:{keywordPattern})\b", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        return declarations.Count == 0 ? null : declarations[^1].Index;
    }

    private static string[] ShellWords(string command)
    {
        // Only plain words and single-quoted words; anything a shell would interpret makes the recipe decline.
        if (Regex.IsMatch(command, @"[|&;<>()$`\\""*?~{}\[\]#!\n]")) return [];
        var words = new List<string>();
        foreach (var word in command.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var text = word.Length >= 2 && word[0] == '\'' && word[^1] == '\'' ? word[1..^1] : word;
            if (text.Contains('\'')) return [];
            words.Add(text);
        }
        return words.ToArray();
    }

    private sealed record BoundValue(string Expression, string Prefix, string Suffix);

    /// <summary>
    /// Turns query text split around inserted values into one query with placeholders. Values must sit where SQL expects a
    /// value (quoted, or after a comparison); LIKE wildcards next to the quotes move into the bound value. Returns null for
    /// identifier positions (ORDER BY, table names) or text that is not a query.
    /// </summary>
    private static (string Sql, List<BoundValue> Values)? BindValues(IReadOnlyList<string> literals, IReadOnlyList<string> values, Func<int, string> placeholder)
    {
        if (literals.Count != values.Count + 1 || values.Count == 0) return null;
        if (!Regex.IsMatch(literals[0], @"^\s*(SELECT|INSERT|UPDATE|DELETE|WITH)\b", RegexOptions.IgnoreCase)) return null;
        var parts = literals.ToArray();
        var bound = new List<BoundValue>();
        for (var i = 0; i < values.Count; i++)
        {
            var left = Regex.Match(parts[i], @"'(%*)$");
            var right = Regex.Match(parts[i + 1], @"^(%*)'");
            if (left.Success != right.Success) return null;
            if (left.Success)
            {
                parts[i] = parts[i][..left.Index];
                parts[i + 1] = parts[i + 1][right.Length..];
                bound.Add(new(values[i], left.Groups[1].Value, right.Groups[1].Value));
            }
            else if (Regex.IsMatch(parts[i], @"(=|<>|!=|<|>|\bLIKE|\bIN\s*\(|,|\bLIMIT|\bOFFSET|\bVALUES\s*\()\s*$", RegexOptions.IgnoreCase)
                && !Regex.IsMatch(parts[i], @"\b(ORDER|GROUP)\s+BY\b[^']*$", RegexOptions.IgnoreCase))
                bound.Add(new(values[i], "", ""));
            else return null;
            parts[i] += placeholder(i);
        }
        return (string.Concat(parts), bound);
    }

    private static string? CweOf(string? text) => text == null ? null
        : Regex.Match(text, @"CWE-\d+", RegexOptions.IgnoreCase) is { Success: true } m ? m.Value.ToUpperInvariant() : null;

    public static ReviewedFixInput Input(string code, string? extension, string? vulnerabilityType, string rule, string claim, string? flagged, bool wholeFile)
        => new(code, extension ?? "", CweOf(vulnerabilityType) ?? CweOf(claim) ?? IntegrityGuard.Application.Recommendations.VulnerabilityGuidance.ForFinding(vulnerabilityType, claim, rule, claim)?.Cwe, rule, claim, flagged, wholeFile);
}
