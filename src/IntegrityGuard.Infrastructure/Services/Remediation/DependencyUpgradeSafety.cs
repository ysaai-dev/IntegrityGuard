using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
namespace IntegrityGuard.Infrastructure.Services.Remediation;

public sealed record DependencyUpgradeCheck(bool Allowed, bool NeedsUpgrade, string Message);
public static class DependencyUpgradeSafety
{
    public static DependencyUpgradeCheck Check(string path,string package,string target,string content)
    {
        if(!Parse(target,out var wanted))return new(false,false,"The advisory target is not a supported exact version. Review the dependency manually.");
        try
        {
            var versions=Versions(Path.GetFileName(path.Replace('/',Path.DirectorySeparatorChar)),package,content).ToArray();
            if(versions.Length==0)return new(true,false,"Package was not found in this file.");
            if(Path.GetFileName(path).Equals("requirements.txt",StringComparison.OrdinalIgnoreCase) && versions.Length>1)
                return new(false,false,"Multiple requirement pins need manual review; no environment-specific dependency was rewritten.");
            var upgrade=false;
            foreach(var value in versions)
            {
                if(!Parse(value,out var current))
                    return new(false,false,"The current version is a range, a prerelease, or another form IntegrityGuard cannot compare safely. Check the advisory and the version your project resolves. If an update is needed, use your package manager to update the dependency and refresh any lockfile, then run Verify fix.");
                if(current>wanted)return new(false,false,"The current dependency is newer than the advisory target. A downgrade was blocked; refresh and verify the finding.");
                upgrade|=current<wanted;
            }
            if(upgrade && HasResolutionMetadata(path,package,content))
                return new(false,false,"The lockfile contains package resolution or integrity metadata. Regenerate it with the package manager; automatic version relabeling was blocked.");
            return new(true,upgrade,upgrade?"An exact-version upgrade is available.":"The current dependency already meets this target. Verify the finding; no version change is needed.");
        }
        catch(Exception ex) when(ex is System.Text.Json.JsonException or InvalidOperationException or FormatException or ArgumentException)
        {return new(false,false,"The dependency file could not be validated. Review its format before applying a fix.");}
    }
    public static IntegrityGuard.Application.Interfaces.AiAnswerUpdate? EvidenceGuidance(IntegrityGuard.Application.Interfaces.AiFindingContext context)
    {
        string Field(string name)=>context.Fields.FirstOrDefault(f=>f.Name==name)?.Value??"";
        var package=Field("Package");var path=Field("Relative path");var excerpt=Field("Code excerpt");
        if(!IntegrityGuard.Application.Remediation.DependencyManifestPaths.IsDependencyScanner(Field("Scanner")) || string.IsNullOrWhiteSpace(package) || package.Equals("Not recorded",StringComparison.OrdinalIgnoreCase))return null;
        var file=Path.GetFileName(path).ToLowerInvariant();
        if(file is not ("package.json" or "package-lock.json" or "composer.json" or "composer.lock" or "requirements.txt")
            && AiSourceLanguage.HeaderExtension(excerpt) is not ("json" or "lock" or "txt"))return null;
        var target=Field("Fixed version");
        if(string.IsNullOrWhiteSpace(target) || target.Equals("Not recorded",StringComparison.OrdinalIgnoreCase))
            target=IntegrityGuard.Application.Remediation.DependencyUpgradeVersionHints.TryExtractFromText(Field("Description"))
                ??IntegrityGuard.Application.Remediation.DependencyUpgradeVersionHints.TryExtractFromText(Field("Recommendation"))
                ??IntegrityGuard.Application.Remediation.DependencyUpgradeVersionHints.TryExtractFromText(Field("Project details"))??"";
        string? reason=null;
        if(string.IsNullOrWhiteSpace(target))reason="The recorded dependency finding does not supply a patched target version. Include the advisory and a supplied target version in Project details before requesting a replacement. The model must not invent a version or rewrite a lockfile.";
        else if(!string.IsNullOrWhiteSpace(path) && !context.HasOmittedEvidence)
        {
            var check=Check(path,package,target,AiCodeGeneration.ExtractCode(excerpt).Code);
            if(!check.Allowed || !check.NeedsUpgrade)reason=check.Message+" Use Verify fix against current files. If the issue is still detected, include the current scanner match and target evidence before proposing a change.";
        }
        return reason==null?null:new(reason+"\n\nNo replacement was generated or applied. [F1]",true,
            Warning:"Current dependency evidence needs review; local model not used.",Stage:"Repair context needed · dependency evidence",IsClarification:true);
    }

