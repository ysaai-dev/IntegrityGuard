using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Recommendations;
using IntegrityGuard.Application.Security;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Reviewed transformations for explicit, bounded source patterns.
/// No customer files are read/written and no model response is rewritten.</summary>
public static class AiReviewedRemediation
{
    public static AiAnswerUpdate? TryCreate(AiFindingContext finding)
    {
        var excerpt=finding.Fields.FirstOrDefault(f=>f.Name=="Code excerpt")?.Value;
        if(excerpt==null) return null;
        // A shortened recommendation is still usable. Skip only when the code snapshot itself was cut.
        var codeCut=excerpt.Contains("[Excerpt shortened",StringComparison.Ordinal)
            || excerpt.Contains("[Additional code omitted",StringComparison.Ordinal)
            || excerpt.Contains("[Evidence shortened",StringComparison.Ordinal);
        if(finding.IsScan || codeCut || AiFindingPrompt.HasAutomaticFix(finding)) return null;
        var code=AiCodeGeneration.ExtractCode(excerpt).Code;
        if(code.StartsWith("Read-only snapshot",StringComparison.Ordinal) || code.StartsWith("Current disk snapshot",StringComparison.Ordinal)
            || Regex.IsMatch(code,@"(?m)^\s*\d+:")) return null;
        if(AiFindingPrompt.MissingEvalEvidence(finding) is { } gap)
            return new("No replacement proposed.\n\n"+gap,true,Warning:"Reviewed evidence gap · include the exact scanner match and relevant code before requesting a replacement · local model not used.",Stage:"Reviewed code evidence · local model not used");
        var claim=string.Join("\n",finding.Fields.Where(f=>f.Name is "Title" or "Rule" or "Description" or "Vulnerability type" or "Fix guidance" or "Scanner message").Select(f=>f.Value));
        var php=AiSourceLanguage.FullPhp(code,excerpt);
        var javascript=AiSourceLanguage.JavaScript(excerpt,"javascript");
        var json=AiSourceLanguage.HeaderExtension(excerpt)=="json";
        string? proposed=null; string? explanation=null; string[] tests=[]; string[] assumptions=[];
        string? language=null;
        try
        {
            var relative=finding.Fields.FirstOrDefault(f=>f.Name=="Relative path")?.Value ?? "";
            var extension=AiSourceLanguage.HeaderExtension(excerpt)
                ?? (Path.GetExtension(relative) is { Length: > 1 } ext ? ext.TrimStart('.') : null);
            var wholeFile=Regex.IsMatch(excerpt,@"(?m)^1:")
                && !Regex.IsMatch(excerpt,@"(?m)^\s*\.\.\.|omitted|truncated",RegexOptions.IgnoreCase);
            if(AiReviewedFixes.TryCreate(AiReviewedFixes.Input(code, extension,
                finding.Fields.FirstOrDefault(f=>f.Name=="Vulnerability type")?.Value,
                finding.Fields.FirstOrDefault(f=>f.Name=="Rule")?.Value ?? "",
                claim,
                finding.Fields.FirstOrDefault(f=>f.Name=="Flagged lines")?.Value
                    ?? finding.Fields.FirstOrDefault(f=>f.Name=="Line")?.Value,
                wholeFile) with { BehaviorContract = finding.Fields.FirstOrDefault(f => f.Name == "Behavior to preserve")?.Value }) is { } reviewed)
            {
                proposed=reviewed.Code;
                explanation=reviewed.Explanation+" This is a reviewed common-pattern proposal, not a model-generated or scanner-verified fix.";
                assumptions=reviewed.Assumptions;
                tests=reviewed.Tests;
                language=AiReviewedFixes.LanguageFor(extension ?? "");
            }
            else if(extension is "js" or "mjs" or "cjs" && Regex.IsMatch(claim,@"CWE-1321|prototype.(pollution|mutation)",RegexOptions.IgnoreCase))
                return new("No replacement proposed. A safe merge needs the allowed property names, value rules and update behavior; these cannot be inferred from Object.assign alone. [F1]\n\nUse Add repair context → Behavior to preserve. The reviewed simple-merge pattern accepts a bounded JSON contract with additionalProperties:false, partialUpdates:true, and properties containing string enum values or integer minimum/maximum bounds. For example (replace the keys and rules with your actual contract):\n{\"additionalProperties\":false,\"partialUpdates\":true,\"properties\":{\"mode\":{\"enum\":[\"compact\",\"wide\"]},\"limit\":{\"type\":\"integer\",\"minimum\":1,\"maximum\":100}}}\n\nUnknown keys are rejected and the complete update is validated before changing the target. Other merge implementations require project-specific review. No source was changed.",true,
                    Warning:"Input contract or supported merge shape needed · no guessed schema · local model not used",Stage:"Repair context needed · local model not used");
            else if((extension == "py" && Regex.IsMatch(claim,@"CWE-89|SQL",RegexOptions.IgnoreCase) && Regex.IsMatch(code,@"\bORDER\s+BY\b",RegexOptions.IgnoreCase))
                || (extension == "cs" && Regex.IsMatch(claim,@"CWE-(338|330)|fixed.seed",RegexOptions.IgnoreCase))
                || (extension == "java" && Regex.IsMatch(claim,@"CWE-(22|23|36)|path.traversal",RegexOptions.IgnoreCase) && code.Contains("ZipInputStream")))
                return new("No replacement proposed: the supplied code does not match a supported reviewed repair shape. [F1]\n\nInclude the complete function, relevant runtime/API details, and required ordinary and error behavior using Add repair context. Sorting must preserve every allowed column and direction, token generation must preserve format without leaving references to a removed generator, and archive extraction must preserve normal files while rejecting escaping entries. Do not remove unsupported query clauses or guess missing behavior. No source was changed.",true,
                    Warning:"Supported repair shape or additional project context required · local model not used",Stage:"Repair context needed · local model not used");
            else if(php && Regex.IsMatch(claim,@"\bSQL\b|tainted.sql",RegexOptions.IgnoreCase))
            {
                var source=AiPhpSyntax.Parse(code);
                if(AiPhpSyntax.HasBoundQuery(source))
                {
                    var next="The stored description and the current query disagree. Select Verify fix to rerun the reporting scanner against current files. A successful check without this issue removes it from Current findings; dated history remains.";
                    return new("The shown query already uses placeholders, prepare, bind_param and execute. It does not show the interpolated-query pattern described by this finding, so another SQL replacement is not justified.\n\nWhat to do next\n"+next+"\n\nThe file has not been changed. This does not mark the finding resolved or establish the safety of other queries, password handling, or the whole application. [F1]",true,
                        Warning:"Recorded finding and current code disagree · verify the finding · local model not used.",Stage:"Current-query evidence checked · local model not used");
                }
                if(AiPhpSyntax.HasConstructedSqlWithoutExecution(source)
                    && !finding.Fields.Any(f=>(f.Name is "Related code" or "Project details") && !string.IsNullOrWhiteSpace(f.Value)))
                    return new("The excerpt concatenates input into SQL text, but it does not show a database connection or query execution. I cannot choose a compatible repair without knowing which PHP database API actually runs this query. [F1]\n\nAdd repair context → Related code: include the connection type and the call that executes the constructed query, with credentials removed. Say whether the project uses MySQLi, PDO or another driver. The correction should preserve query behavior and bind input values separately. For a LIKE search, include the wildcards in the bound value.\n\nNo replacement was proposed and no source was changed. This is missing execution context, not a PHP syntax error. If the search term is also written to HTML, review encoding for that output context separately.",true,
                        Warning:"Database execution context needed · no code applied · local model not used",Stage:"Repair context needed · local model not used");
                proposed=AiPhpSyntax.ParameterizedProposal(code);
                explanation="Replaced the interpolated SELECT query and its mysqli_query execution with placeholders, parameter binding and statement execution. The original connection settings and success/failure responses are preserved. Query failures and non-string request inputs produce a failed result; the existing consumer is guarded before num_rows and the statement is closed. Connection creation and other code outside this query path are unchanged. This is a reviewed common-pattern proposal, not a model-generated or scanner-verified fix.";
                assumptions=["MySQLi with mysqlnd is required for get_result; parameters are intended to be strings.","The current snapshot matches the intended code. Review database exception handling, resource cleanup and password storage separately; the proposal does not establish overall security."];
                tests=["On a test database, valid credentials retain the expected Login OK response and invalid credentials retain Login failed.","Submit quotes and SQL-looking username/password values; confirm they are treated as values and do not bypass authentication.","Exercise connection, prepare and execution failures in staging; confirm no internal details are exposed."];
            }
            else if(javascript && Regex.IsMatch(claim,@"\bxss\b|cross[ -]?site|\bDOM\b|innerHTML",RegexOptions.IgnoreCase))
            {
                proposed=AiJavaScriptSyntax.TextElementProposal(code);
                explanation="Replaced the dynamic innerHTML assignment with DOM element creation and textContent. The literal wrapper element, supported attributes and text are preserved; all code outside that statement is unchanged. User input becomes text instead of HTML. This is a reviewed common-pattern proposal, not a model-generated or scanner-verified fix.";
                assumptions=["The receiver is a DOM element and standard browser DOM APIs are available.","The dynamic value is intended as text. If it must render HTML, this proposal is not appropriate; review that requirement and a sanitization policy instead."];
                tests=["Render an ordinary name; confirm the greeting, wrapper tag, attributes and surrounding behavior are unchanged.","Render HTML-like input such as <img src=x onerror=alert(1)>; confirm it appears literally and creates no injected element.","Check empty and non-ASCII input, then run the project's tests and Verify fix after a reviewed change."];
            }
            else if(json && Regex.IsMatch(claim,@"secret|password|credential|api.?key|token",RegexOptions.IgnoreCase)
                && JsonSecretValues.Remove(code) is { Keys.Count: >0 } removed)
            {
                proposed=removed.Code;
                var keys=string.Join(", ",removed.Keys);
                explanation=VulnerabilityGuidance.ClearedSecretExplanation(keys)+" Other settings are unchanged. This is a reviewed common-pattern proposal, not a model-generated or scanner-verified fix.";
                assumptions=["The application overrides these keys at runtime (for example, environment variables or a secret store layered over this file). If it only reads this file, add that configuration source before applying.","The removed values were exposed: rotate them. They also remain in backups and version-control history."];
                tests=["Supply the values through the environment or secret store on a test copy; confirm the application starts and uses them.","Run with the values missing; confirm the application fails clearly instead of using an empty secret.","Confirm the file no longer contains the old values, then use Verify fix."];
            }
        }
        catch(Exception ex) when(ex is Acornima.ParseErrorException or InvalidDataException or ArgumentException)
        { return null; } // Unsupported source is not a matched reviewed transformation.
        if(proposed==null || proposed==code) return null;
        language??=php?"php":json?"json":"javascript";
        var substance=AiRepairSubstance.Defect(proposed,excerpt,
            finding.Fields.FirstOrDefault(f=>f.Name=="Flagged lines")?.Value
                ?? finding.Fields.FirstOrDefault(f=>f.Name=="Line")?.Value,
            finding.Fields.FirstOrDefault(f=>f.Name=="Vulnerability type")?.Value);
        if(substance!=null) return null;
        var validation=AiProposalValidation.Assess(proposed,excerpt,language,claim);
        if(validation.RejectionReason!=null) return null;
        var answer="Reviewed common-pattern proposal · local model not used. [F1]\n\n"+explanation+"\n\nReplace the approved excerpt with:\n```"+language+"\n"+proposed.TrimEnd('\r','\n')+"\n```\n\nAssumptions and limits:\n"
            +string.Join("\n",assumptions.Select(s=>"- "+s))+"\n\nTests to run on a copy:\n"+string.Join("\n",tests.Select(s=>"- "+s))+"\n\nNo code was applied or project-tested. Review the diff, test the change, then use Verify fix. Scanner absence is not proof of overall security.";
        return new(answer,true,Warning:"Reviewed common-pattern proposal · not applied, project-tested or verified.",Stage:"Reviewed code proposal · local model not used",
            CodeReview:new(excerpt,proposed,[],"Review the same approved excerpt and its intended behavior; do not assume a generated alternative is safer.")
            { ValidationSummary=validation.Summary, ValidationChecks=validation.Checks });
    }
}

