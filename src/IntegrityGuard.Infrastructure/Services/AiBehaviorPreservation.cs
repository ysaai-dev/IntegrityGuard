using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Bounded loss signals, never a claim of semantic equivalence or full language coverage.</summary>
public static class AiBehaviorPreservation
{
    private static MatchCollection Matches(string code, string pattern) => Regex.Matches(code, pattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, TimeSpan.FromSeconds(1));

    public static IReadOnlyList<string> Concerns(string original, string proposed)
    {
        try { return Compare(original, proposed); }
        catch (RegexMatchTimeoutException)
        { return ["Behavior comparison timed out; preserved functionality has not been verified. Review the source and run meaningful tests before accepting the proposal."]; }
    }

    private static IReadOnlyList<string> Compare(string original, string proposed)
    {
        var before=AiCodeGeneration.ExtractCode(original).Code;
        if(before.Length>12000 || proposed.Length>24000)return ["Behavior comparison exceeded its bounded review size. Review the complete scope and test preserved behavior."];
        var issues=new List<string>();
        foreach(var tag in new[]{"form","input","select","textarea","button"})
            if(Matches(before,@"<"+tag+@"\b[^>]{0,1024}>").Count>Matches(proposed,@"<"+tag+@"\b[^>]{0,1024}>").Count)
                issues.Add("The replacement removes visible HTML "+tag+" element(s). Preserve the interaction or explain the intended change with project evidence.");
        const string sql=@"\b(?:SELECT|INSERT|UPDATE|DELETE)\b";
        const string execution=@"\b(?:query|exec|execute|executeQuery|executeUpdate|mysqli_query|pg_query|sqlite_query)\s*\(";
        if(Matches(before,sql).Count>0 && Matches(before,execution).Count>0 && Matches(proposed,execution).Count==0)
            issues.Add("The replacement removes the visible query execution path. Establish a compatible replacement and test returned results and failures.");
        const string routes="(?:@(?:[a-z_][a-z0-9_]*\\.)+(?:route|get|post|put|patch|delete)|\\b(?:app|router)\\.(?:MapGet|MapPost|MapPut|MapDelete|MapPatch))\\s*\\(\\s*[\"'](?<path>[^\"'\\r\\n]{1,200})[\"']";
        var retained=Matches(proposed,routes).Select(m=>m.Groups["path"].Value).ToHashSet(StringComparer.Ordinal);
        foreach(var path in Matches(before,routes).Select(m=>m.Groups["path"].Value).Distinct(StringComparer.Ordinal))
            if(!retained.Contains(path))issues.Add("A visible route declaration was removed or changed. Preserve the route contract or supply behavior tests for the intended change.");
        return issues.Distinct(StringComparer.Ordinal).Take(8).ToArray();
    }

    public static string? InputUseDefect(string original,string proposed,string language)
    {
        if(!AiSourceLanguage.JavaScript(original,language))return null;
        try
        {
            var before=AiJavaScriptSyntax.Parse(AiCodeGeneration.ExtractCode(original).Code);
            var after=AiJavaScriptSyntax.Parse(proposed);
            // A literal containing the old expression text is not preserved personalization.
            var afterFunctions=AiJavaScriptSyntax.Walk(after).OfType<Acornima.Ast.FunctionDeclaration>().Where(f=>f.Id!=null).GroupBy(f=>f.Id!.Name,StringComparer.Ordinal).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.First(),StringComparer.Ordinal);
            foreach(var function in AiJavaScriptSyntax.Walk(before).OfType<Acornima.Ast.FunctionDeclaration>().Where(f=>f.Id!=null))
            {
                if(!afterFunctions.TryGetValue(function.Id!.Name,out var replacement))continue;
                for(var index=0;index<function.Params.Count;index++)
                {
                    if(function.Params[index] is not Acornima.Ast.Identifier parameter)continue;
                    var replacementName=index<replacement.Params.Count && replacement.Params[index] is Acornima.Ast.Identifier next?next.Name:null;
                    var usedBefore=AiJavaScriptSyntax.Walk(function.Body).OfType<Acornima.Ast.Identifier>().Any(id=>id.Name==parameter.Name);
                    var usedAfter=AiJavaScriptSyntax.Walk(replacement.Body).OfType<Acornima.Ast.Identifier>().Any(id=>id.Name==replacementName);
                    if(usedBefore && !usedAfter)return "The JavaScript replacement stops using an existing function input. Text that merely quotes the old expression does not preserve behavior; revise the full function and test its input/output contract.";
                }
            }
            return null;
        }
        catch(Acornima.ParseErrorException){return null;} // Syntax failures belong to the parser check.
    }

    public static string? Defect(string original,string proposed)
    {
        var issues=Concerns(original,proposed);
        return issues.Count==0?null:"Behavior preservation needs review: "+string.Join(" ",issues)+" These are static loss signals, not proof of equivalence; revise the complete proposal before copying.";
    }
}
