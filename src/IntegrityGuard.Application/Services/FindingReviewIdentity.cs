using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IntegrityGuard.Application.Models;
namespace IntegrityGuard.Application.Services;
public static class FindingReviewIdentity
{
    public const string Prefix = "FindingReview:";
    public static string Key(VulnerabilityFindingListItem finding) => Prefix + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new object?[]
    { finding.TargetRootPath.ToUpperInvariant(), finding.Scanner.ToUpperInvariant(), finding.RuleId, finding.RelativePath.Replace('\\','/').ToUpperInvariant(), finding.LineNumber, finding.Cve, finding.PackageName }))));
}
