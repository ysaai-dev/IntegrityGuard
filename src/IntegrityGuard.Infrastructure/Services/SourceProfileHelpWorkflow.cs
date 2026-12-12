using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

public static class SourceProfileHelpWorkflow
{
    public const string Title = "Link source profiles to a monitored folder";
    public static bool IsRequested(string question) => Regex.IsMatch(question, @"\blink(?:s|ed|ing)?\b", RegexOptions.IgnoreCase)
        && Regex.IsMatch(question, @"\bprofiles?\b", RegexOptions.IgnoreCase)
        && Regex.IsMatch(question, @"\b(source|ftp|github)\b", RegexOptions.IgnoreCase);
    public static bool IsComplete(string answer) => answer.Contains("Monitored Folders", StringComparison.OrdinalIgnoreCase)
        && answer.Contains("Actions", StringComparison.OrdinalIgnoreCase)
        && answer.Contains("Link source profiles", StringComparison.OrdinalIgnoreCase)
        && answer.Contains("Save links", StringComparison.OrdinalIgnoreCase)
        && !Regex.IsMatch(answer, @"\b(?:connect to the server|enter (?:server details|credentials)|browse the remote)\b", RegexOptions.IgnoreCase);
}
