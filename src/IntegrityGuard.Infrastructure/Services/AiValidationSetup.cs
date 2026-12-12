using System.Xml;
using System.Xml.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

public sealed record AiSuggestedValidation(AiCodeCheckKind Kind,string? Executable,string[] Arguments,string Explanation);
public sealed record AiValidationToolGuide(string Name,string? SetupUrl,string? Executable,string Instructions);
public sealed record AiValidationDiscovery(IReadOnlyList<string> ProjectHints,IReadOnlyList<AiSuggestedValidation> Suggestions);

/// <summary>Reads bounded top-level project metadata and PATH. Never executes tools or project code.</summary>
public static class AiValidationSetup
{
    public static IReadOnlyList<AiCodeValidationCheck> ResetSuccessfulChecks(IReadOnlyList<AiCodeValidationCheck> checks) =>
        checks.Select(c=>c.Kind!=AiCodeCheckKind.SourceIntegrity && c.Status==AiCodeCheckStatus.Passed
            ?c with {Status=AiCodeCheckStatus.NotRun,Detail="New setup saved; rerun this check."}:c).ToArray();
    public static string? FindTool(string name)
    {
        // Read registered paths too, so Check again can see installations made after this app started.
        var paths=new[]{Environment.GetEnvironmentVariable("PATH"),Environment.GetEnvironmentVariable("PATH",EnvironmentVariableTarget.User),Environment.GetEnvironmentVariable("PATH",EnvironmentVariableTarget.Machine)};
        foreach(var directory in string.Join(Path.PathSeparator,paths).Split(Path.PathSeparator).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var path=directory.Trim().Trim('"');if(!Path.IsPathRooted(path))continue;
            try {var candidate=Path.Combine(path,name+".exe");if(File.Exists(candidate))return Path.GetFullPath(candidate);}
            catch(ArgumentException){}catch(NotSupportedException){}
        }
        return null;
    }
    public static bool IsToolFileAvailable(string? path)=>!string.IsNullOrWhiteSpace(path) && Path.IsPathRooted(path) && File.Exists(path);
    public static AiValidationToolGuide ToolGuide(AiCodeCheckKind kind,string target,string? scanner,AiSuggestedValidation? suggestion=null,Func<string,string?>? resolve=null)
    {
        resolve??=FindTool;
        if(kind==AiCodeCheckKind.AttackRegression)
            return new("Project-specific attack test",null,null,"Needs project-specific setup. A developer must provide a test that reproduces this attack on the original and proves it is blocked by the fix. Installing a tool does not create this test.");
        string? tool=null;
        if(kind==AiCodeCheckKind.TargetedRescan)
            tool=scanner?.Trim().ToLowerInvariant() switch {"semgrep"=>"semgrep","trivy"=>"trivy","dependency-check" or "owasp dependency-check"=>"dependency-check",_=>null};
        else if(suggestion?.Arguments.Any(a=>a.EndsWith(".csproj",StringComparison.OrdinalIgnoreCase))==true)tool="dotnet";
        else if(suggestion?.Arguments.Any(a=>a.EndsWith("npm-cli.js",StringComparison.OrdinalIgnoreCase))==true)tool="node";
        else tool=Path.GetExtension(target).ToLowerInvariant() switch {".php"=>"php",".py"=>"python",".js" or ".mjs" or ".cjs" or ".jsx" or ".ts" or ".tsx"=>"node",".cs" or ".cshtml" or ".razor"=>"dotnet",_=>null};
        var info=tool switch
        {
            "php"=>("PHP","https://www.php.net/manual/en/install.windows.php","Install a PHP version compatible with this project. A syntax check does not run the application."),
            "python"=>("Python","https://www.python.org/downloads/windows/","Use the Python version and dependencies required by this project."),
            "node"=>("Node.js / npm","https://nodejs.org/en/download","Use the Node.js version required by the project. Existing npm scripts may also need project dependencies."),
            "dotnet"=>(".NET SDK","https://dotnet.microsoft.com/en-us/download","Install the SDK version required by this project, not only the runtime. Finding dotnet.exe alone does not confirm that the required SDK is installed."),
            "semgrep"=>("Semgrep","https://semgrep.dev/docs/getting-started","Use the scanner that reported this finding. Follow its official setup and platform requirements."),
            "trivy"=>("Trivy","https://github.com/aquasecurity/trivy/blob/main/docs/getting-started/installation.md","Use the scanner that reported this finding. Follow the official Windows installation instructions."),
            "dependency-check"=>("OWASP Dependency-Check","https://dependency-check.github.io/DependencyCheck/dependency-check-cli/","Follow the official CLI installation and Java requirements. The Windows launcher may need a custom command wrapper."),
            _=>((string Name,string Url,string Help)?)null
        };
        if(info is not { } known)return new("Custom project tool",null,null,kind==AiCodeCheckKind.TargetedRescan
            ?"Needs project-specific setup. No recognized reporting scanner was supplied. Use that scanner's official instructions; do not substitute an unrelated scanner."
            :"Needs project-specific setup. No automatic check is available for this project. A developer can configure its existing tools under Advanced.");
        var executable=suggestion?.Executable??resolve(tool!);
        var instructions=known.Help;
        if(kind==AiCodeCheckKind.TargetedRescan)instructions+=" A developer must configure a check for this specific rule/file and interpret the result. Installing the scanner alone is not a ready rescan.";
        if(kind==AiCodeCheckKind.ProjectTests && suggestion==null)instructions+=" No runnable existing test command was detected. Ask the project maintainer for its test command; installing a runtime does not create tests.";
        return new(known.Name,known.Url,executable,instructions);
    }
    public static AiValidationDiscovery Discover(string root,string target,Func<string,string?>? resolve=null)
    {
        resolve??=FindTool;root=Path.GetFullPath(root);
        if(!Directory.Exists(root) || (File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new IOException("Choose an existing project folder without links.");
        CheckTarget(root,target);
        var hints=new List<string>();var suggestions=new List<AiSuggestedValidation>();
        // Prefer the nearest enclosing project; never guess a sibling project or leave the approved root.
        var metadataRoot=root;
        for(var directory=Path.GetDirectoryName(Path.GetFullPath(Path.Combine(root,target)));directory!=null;directory=Path.GetDirectoryName(directory))
        {
            var local=Directory.EnumerateFiles(directory).Take(128).ToArray();
            if(local.Any(p=>Path.GetExtension(p).Equals(".csproj",StringComparison.OrdinalIgnoreCase) || Path.GetFileName(p).Equals("package.json",StringComparison.OrdinalIgnoreCase)))
            {metadataRoot=directory;break;}
            if(directory.Equals(root,StringComparison.OrdinalIgnoreCase))break;
        }
        var files=Directory.EnumerateFiles(metadataRoot).Take(128).ToArray();
        if(metadataRoot!=root)hints.Add("Enclosing project: "+Path.GetRelativePath(root,metadataRoot));
        string ProjectArgument(string file)=>Path.Combine(".",Path.GetRelativePath(root,file));
        var projects=files.Where(p=>Path.GetExtension(p).Equals(".csproj",StringComparison.OrdinalIgnoreCase)).ToArray();
        if(projects.Length>0)
        {
            hints.Add(projects.Length+" .NET project file(s)");
            if(projects.Length==1)
                suggestions.Add(new(AiCodeCheckKind.Syntax,resolve("dotnet"),["build",ProjectArgument(projects[0])],"Build the detected .NET project. This command may restore packages and use the network when you run it; it does not run functional tests."));
            else hints.Add("Multiple projects: select the intended build project manually.");
        }
        if(projects.Length==1 && ReadMetadata(projects[0]) is { } projectText)
        {
            try
            {
                using var reader=XmlReader.Create(new StringReader(projectText),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null});
                var document=XDocument.Load(reader);
                if(document.Descendants().Any(e=>e.Name.LocalName=="IsTestProject" && e.Value.Trim().Equals("true",StringComparison.OrdinalIgnoreCase)
                    || e.Name.LocalName=="PackageReference" && string.Equals(e.Attribute("Include")?.Value,"Microsoft.NET.Test.Sdk",StringComparison.OrdinalIgnoreCase)))
                    suggestions.Add(new(AiCodeCheckKind.ProjectTests,resolve("dotnet"),["test",ProjectArgument(projects[0])],"Run the existing .NET test project. Review its assertions; passing tests alone do not prove the reported attack is blocked. Running may restore packages."));
            }
            catch(XmlException){hints.Add("Could not read test-project metadata; choose existing test commands manually.");}
        }
        var package=files.FirstOrDefault(p=>Path.GetFileName(p).Equals("package.json",StringComparison.OrdinalIgnoreCase));
        if(package!=null && ReadMetadata(package) is { } packageText)
        {
            try
            {
                using var json=JsonDocument.Parse(packageText);
                if(json.RootElement.ValueKind==JsonValueKind.Object && json.RootElement.TryGetProperty("scripts",out var scripts) && scripts.ValueKind==JsonValueKind.Object)
                {
                    var node=resolve("node");
                    var cli=node!=null && Path.IsPathRooted(node)?Path.Combine(Path.GetDirectoryName(node)!,"node_modules","npm","bin","npm-cli.js"):null;
                    foreach(var (script,kind) in new[]{("build",AiCodeCheckKind.Syntax),("test",AiCodeCheckKind.ProjectTests)})
                        if(scripts.TryGetProperty(script,out var value) && value.ValueKind==JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()))
                        {
                            hints.Add("Existing package script: npm run "+script+". Review the script and any lifecycle hooks before running.");
                            if(cli!=null && File.Exists(cli) && !suggestions.Any(s=>s.Kind==kind))
                                suggestions.Add(new(kind,node,[cli,"--prefix",Path.Combine(".",Path.GetRelativePath(root,metadataRoot)),"run",script],"Run the project's existing npm "+script+" script using installed Node/npm. Scripts can run lifecycle hooks and access the network. Review before selecting; no commands ran during detection."));
                            else hints.Add("For npm "+script+", choose the installed runner and its arguments manually if no runnable suggestion is available.");
                        }
                }
            }
            catch(JsonException){hints.Add("Could not read package scripts; choose existing commands manually.");}
        }
        foreach(var manifest in new[]{"pyproject.toml","package.json","go.mod","Cargo.toml","pom.xml","build.gradle","Gemfile","composer.json"})
            if(files.Any(p=>Path.GetFileName(p).Equals(manifest,StringComparison.OrdinalIgnoreCase)))hints.Add("Found "+manifest);
        if(Path.GetExtension(target).Equals(".py",StringComparison.OrdinalIgnoreCase))
            if(!suggestions.Any(s=>s.Kind==AiCodeCheckKind.Syntax))suggestions.Add(new(AiCodeCheckKind.Syntax,resolve("python"),["-m","py_compile",target],"Compile the selected Python file. This does not check behavior or security."));
        if(new[]{".js",".mjs",".cjs"}.Contains(Path.GetExtension(target),StringComparer.OrdinalIgnoreCase))
            if(!suggestions.Any(s=>s.Kind==AiCodeCheckKind.Syntax))suggestions.Add(new(AiCodeCheckKind.Syntax,resolve("node"),["--check",target],"Check JavaScript syntax with Node. Framework-specific syntax may need the project's own build tool."));
        if(Path.GetExtension(target).Equals(".php",StringComparison.OrdinalIgnoreCase) && !suggestions.Any(s=>s.Kind==AiCodeCheckKind.Syntax))
            suggestions.Add(new(AiCodeCheckKind.Syntax,resolve("php"),["-l",target],"Check PHP syntax in the selected file. This does not run the app, check behavior, or verify the security fix."));
        if(hints.Count==0)hints.Add("No familiar top-level project manifest detected. Configure your project's tools below; all languages remain supported.");
        return new(hints.AsReadOnly(),suggestions.AsReadOnly());
    }
    private static string? ReadMetadata(string path)
    {
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0 || new FileInfo(path).Length>65536)return null;
        return File.ReadAllText(path);
    }
    private static void CheckTarget(string root,string relative)
    {
        if(string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative) || relative.Contains(':'))throw new InvalidDataException("Choose a source file inside the project folder.");
        var path=Path.GetFullPath(Path.Combine(root,relative));var rel=Path.GetRelativePath(root,path);
        if(rel==".." || rel.StartsWith(".."+Path.DirectorySeparatorChar) || Path.IsPathRooted(rel) || !File.Exists(path))throw new InvalidDataException("Choose an existing source file inside the project folder.");
        for(var part=path;part!=null;part=Path.GetDirectoryName(part))
            if((File.GetAttributes(part)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked source paths are not supported.");
    }
    public static AiValidationProfile Create(string root,string target,IEnumerable<AiValidationCommand> commands,bool useConfiguredRescan=false)
    {
        root=Path.GetFullPath(root);CheckTarget(root,target);
        var profile=new AiValidationProfile(root,target,commands.ToArray()){UseConfiguredRescan=useConfiguredRescan};AiProjectValidation.Validate(profile);return profile;
    }
    public static void Save(string destination,AiValidationProfile profile)
    {
        profile=Create(profile.ProjectRoot,profile.RelativePath,profile.Commands,profile.UseConfiguredRescan) with {CompareFunctionalBaseline=profile.CompareFunctionalBaseline};
        AiProjectValidation.Validate(profile);
        destination=Path.GetFullPath(destination);
        var saved=profile with{ProjectRoot=Path.GetRelativePath(Path.GetDirectoryName(destination)!,profile.ProjectRoot)};
        var json=JsonSerializer.Serialize(saved,new JsonSerializerOptions{WriteIndented=true,Converters={new JsonStringEnumConverter()}});
        if(System.Text.Encoding.UTF8.GetByteCount(json)>32768)throw new InvalidDataException("The profile exceeds the 32 KB limit.");
        File.WriteAllText(destination,json,new System.Text.UTF8Encoding(false));
    }
}
