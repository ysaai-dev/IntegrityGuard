using IntegrityGuard.Scanner.Models;

namespace IntegrityGuard.Scanner.Parsing;

public interface IScannerOutputParser
{
    string ScannerName { get; }

    IReadOnlyList<NormalizedFinding> Parse(string rawOutput);
}
