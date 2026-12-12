using System.Diagnostics;
using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Runs one ordinary-input check before a matching model proposal is shown. Other proposals are unchanged.</summary>
public static class AiOrdinaryBehaviorCheck
{
    public readonly record struct Outcome(bool Applies, string? Defect, string Detail)
    {
        public static Outcome NotApplicable { get; } = new(false, null, "");
    }

    public static Outcome Run(string proposed, string original)
    {
        var before = AiCodeGeneration.ExtractCode(original).Code;
        var code = AiCodeGeneration.ExtractCode(proposed).Code;
        if (!before.Contains("def list_products", StringComparison.Ordinal)
            || !code.Contains("def list_products", StringComparison.Ordinal)
            || !Regex.IsMatch(before, @"\bORDER\s+BY\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            return Outcome.NotApplicable;
        if (Regex.IsMatch(code, @"\b(?:os|subprocess|socket|ctypes|shutil|pathlib|requests|urllib)\b|\bopen\s*\(|\beval\s*\(|\bexec\s*\(|__import__"))
            return new(true, "The sort proposal contains operations this check will not execute. No replacement was accepted.",
                "Ordinary sort behavior was not run.");
        var python = Python();
        if (python is null)
            return new(true, "Ordinary sort behavior could not be run because Python is not available. No model replacement was accepted.",
                "Ordinary sort behavior was not run.");
        string? json;
        try { json = Execute(python, code); }
        catch (Exception)
        {
            return new(true, "Ordinary sort behavior did not finish. No model replacement was accepted.",
                "Ordinary sort behavior failed to finish.");
        }
        if (json is null || !json.Contains("\"normalPassed\": true", StringComparison.Ordinal) || !json.Contains("\"attackPassed\": true", StringComparison.Ordinal))
            return new(true, "Ordinary sort behavior failed. Both name and price, ascending and descending, must sort, and an unknown column must be rejected before any SQL runs. No replacement was accepted.",
                "Ordinary sort behavior failed.");
        return new(true, null, "Ordinary sort inputs passed: both columns and directions sorted, and unknown columns were rejected before SQL.");
    }

    private static string? Python()
    {
        foreach (var candidate in new[] { "python", "py" })
        {
            try
            {
                using var probe = Process.Start(new ProcessStartInfo(candidate, candidate == "py" ? "-3 -c \"import sqlite3\"" : "-c \"import sqlite3\"")
                {
                    RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true
                });
                if (probe is null) continue;
                if (!probe.WaitForExit(8000)) { probe.Kill(entireProcessTree: true); continue; }
                if (probe.ExitCode == 0) return candidate;
            }
            catch (Exception) { /* try the next launcher */ }
        }
        return null;
    }

    private static string? Execute(string python, string code)
    {
        var directory = Directory.CreateTempSubdirectory("ig-sort-check");
        try
        {
            var source = Path.Combine(directory.FullName, "candidate.py");
            var checker = Path.Combine(directory.FullName, "check.py");
            File.WriteAllText(source, code);
            File.WriteAllText(checker, Checker);
            var arguments = python == "py"
                ? $"-3 -I \"{checker}\" \"{source}\""
                : $"-I \"{checker}\" \"{source}\"";
            using var process = Process.Start(new ProcessStartInfo(python, arguments)
            {
                WorkingDirectory = directory.FullName,
                RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true
            });
            if (process is null) return null;
            if (!process.WaitForExit(8000)) { process.Kill(entireProcessTree: true); return null; }
            var output = process.StandardOutput.ReadToEnd();
            return output.Length == 0 ? null : output;
        }
        finally { try { directory.Delete(true); } catch (IOException) { } }
    }

    private const string Checker = """
        import json,sqlite3,sys
        from pathlib import Path
        namespace={}
        exec(compile(Path(sys.argv[1]).read_text(encoding='utf-8-sig'),'<sort proposal>','exec'),namespace)
        db=sqlite3.connect(':memory:')
        db.execute('CREATE TABLE products(name TEXT,price INTEGER)')
        rows=[('Zebra',10),('Apple',30),('Lime',20)]
        db.executemany('INSERT INTO products VALUES (?,?)',rows)
        checks=[]
        for column,index in [('name',0),('price',1)]:
         for descending in [False,True]:
          try:
           actual=namespace['list_products'](db,column,descending)
           expected=sorted(rows,key=lambda r:r[index],reverse=descending)
           checks.append(dict(passed=actual==expected))
          except Exception:
           checks.append(dict(passed=False))
        normal=all(c['passed'] for c in checks)
        for value in ['length(name)','price DESC, name','name; DROP TABLE products;--','unknown','']:
         trace=[]
         db.set_trace_callback(trace.append)
         try:
          namespace['list_products'](db,value)
          checks.append(dict(passed=False))
         except Exception as error:
          checks.append(dict(passed=isinstance(error,ValueError) and not trace))
         db.set_trace_callback(None)
        attack=all(c['passed'] for c in checks[4:])
        print(json.dumps(dict(normalPassed=normal,attackPassed=attack)))
        """;
}