    public static string? CandidateDefect(string path,string before,string after)
    {
        var file=Path.GetFileName(path.Replace('/',Path.DirectorySeparatorChar)).ToLowerInvariant();
        if(file is not ("package.json" or "composer.json" or "requirements.txt" or "package-lock.json" or "composer.lock"))return null;
        if(file is "package-lock.json" or "composer.lock")return "Regenerate lockfiles with the package manager. Unverified AI edits to resolution/integrity metadata cannot be applied.";
        string? Compare(string oldValue,string? newValue)
        {
            if(oldValue==newValue)return null;
            if(newValue==null)return "The proposal removes a dependency. Review the requirement and update it manually; no automatic removal was accepted.";
            if(!Parse(oldValue,out var oldVersion) || !Parse(newValue,out var newVersion))return "The dependency version change cannot be safely compared. Use exact supported versions or review it manually.";
            return newVersion<oldVersion?"The proposed dependency change is a downgrade. Refresh and verify the finding; no file was changed.":null;
        }
        try
        {
            if(file=="requirements.txt")
            {
                Dictionary<string,string> Pins(string value)=>Regex.Matches(value,@"(?m)^\s*(?<name>[A-Za-z0-9_.-]+)\s*==\s*(?<version>[^\s#]+)").ToDictionary(m=>m.Groups["name"].Value,m=>m.Groups["version"].Value,StringComparer.OrdinalIgnoreCase);
                var old=Pins(before);var current=Pins(after);
                foreach(var pin in old)if(Compare(pin.Value,current.GetValueOrDefault(pin.Key)) is {} defect)return defect;
            }
            else
            {
                var old=JsonNode.Parse(before)!.AsObject();var current=JsonNode.Parse(after)!.AsObject();
                foreach(var section in file=="package.json"?new[]{"dependencies","devDependencies","optionalDependencies"}:new[]{"require","require-dev"})
                    if(old[section] is JsonObject dependencies)
                        foreach(var pin in dependencies)
                            if(Compare(pin.Value!.GetValue<string>(),(current[section] as JsonObject)?[pin.Key]?.GetValue<string>()) is {} defect)return defect;
            }
        }
        catch(Exception error) when(error is System.Text.Json.JsonException or InvalidOperationException or ArgumentException or NullReferenceException)
        {return "The dependency files could not be compared safely. Review their syntax and duplicate entries before applying.";}
        return null;
    }
    private static bool HasResolutionMetadata(string path,string package,string content)
    {
        var file=Path.GetFileName(path.Replace('/',Path.DirectorySeparatorChar)).ToLowerInvariant();
        if(file is not ("package-lock.json" or "composer.lock"))return false;
        var root=JsonNode.Parse(content)!.AsObject();
        bool Resolved(JsonObject obj)=>obj["resolved"]!=null || obj["integrity"]!=null || obj["dist"]!=null || obj["source"]!=null;
        if(file=="package-lock.json")
        {
            if(root["packages"] is JsonObject packages && packages.Any(p=>p.Key.EndsWith("/"+package,StringComparison.OrdinalIgnoreCase) && p.Value is JsonObject obj && Resolved(obj)))return true;
            return root["dependencies"] is JsonObject deps && deps[package] is JsonObject entry && Resolved(entry);
        }
        return new[]{"packages","packages-dev"}.Any(name=>root[name] is JsonArray array && array.OfType<JsonObject>().Any(obj=>obj["name"]?.GetValue<string>()?.Equals(package,StringComparison.OrdinalIgnoreCase)==true && Resolved(obj)));
    }
    private static bool Parse(string value,out Version version)
    {
        version=new Version(0,0,0);
        if(!Regex.IsMatch(value,@"\A[vV]?[0-9]+\.[0-9]+(?:\.[0-9]+){0,2}\z"))return false;
        if(!Version.TryParse(value.TrimStart('v','V'),out var parsed))return false;
        version=new Version(parsed.Major,parsed.Minor,Math.Max(parsed.Build,0),Math.Max(parsed.Revision,0));return true;
    }
    internal static IEnumerable<string> Versions(string file,string package,string content)
    {
        if(file.Equals("requirements.txt",StringComparison.OrdinalIgnoreCase))
        {
            foreach(var line in content.Split('\n'))
            {
                var match=Regex.Match(line,@"^\s*(?<name>[A-Za-z0-9_.-]+)\s*==\s*(?<version>[^\s#]+)");
                if(match.Success && match.Groups["name"].Value.Equals(package,StringComparison.OrdinalIgnoreCase))yield return match.Groups["version"].Value;
            }
            yield break;
        }
        var root=JsonNode.Parse(content)?.AsObject()??throw new FormatException();
        string? Text(JsonNode? node)=>node?.GetValue<string>();
        if(file.Equals("package.json",StringComparison.OrdinalIgnoreCase))
        {
            foreach(var section in new[]{"dependencies","devDependencies"})
                if(root[section] is JsonObject values && Text(values[package]) is { } value)yield return value;
        }
        else if(file.Equals("package-lock.json",StringComparison.OrdinalIgnoreCase))
        {
            if(root["packages"] is JsonObject packages)
            {
                if(packages[""] is JsonObject main && main["dependencies"] is JsonObject deps && Text(deps[package]) is {} declared)yield return declared;
                foreach(var pair in packages)
                    if(pair.Key.EndsWith("/"+package,StringComparison.OrdinalIgnoreCase) && pair.Value is JsonObject obj && Text(obj["version"]) is {} v)yield return v;
            }
            if(root["dependencies"] is JsonObject old && old[package] is JsonObject entry && Text(entry["version"]) is {} version)yield return version;
        }
        else if(file.Equals("composer.json",StringComparison.OrdinalIgnoreCase))
        {
            if(root["require"] is JsonObject require)
                foreach(var pair in require)if(pair.Key.Equals(package,StringComparison.OrdinalIgnoreCase) && Text(pair.Value) is {} value)yield return value;
        }
        else if(file.Equals("composer.lock",StringComparison.OrdinalIgnoreCase))
        {
            foreach(var name in new[]{"packages","packages-dev"})
                if(root[name] is JsonArray array)
                    foreach(var item in array.OfType<JsonObject>())if(Text(item["name"])?.Equals(package,StringComparison.OrdinalIgnoreCase)==true && Text(item["version"]) is {} value)yield return value;
        }
        else throw new FormatException();
    }
}
