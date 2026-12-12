namespace IntegrityGuard.Application.Interfaces;

public interface IExclusionService
{
    IReadOnlyList<string> GetDefaultExclusions();
    bool IsExcluded(string relativePath, IReadOnlyList<string> patterns);
    bool MatchesPattern(string relativePath, string pattern);
}
