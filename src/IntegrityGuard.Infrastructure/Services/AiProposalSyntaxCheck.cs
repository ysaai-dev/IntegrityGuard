using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

public static class AiProposalSyntaxCheck
{
    public static string Summary(string original,string language)
    {
        var source=AiCodeGeneration.ExtractCode(original).Code;
        if(AiSourceLanguage.FullPhp(source,original))
            return "PHP syntax parsed and limited query-preservation checks completed. Behavior, project compatibility and security are unverified; run project tests and Verify fix.";
        if(AiSourceLanguage.JavaScript(original,language))
            return "JavaScript syntax parsed and known HTML-sink checks completed. This is not complete data-flow analysis or a tested fix; run project tests and Verify fix.";
        if(AiCSharpSyntax.Applies(original,language))
            return "C# syntax parsed; the replacement adds no syntax errors to the approved excerpt. It was not compiled against the project; build, test and Verify fix.";
        return "No language-specific parser is configured for this proposal. Only response structure was checked; compile/lint, review and test it before use.";
    }
    public static string? Defect(string proposed,string original,string language,string claim)
    {
        var source=AiCodeGeneration.ExtractCode(original).Code;
        if (ClientScriptDefect(proposed, source, claim) is { } embeddedDefect) return embeddedDefect;
        var php=AiSourceLanguage.FullPhp(source,original);
        if(php)
        {
            if(!proposed.Contains("<?php",StringComparison.OrdinalIgnoreCase)) return "The proposed PHP replacement omits the opening PHP tag from the approved excerpt.";
            Devsense.PHP.Syntax.SourceUnit before,after;
            try{before=AiPhpSyntax.Parse(source);}
            catch(InvalidDataException error){return "The approved PHP excerpt could not be parsed completely. Review whether the included source is truncated or contains syntax errors before requesting another replacement. "+error.Message;}
            try{after=AiPhpSyntax.Parse(proposed);}
            catch(InvalidDataException error){return "The proposed PHP replacement is invalid or incomplete. The approved excerpt parsed successfully, but the replacement was rejected. No code was accepted. "+error.Message;}
            try
            {
                if(AiPhpSyntax.Canonical(before)==AiPhpSyntax.Canonical(after))
                    return "The PHP replacement changes only presentation or equivalent literals; no substantive code change was found.";
                if(AiPhpSyntax.HasBoundQuery(before) && !AiPhpSyntax.HasBoundQuery(after))
                    return "The proposal removes existing prepared-statement/bound-parameter protection. The changed SQL data flow has not been established as safe.";
                if(Regex.IsMatch(claim,@"\bsql\b|tainted.sql",RegexOptions.IgnoreCase))
                {
                    var beforeCalls=AiPhpSyntax.Read(before).Calls;
                    var afterCalls=AiPhpSyntax.Read(after).Calls;
                    if(beforeCalls.Any(c=>c.IsMemberOf==null && c.SimpleName.Value.Equals("mysqli_query",StringComparison.OrdinalIgnoreCase)))
                    {
                        if(afterCalls.Any(c=>c.IsMemberOf==null && c.SimpleName.Value.Equals("mysqli_query",StringComparison.OrdinalIgnoreCase)))
                            return "The SQL proposal still uses direct mysqli_query execution. Safe handling of the reported input flow has not been established; provide a parameterized correction or review the data flow independently.";
                        bool Has(string method,string function)=>afterCalls.Any(c=>c.IsMemberOf!=null
                            ? c.SimpleName.Value.Equals(method,StringComparison.OrdinalIgnoreCase)
                            : c.SimpleName.Value.Equals(function,StringComparison.OrdinalIgnoreCase));
                        if(!Has("prepare","mysqli_prepare") || !Has("bind_param","mysqli_stmt_bind_param") || !Has("execute","mysqli_stmt_execute"))
                            return "The proposal removes the original SQL execution without a complete compatible prepared-statement/bound-parameter path. Preserving the query's intended behavior has not been established.";
                    }
                    var connectionsBefore=Connections(before,source);
                    var connectionsAfter=Connections(after,proposed);
                    if(!connectionsBefore.SequenceEqual(connectionsAfter))
                        return "The SQL proposal changes unrelated connection settings or the connection API. Preserve the approved connection values and scope the fix to query construction.";
                }
            }
            catch(InvalidDataException) { return "PHP syntax parsed, but the structural comparison could not complete. No proposal was accepted; review the approved scope and replacement."; }
            return null;
        }
        if(AiCSharpSyntax.Applies(original,language)) return AiCSharpSyntax.IntroducedError(source,proposed) ?? AiCSharpSyntax.AddedCompileError(source,proposed, requireCompilableOriginal: true);
        var js=AiSourceLanguage.JavaScript(original,language);
        if(!js) return null; // No language-specific correctness claim is made for other languages.
        try
        {
            var before=AiJavaScriptSyntax.Parse(source);
            var after=AiJavaScriptSyntax.Parse(proposed);
            if(AiJavaScriptSyntax.Canonical(before)==AiJavaScriptSyntax.Canonical(after))
                return "The replacement changes only JavaScript formatting, comments or equivalent quote styles; no substantive code change was found.";
            var beforeSinks=AiJavaScriptSyntax.DynamicHtmlSinks(before);
            var afterSinks=AiJavaScriptSyntax.DynamicHtmlSinks(after);
            if(beforeSinks==0 && afterSinks>0)
                return "The proposal introduces a dynamic HTML-parsing operation that was absent from the approved excerpt.";
            if(Regex.IsMatch(claim,@"\bxss\b|cross[ -]?site|\bdom\b|innerhtml",RegexOptions.IgnoreCase) && beforeSinks>0 && afterSinks>0)
                return "The proposal still contains a dynamic innerHTML/outerHTML assignment or another HTML-parsing sink. Quote, concatenation or template-literal changes do not establish remediation. Any upstream sanitization needs independent review.";
        }
        catch(Acornima.ParseErrorException)
        { return "JavaScript syntax validation could not parse the complete approved excerpt and replacement. Unsupported or invalid syntax is not a passed check; no proposal was accepted."; }
        return null;
    }

