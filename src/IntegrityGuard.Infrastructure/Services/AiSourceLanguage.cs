using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Selects optional validators; never limits generation languages.</summary>
public static class AiSourceLanguage
{
    public static string? HeaderExtension(string original)
    {
        var match=Regex.Match(original,@"\A(?:Read-only snapshot|Current disk snapshot)[^\r\n]*?File type:\s*\.(?<extension>[a-zA-Z0-9]+)\b",RegexOptions.IgnoreCase);
        return match.Success?match.Groups["extension"].Value.ToLowerInvariant():null;
    }
    public static bool FullPhp(string code,string? original=null)
    {
        var extension=original==null?null:HeaderExtension(original);
        if(extension!=null && extension is not ("php" or "phtml")) return false;
        return Regex.IsMatch(code.TrimStart(),@"\A<\?(?:php(?:\s|$)|=)",RegexOptions.IgnoreCase);
    }
    public static bool JavaScript(string original,string declared)
    {
        if(HeaderExtension(original) is { } extension) return extension is "js" or "mjs" or "cjs";
        return declared.Trim().ToLowerInvariant() is "javascript" or "js";
    }
}
