using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>
/// Syntax check for C# proposals. Approved excerpts are usually a window of a file, so edge errors (an unclosed method
/// or class) are expected; only errors the replacement adds beyond those of the original window are reported.
/// </summary>
public static class AiCSharpSyntax
{
    private static readonly CSharpParseOptions Options = new(LanguageVersion.Preview, DocumentationMode.None, SourceCodeKind.Script);

    public static bool Applies(string original, string declared) =>
        AiSourceLanguage.HeaderExtension(original) is { } extension
            ? extension is "cs" or "csx"
            : declared.Trim().ToLowerInvariant() is "c#" or "csharp" or "cs";

    public static string? IntroducedError(string originalCode, string proposed)
    {
        var before = Errors(originalCode).GroupBy(d => d.Id).ToDictionary(g => g.Key, g => g.Count());
        var added = Errors(proposed).GroupBy(d => d.Id)
            .FirstOrDefault(g => g.Count() > before.GetValueOrDefault(g.Key));
        if (added is null) return null;
        var first = added.Skip(before.GetValueOrDefault(added.Key)).First();
        var line = first.Location.GetLineSpan().StartLinePosition.Line + 1;
        return $"The proposed C# replacement does not parse: {first.Id} {first.GetMessage(System.Globalization.CultureInfo.InvariantCulture)} (replacement line {line}). No code was accepted.";
    }

    public static IReadOnlyList<Diagnostic> Errors(string code) => CSharpSyntaxTree.ParseText(code, Options).GetDiagnostics()
        .Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();

    /// <summary>
    /// Semantic errors the patched file adds. A file that already does not compile stays acceptable when the patch
    /// does not add errors. Parse-only checks miss a second declaration of the same local and a use of a removed name.
    /// </summary>
    public static string? AddedCompileError(string originalCode, string patchedCode, bool requireCompilableOriginal = false)
    {
        var before = CompileErrors(originalCode);
        if (requireCompilableOriginal && before.Count > 0) return null;
        var after = CompileErrors(patchedCode);
        if (after.Count <= before.Count) return null;
        var known = before.Select(d => d.Id + "\n" + d.GetMessage(CultureInfo.InvariantCulture)).ToHashSet(StringComparer.Ordinal);
        var added = after.FirstOrDefault(d => !known.Contains(d.Id + "\n" + d.GetMessage(CultureInfo.InvariantCulture))) ?? after[0];
        var line = added.Location.GetLineSpan().StartLinePosition.Line + 1;
        return $"C# compile error: {added.Id} {added.GetMessage(CultureInfo.InvariantCulture)} at line {line}";
    }

    private static readonly MetadataReference[] References = TrustedReferences();

    private static IReadOnlyList<Diagnostic> CompileErrors(string code)
    {
        var tree = CSharpSyntaxTree.ParseText(code, new CSharpParseOptions(LanguageVersion.Preview));
        var compilation = CSharpCompilation.Create("IntegrityGuardVerify", [tree], References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        return compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
    }

    private static MetadataReference[] TrustedReferences()
    {
        var list = new List<MetadataReference>();
        if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string raw)
        {
            foreach (var path in raw.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                try { list.Add(MetadataReference.CreateFromFile(path)); }
                catch (Exception ex) when (ex is IOException or ArgumentException or BadImageFormatException or InvalidOperationException) { }
            }
        }
        return list.ToArray();
    }
}
