using System.Text.RegularExpressions;
namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Known rejection signals only; this is not an ASP.NET/C# parser or security certification.</summary>
public static class AiWebFormsProposalCheck
{
    private static bool Applies(string original)
    {
        if(AiSourceLanguage.HeaderExtension(original) is { } extension)return extension is "aspx" or "ascx";
        return Regex.IsMatch(AiCodeGeneration.ExtractCode(original).Code,@"\A\s*<%@\s*(?:Page|Control)\b",RegexOptions.IgnoreCase);
    }
    private static string WithoutComments(string code)=>Regex.Replace(code,@"<%--.*?--%>","",RegexOptions.Singleline);
    private static bool OpenBlock(string code)
    {
        var position=0;
        while(true)
        {
            var opening=code.IndexOf("<%",position,StringComparison.Ordinal);if(opening<0)return false;
            var close=code.AsSpan(opening).StartsWith("<%--",StringComparison.Ordinal)?"--%>":"%>";
            var ending=code.IndexOf(close,opening+2,StringComparison.Ordinal);if(ending<0)return true;
            position=ending+close.Length;
        }
    }
    public static string? StructureDefect(string replacement,string original)
    {
        if(!Applies(original))return null;
        var source=AiCodeGeneration.ExtractCode(original).Code;
        if(OpenBlock(source))return "The approved ASP.NET excerpt ends inside an unfinished server block. Include the complete block before requesting a replacement; the missing expression must not be guessed.";
        if(OpenBlock(replacement))return "The proposed ASP.NET replacement contains an unfinished server block. The incomplete replacement cannot be accepted or applied.";
        return null;
    }
    public static string? UnchangedXssDefect(string replacement,string original,string finding)
    {
        if(!Applies(original) || !Regex.IsMatch(finding,@"\bxss\b|cross[ -]?site[^.\r\n]{0,20}script",RegexOptions.IgnoreCase))return null;
        var source=WithoutComments(AiCodeGeneration.ExtractCode(original).Code);
        var candidate=WithoutComments(replacement);
        static IEnumerable<string> RawRequests(string code)=>Regex.Matches(code,@"<%=\s*(?<expression>.*?)%>",RegexOptions.Singleline)
            .Select(block=>block.Groups["expression"].Value)
            .Where(expression=>Regex.IsMatch(expression,@"\bRequest\s*(?:\.|\[)") && !Regex.IsMatch(expression,@"\b(?:HtmlEncode|HtmlAttributeEncode|Encode)\s*\(",RegexOptions.IgnoreCase));
        if(RawRequests(source).Any() && RawRequests(candidate).Any())
            return "The ASP.NET proposal retains an unencoded request-output expression for the reported XSS finding. Changing surrounding markup, request validation alone, or a demo comment does not repair that output flow.";
        return null;
    }
}

public static class AiProposalTestCheck
{
    public static string? Defect(IEnumerable<string> tests,string finding)
    {
        if(!Regex.IsMatch(finding,@"\bxss\b|cross[ -]?site[^.\r\n]{0,20}script",RegexOptions.IgnoreCase))return null;
        foreach(var test in tests)
        {
            if(Regex.IsMatch(test,@"\b(?:original|baseline|before (?:the )?fix|vulnerable version)\b",RegexOptions.IgnoreCase))continue;
            if(Regex.IsMatch(test,@"\b(?:ensure|verify|confirm|expect|assert)\b[^.\r\n]{0,160}\b(?:(?:output|input)\s+(?:is|remains)\s+not\s+(?:encoded|escaped)(?!\s+(?:twice|again|a second time))|(?:they|characters|special\s+characters)\s+are\s+not\s+properly\s+(?:escaped|encoded))\b",RegexOptions.IgnoreCase))
                return "The proposed XSS tests expect output to remain unencoded or improperly escaped. The fixed behavior should reject unsafe input or render it safely for the actual output context; these test expectations cannot support the proposed fix.";
        }
        return null;
    }
}
