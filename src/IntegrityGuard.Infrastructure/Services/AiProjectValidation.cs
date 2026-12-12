using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

public sealed record AiValidationCommand(AiCodeCheckKind Kind,string Executable,string[] Arguments,int TimeoutSeconds=60);
public sealed record AiValidationProfile(string ProjectRoot,string RelativePath,AiValidationCommand[] Commands)
{
    public bool CompareFunctionalBaseline { get; init; }
    public bool UseConfiguredRescan { get; init; }
}
public sealed record AiProjectValidationResult(IReadOnlyList<AiCodeValidationCheck> Checks,string Diagnostics,string RevisionQuestion);

/// <summary>Executes only user-selected profile commands in a bounded temporary project copy.
/// A separate directory is not an OS security sandbox. Never accepts model-proposed commands.</summary>
public static class AiProjectValidation
{
    public static AiValidationProfile Load(string path)
    {
        if(new FileInfo(path).Length>32768) throw new InvalidDataException("Validation profile is too large.");
        var profile=JsonSerializer.Deserialize<AiValidationProfile>(File.ReadAllText(path),new JsonSerializerOptions{PropertyNameCaseInsensitive=true,Converters={new JsonStringEnumConverter()}})
            ?? throw new InvalidDataException("Invalid validation profile.");
        var root=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!,profile.ProjectRoot));
        Validate(profile with { ProjectRoot=root });
        return profile with {ProjectRoot=root};
    }
    internal static void Validate(AiValidationProfile profile)
    {
        if(!Directory.Exists(profile.ProjectRoot) || profile.Commands is not {Length:<=4} || profile.Commands.Length==0 && !profile.UseConfiguredRescan) throw new InvalidDataException("Select an existing project root and one to four validation commands.");
        Inside(profile.ProjectRoot,profile.RelativePath);
        if(profile.UseConfiguredRescan && profile.Commands.Any(c=>c?.Kind==AiCodeCheckKind.TargetedRescan))throw new InvalidDataException("Choose either the configured scanner or a custom targeted-rescan command.");
        if(profile.CompareFunctionalBaseline && !profile.Commands.Any(c=>c?.Kind==AiCodeCheckKind.ProjectTests))
            throw new InvalidDataException("Select functional tests before enabling original/candidate behavior comparison.");
        if(profile.Commands.Any(c=>c==null) || profile.Commands.Select(c=>c.Kind).Distinct().Count()!=profile.Commands.Length) throw new InvalidDataException("Duplicate or missing validation commands are not allowed.");
        foreach(var command in profile.Commands)
            if(command.Kind==AiCodeCheckKind.SourceIntegrity || !Enum.IsDefined(command.Kind)
                || string.IsNullOrWhiteSpace(command.Executable) || command.Arguments==null || command.Arguments.Length>64
                || command.TimeoutSeconds is <1 or >120 || command.Arguments.Any(a=>a==null || a.Length>4096))
                throw new InvalidDataException("Invalid command or timeout. Source integrity is checked by the application.");
    }
    private static string Inside(string root,string relative)
    {
        if(string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative) || relative.Contains(':')) throw new InvalidDataException("A relative project file path is required.");
        var full=Path.GetFullPath(Path.Combine(root,relative));var rel=Path.GetRelativePath(root,full);
        if(rel==".." || rel.StartsWith(".."+Path.DirectorySeparatorChar) || Path.IsPathRooted(rel)) throw new InvalidDataException("Project path escapes its root.");
        return full;
    }
    public static async Task<AiProjectValidationResult> RunAsync(AiValidationProfile profile,AiCodeProposalReview review,CancellationToken cancellationToken,Func<string,string,CancellationToken,Task<AiCodeValidationCheck>>? configuredRescan=null)
    {
        Validate(profile);
        if(profile.UseConfiguredRescan && configuredRescan==null)throw new InvalidDataException("This setup requires the configured reporting scanner and current approved finding context.");
        if(review.NeedsCompletion || review.ValidationChecks.Any(c=>c.Kind==AiCodeCheckKind.SourceIntegrity && c.Status==AiCodeCheckStatus.Failed)) throw new InvalidDataException("Complete or revise this proposal before validation.");
        using var budget=CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);budget.CancelAfter(TimeSpan.FromMinutes(5));
        var token=budget.Token;
        var temporary=Path.Combine(Path.GetTempPath(),"IntegrityGuard-yAI-"+Guid.NewGuid().ToString("N"));
        var copy=Path.Combine(temporary,"candidate");
        var baselineCopy=Path.Combine(temporary,"baseline");
        var tempRelative=Path.GetRelativePath(Path.GetFullPath(profile.ProjectRoot),temporary);
        if(tempRelative!=".." && !tempRelative.StartsWith(".."+Path.DirectorySeparatorChar) && !Path.IsPathRooted(tempRelative))
            throw new InvalidDataException("Choose a project root that does not contain the temporary validation directory.");
        var checks=review.ValidationChecks.ToDictionary(c=>c.Kind);var diagnostics=new StringBuilder();var failedOutput=new List<string>();
        foreach(var kind in new[]{AiCodeCheckKind.ProjectTests,AiCodeCheckKind.AttackRegression,AiCodeCheckKind.TargetedRescan})
            checks[kind]=new(kind,AiCodeCheckStatus.NotRun,"No command has run for this validation attempt.");
        try
        {
            Directory.CreateDirectory(temporary);
            long bytes=0;int files=0;int directories=0;
            void Copy(string directory,string destination)
            {
                token.ThrowIfCancellationRequested();
                if(++directories>4000)throw new IOException("Too many project directories.");
                if((File.GetAttributes(directory)&FileAttributes.ReparsePoint)!=0) throw new IOException("Linked project directories are not supported.");
                Directory.CreateDirectory(destination);
                foreach(var item in Directory.EnumerateFileSystemEntries(directory))
                {
                    token.ThrowIfCancellationRequested();var name=Path.GetFileName(item);
                    if(new[]{".git",".svn","node_modules","bin","obj",".venv","venv","target"}.Contains(name,StringComparer.OrdinalIgnoreCase)) continue;
                    if((File.GetAttributes(item)&FileAttributes.ReparsePoint)!=0) throw new IOException("Linked project entries are not supported.");
                    if(Directory.Exists(item)){Copy(item,Path.Combine(destination,name));continue;}
                    if(name.StartsWith(".env",StringComparison.OrdinalIgnoreCase) || name.Contains("secret",StringComparison.OrdinalIgnoreCase)
                        || name.Contains("credential",StringComparison.OrdinalIgnoreCase) || new[]{".key",".pem",".pfx",".p12",".iglicense"}.Contains(Path.GetExtension(name),StringComparer.OrdinalIgnoreCase)) continue;
                    bytes+=new FileInfo(item).Length;
                    if(++files>2000 || bytes>50*1024*1024) throw new IOException("Validation copy exceeds 2,000 files or 50 MB. Select a smaller project root.");
                    File.Copy(item,Path.Combine(destination,name));
                }
            }
            Copy(profile.ProjectRoot,copy);
            var scannerOriginal=Path.Combine(temporary,"scanner-original");
            if(profile.UseConfiguredRescan){bytes=0;files=0;directories=0;Copy(copy,scannerOriginal);}
            var target=Inside(copy,profile.RelativePath);
            if(!File.Exists(target)) throw new IOException("The target source file was excluded or is missing.");
            var data=await File.ReadAllBytesAsync(target,token);
            if(data.Contains((byte)0)) throw new IOException("Only UTF-8 source text is supported for validation copies.");
            var text=new UTF8Encoding(false,true).GetString(data);var bom=text.StartsWith('\uFEFF');if(bom)text=text[1..];
            var before=AiCodeGeneration.ExtractCode(review.OriginalExcerpt).Code.TrimEnd('\n');
            var after=review.ProposedCode.TrimEnd('\r','\n');
            if(text.Contains("\r\n")) { before=before.Replace("\r\n","\n").Replace("\n","\r\n");after=after.Replace("\r\n","\n").Replace("\n","\r\n"); }
            var changed=AiFocusedEdits.Apply(text,[new(before,after)]);
            // Attack checks must reproduce on the original copy, not merely pass on the candidate.
            var attack=profile.Commands.FirstOrDefault(c=>c.Kind==AiCodeCheckKind.AttackRegression);
            var reproduced=false;
            var functional=profile.CompareFunctionalBaseline?profile.Commands.FirstOrDefault(c=>c.Kind==AiCodeCheckKind.ProjectTests):null;
            var functionalBaselinePassed=true;
            if(attack!=null || functional!=null)
            {
                bytes=0;files=0;directories=0;Copy(copy,baselineCopy);
                if(functional!=null)
                {
                    var baseline=await Execute(functional,baselineCopy,token);
                    functionalBaselinePassed=baseline.ExitCode==0;
                    diagnostics.AppendLine("Functional baseline: exit "+baseline.ExitCode+"\n"+baseline.Output);
                    if(!functionalBaselinePassed)failedOutput.Add("Functional baseline: "+baseline.Output);
                }
                if(attack!=null)
                {
                    // Keep baseline commands independent: functional tests may modify their copy.
                    var attackCopy=functional==null?baselineCopy:Path.Combine(temporary,"attack-baseline");
                    if(functional!=null){bytes=0;files=0;directories=0;Copy(copy,attackCopy);}
                    var baseline=await Execute(attack,attackCopy,token);
                    reproduced=baseline.ExitCode!=0 && baseline.Output.Contains("YAI_ATTACK_REPRODUCED",StringComparison.Ordinal);
                    diagnostics.AppendLine("Attack baseline: "+baseline.Output);
                    if(!reproduced)failedOutput.Add("Attack baseline: "+baseline.Output);
                }
            }
            await File.WriteAllTextAsync(target,changed,new UTF8Encoding(bom),token);
            if(profile.UseConfiguredRescan)
            {
                var scan=await configuredRescan!(scannerOriginal,copy,token);
                if(scan.Kind!=AiCodeCheckKind.TargetedRescan)throw new InvalidDataException("The configured scanner returned an invalid check kind.");
                checks[AiCodeCheckKind.TargetedRescan]=scan;diagnostics.AppendLine("Configured rescan: "+scan.StatusText+" — "+scan.Detail);
            }
            foreach(var command in profile.Commands)
            {
                var run=await Execute(command,copy,token);
                var passed=run.ExitCode==0 && (command.Kind!=AiCodeCheckKind.ProjectTests || functionalBaselinePassed) && (command.Kind!=AiCodeCheckKind.AttackRegression
                    || reproduced && run.Output.Contains("YAI_ATTACK_BLOCKED",StringComparison.Ordinal))
                    && (command.Kind!=AiCodeCheckKind.TargetedRescan || run.Output.Contains("YAI_FINDING_CLEARED",StringComparison.Ordinal));
                checks[command.Kind]=new(command.Kind,passed?AiCodeCheckStatus.Passed:AiCodeCheckStatus.Failed,
                    command.Kind==AiCodeCheckKind.ProjectTests && !functionalBaselinePassed?"The original copy failed the selected functional tests. Inspect the baseline/harness; candidate success alone cannot establish preserved behavior.":
                    command.Kind==AiCodeCheckKind.AttackRegression && !reproduced?"The baseline did not demonstrate the attack; remediation is unproven.":"Temporary project copy: exit code "+run.ExitCode+". Review the command scope and output.");
                diagnostics.AppendLine(command.Kind+": exit "+run.ExitCode+"\n"+run.Output);
                if(!passed)failedOutput.Add(command.Kind+": "+run.Output);
            }
            foreach(var kind in Enum.GetValues<AiCodeCheckKind>())
                if(!checks.ContainsKey(kind)) checks[kind]=new(kind,AiCodeCheckStatus.NotRun,"No project command was selected for this check.");
            if(!(await File.ReadAllBytesAsync(Inside(profile.ProjectRoot,profile.RelativePath),token)).SequenceEqual(data))
                checks[AiCodeCheckKind.SourceIntegrity]=new(AiCodeCheckKind.SourceIntegrity,AiCodeCheckStatus.Failed,"The working source changed during validation. Refresh context and validate again.");
            var output=diagnostics.ToString();if(output.Length>12000) output=output[..12000]+"\n[Validation output shortened]";
            return new(checks.Values.ToArray(),output,AiRepairFeedback.Question(checks.Values.ToArray(),failedOutput));
        }
        finally
        {
            // Delete only this owned GUID directory. Do not follow links created by project commands.
            void Remove(string directory)
            {
                if((File.GetAttributes(directory)&FileAttributes.ReparsePoint)!=0){Directory.Delete(directory);return;}
                foreach(var entry in Directory.EnumerateFileSystemEntries(directory))
                    if((File.GetAttributes(entry)&FileAttributes.Directory)!=0)
                    { if((File.GetAttributes(entry)&FileAttributes.ReparsePoint)!=0)Directory.Delete(entry);else Remove(entry); }
                    else File.Delete(entry);
                Directory.Delete(directory);
            }
            try {if(Directory.Exists(temporary))Remove(temporary);} catch(IOException){} catch(UnauthorizedAccessException){}
        }
    }
    private static async Task<(int ExitCode,string Output)> Execute(AiValidationCommand command,string directory,CancellationToken token)
    {
        var start=new ProcessStartInfo(command.Executable){WorkingDirectory=directory,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
        foreach(var argument in command.Arguments) start.ArgumentList.Add(argument);
        using var process=Process.Start(start)??throw new IOException("Could not start selected validation command.");
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(command.TimeoutSeconds));
        async Task<string> Read(StreamReader reader)
        {
            var output=new StringBuilder();var buffer=new char[2048];int count;
            while((count=await reader.ReadAsync(buffer,timeout.Token))>0) if(output.Length<6000)output.Append(buffer,0,Math.Min(count,6000-output.Length));
            return output.ToString();
        }
        var stdout=Read(process.StandardOutput);var stderr=Read(process.StandardError);
        try {await process.WaitForExitAsync(timeout.Token);return(process.ExitCode,(await stdout)+"\n"+(await stderr));}
        catch(OperationCanceledException)
        {
            try {process.Kill(entireProcessTree:true);}catch(InvalidOperationException){}
            try {await Task.WhenAll(stdout,stderr);}catch(OperationCanceledException){}
            token.ThrowIfCancellationRequested();return(-1,"Validation command timed out.");
        }
    }
}