    private static IEnumerable<string> Connections(Devsense.PHP.Syntax.SourceUnit source,string code) => AiPhpSyntax.Read(source).Calls
        .Where(c=>c.IsMemberOf==null && c.SimpleName.Value.Equals("mysqli_connect",StringComparison.OrdinalIgnoreCase))
        .Select(c=>string.Join("|",c.CallSignature.Parameters.Select(p=>p.Expression is Devsense.PHP.Syntax.Ast.StringLiteral literal
            ? "literal:"+literal.Value : "expression:"+code[p.Expression.Span.Start..p.Expression.Span.End])));
    private static string? ClientScriptDefect(string proposed, string source, string claim)
    {
        static string[] Scripts(string text) => Regex.Matches(text,
                @"<script\b(?<attributes>[^>]*)>(?<body>.*?)</script\s*>",
                RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1))
            .Cast<Match>().Where(m => !Regex.IsMatch(m.Groups["attributes"].Value,
                """\brunat\s*=\s*['"]?server|\bsrc\s*=|\btype\s*=\s*['"]application/(?:ld\+)?json""", RegexOptions.IgnoreCase))
            .Select(m => m.Groups["body"].Value).Where(body => !body.Contains("<%", StringComparison.Ordinal)).ToArray();
        var before = Scripts(source);
        if (before.Length == 0) return null;
        var after = Scripts(proposed);
        if (after.Length != before.Length)
            return "The proposal changes the number of inline client scripts; their behavior has not been established. Review the complete page and test its interactions before accepting it.";
        for (var i = 0; i < before.Length; i++)
        {
            if (before[i] == after[i])
            {
                try
                {
                    if (Regex.IsMatch(claim, @"\bxss\b|cross[ -]?site|\bdom\b|innerhtml|CWE-79", RegexOptions.IgnoreCase)
                        && AiJavaScriptSyntax.DynamicHtmlSinks(AiJavaScriptSyntax.Parse(before[i])) > 0)
                        return "The original inline JavaScript HTML-parsing sink is unchanged. A change elsewhere does not establish remediation of this client-side XSS finding.";
                }
                catch { /* Unparseable original/template code is not a successful parser check. */ }
                continue;
            }
            if (Defect(after[i], before[i], "javascript", claim) is { } defect)
                return "Inline client JavaScript: " + defect;
        }
        return null;
    }

}
