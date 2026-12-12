using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Scanner.Abstractions;
using IntegrityGuard.Scanner.Models;
using IntegrityGuard.Scanner.Semgrep;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed record AiConfiguredRescanPlan(bool Available,string Message,string? Executable=null);
public sealed record AiRescanTarget(string Scanner,string Rule,string RelativePath);

/// <summary>Reuses configured adapters without persistence, installation or settings changes.</summary>
public sealed class AiConfiguredRescanService(IEnumerable<ISecurityScanner> scanners,SemgrepExecutableResolver resolver,IOptions<IntegrityGuardOptions> options)
{
    public AiConfiguredRescanPlan Describe(string? scanner,string? rule)
    {
        if(!string.Equals(scanner,"Semgrep",StringComparison.OrdinalIgnoreCase))
            return new(false,"Automatic project-copy rescan currently supports Semgrep findings. Other scanners can use Advanced checks or Verify fix after a reviewed change.");
        if(string.IsNullOrWhiteSpace(rule) || rule.Equals("Not recorded",StringComparison.OrdinalIgnoreCase))return new(false,"Include the recorded Rule field to prepare a targeted rescan.");
        if(!options.Value.EnableSecurityScans || !options.Value.EnableSemgrepScanner)return new(false,"Semgrep is disabled. Review Settings → Security; setup will not enable it automatically.");
        if(scanners.Count(s=>s.Name.Equals("Semgrep",StringComparison.OrdinalIgnoreCase))!=1)return new(false,"The configured Semgrep adapter is unavailable.");
        var executable=resolver.ResolveExecutablePath();
        return executable==null?new(false,"Configured Semgrep was not found. Review Settings → Security or the official setup link.")
            :new(true,"Available: reuse configured Semgrep and its current rules on separate original and proposed project copies. The original must reproduce this rule/file. This does not change Current findings or prove behavior is preserved. Scanning may access the network.",executable);
    }
    public async Task<AiCodeValidationCheck> RunAsync(AiRescanTarget target,string originalRoot,string candidateRoot,CancellationToken token,IProgress<string>? progress=null)
    {
        AiCodeValidationCheck Result(AiCodeCheckStatus status,string detail)=>new(AiCodeCheckKind.TargetedRescan,status,detail);
        var plan=Describe(target.Scanner,target.Rule);
        if(!plan.Available)return Result(AiCodeCheckStatus.NotRun,plan.Message);
        var scanner=scanners.Single(s=>s.Name.Equals("Semgrep",StringComparison.OrdinalIgnoreCase));
        try
        {
            token.ThrowIfCancellationRequested();
            progress?.Report("Rescan: checking the original copy with configured Semgrep…");
            var original=await scanner.ScanAsync(new(){ScanId=Guid.NewGuid(),TargetRootPath=originalRoot},token);
            token.ThrowIfCancellationRequested();
            if(!original.Success)return Result(AiCodeCheckStatus.Failed,"Semgrep could not complete the original-copy scan. The fix is not verified.");
            var before=Read(original,originalRoot,target);
            if(before==null)return Result(AiCodeCheckStatus.NotRun,"Original scan did not provide a complete, error-free report covering the affected file. No clearance is inferred.");
            if(!before.Value)return Result(AiCodeCheckStatus.NotRun,"The original copy did not reproduce the selected rule/file. Check the finding, rules and exclusions; absence on a candidate would not verify this fix.");
            progress?.Report("Rescan: checking the proposed copy with configured Semgrep…");
            var candidate=await scanner.ScanAsync(new(){ScanId=Guid.NewGuid(),TargetRootPath=candidateRoot},token);
            token.ThrowIfCancellationRequested();
            if(!candidate.Success)return Result(AiCodeCheckStatus.Failed,"Semgrep could not complete the proposed-copy scan. The fix is not verified.");
            var after=Read(candidate,candidateRoot,target);
            if(after==null)return Result(AiCodeCheckStatus.NotRun,"Proposed scan did not provide a complete, error-free report covering the affected file. Skipped or incomplete scans are not passes.");
            return after.Value?Result(AiCodeCheckStatus.Failed,"The selected Semgrep rule is still detected in the affected file on the proposed copy.")
                :Result(AiCodeCheckStatus.Passed,"Configured Semgrep reproduced the selected rule/file on the original and did not detect it on the proposed copy. This covers scanner evidence only; functional and attack tests are separate. Current findings were not changed.");
        }
        catch(OperationCanceledException){throw;}
        catch(Exception ex) when(ex is IOException or JsonException or InvalidOperationException or ArgumentException)
        {return Result(AiCodeCheckStatus.Failed,"Configured Semgrep rescan could not complete. Inspect scanner setup and retry manually; no clearance is inferred.");}
    }
    private static bool? Read(SecurityScanResult result,string root,AiRescanTarget target)
    {
        if(result.ScannerName!="Semgrep" || string.IsNullOrWhiteSpace(result.RawOutput))return null;
        using var json=JsonDocument.Parse(result.RawOutput);
        var data=json.RootElement;
        if(data.ValueKind!=JsonValueKind.Object || !data.TryGetProperty("results",out var findings) || findings.ValueKind!=JsonValueKind.Array
            || !data.TryGetProperty("errors",out var errors) || errors.ValueKind!=JsonValueKind.Array || errors.GetArrayLength()!=0
            || !data.TryGetProperty("paths",out var paths) || paths.ValueKind!=JsonValueKind.Object
            || !paths.TryGetProperty("scanned",out var scanned) || scanned.ValueKind!=JsonValueKind.Array)return null;
        string? Normalize(string? path)
        {
            if(path==null)return null;
            var full=Path.GetFullPath(Path.Combine(root,path.Replace('\\',Path.DirectorySeparatorChar).Replace('/',Path.DirectorySeparatorChar)));
            var relative=Path.GetRelativePath(root,full);
            if(relative==".." || relative.StartsWith(".."+Path.DirectorySeparatorChar) || Path.IsPathRooted(relative))return null;
            return relative;
        }
        var expected=Normalize(target.RelativePath);if(expected==null)return null;
        bool SamePath(string? path)=>Normalize(path) is { } relative && relative.Equals(expected,OperatingSystem.IsWindows()?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal);
        if(!scanned.EnumerateArray().Any(p=>p.ValueKind==JsonValueKind.String && SamePath(p.GetString())))return null;
        var matched=false;
        foreach(var finding in findings.EnumerateArray())
        {
            if(finding.ValueKind!=JsonValueKind.Object || !finding.TryGetProperty("check_id",out var rule) || rule.ValueKind!=JsonValueKind.String
                || !finding.TryGetProperty("path",out var file) || file.ValueKind!=JsonValueKind.String)return null;
            if(Normalize(file.GetString())==null)return null;
            if(IntegrityGuard.Scanner.Semgrep.SemgrepJsonOutputParser.RuleId(rule.GetString())==target.Rule && SamePath(file.GetString()))matched=true;
        }
        return matched;
    }
}