/// <summary>Empties string values whose key names a secret; formatting and other values are untouched.</summary>
public static class JsonSecretValues
{
    public sealed record Result(string Code,IReadOnlyList<string> Keys);
    private static readonly Regex SecretKey=new(@"api[_-]?key|secret|passw(?:or)?d|\bpwd\b|token|private[_-]?key|access[_-]?key|connection[_-]?string|credential",RegexOptions.IgnoreCase);
    private static readonly System.Text.Json.JsonDocumentOptions Options=new(){CommentHandling=System.Text.Json.JsonCommentHandling.Skip,AllowTrailingCommas=true};
    public static Result? Remove(string code)
    {
        if(!Parses(code))return null;
        var keys=new List<string>();
        var result=Regex.Replace(code,@"(?<prefix>""(?<key>(?:[^""\\\r\n]|\\.)*)""\s*:\s*)""(?<value>(?:[^""\\\r\n]|\\.)+)""",match=>
        {
            var value=match.Groups["value"].Value;
            var key=match.Groups["key"].Value;
            if(!SecretKey.IsMatch(key) || Regex.IsMatch(key,@"(?:url|uri|endpoint|path|file|name|type|header|expir\w*|length|policy)\z",RegexOptions.IgnoreCase)
                || Regex.IsMatch(value,@"\A\$\{[^}]+\}\z|\A%[^%]+%\z"))return match.Value;
            keys.Add(match.Groups["key"].Value);
            return match.Groups["prefix"].Value+"\"\"";
        });
        return keys.Count>0 && Parses(result)?new(result,keys):null;
    }
    private static bool Parses(string code)
    {
        try{using var _=System.Text.Json.JsonDocument.Parse(code,Options);return true;}
        catch(System.Text.Json.JsonException){return false;}
    }
}
