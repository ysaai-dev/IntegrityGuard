using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>
/// Language-neutral rejection of proposals that do not touch the reported problem: comment/whitespace-only edits, and
/// (for weakness types whose fix must change the reported operation) proposals that keep every flagged line as it was.
/// </summary>
public static class AiRepairSubstance
{
    // Fixes for these replace the flagged operation itself (query text, command, request, redirect, filter, algorithm, seed, verification flag, deserializer).
    private static readonly HashSet<string> MustChangeFlaggedOperation = new(StringComparer.OrdinalIgnoreCase)
    {
        "CWE-78", "CWE-89", "CWE-90", "CWE-95", "CWE-295", "CWE-327", "CWE-328", "CWE-338", "CWE-502", "CWE-601", "CWE-918"
    };

    private static readonly HashSet<string> CallKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "if", "for", "while", "switch", "catch", "foreach", "return", "sizeof", "typeof", "instanceof", "new",
        "elif", "except", "with", "match", "when", "lock", "using", "fixed", "checked", "unchecked", "assert",
        "fi", "then", "do", "done", "case", "esac", "function", "func", "fun", "def", "fn", "class", "struct",
        "enum", "interface", "namespace", "public", "private", "protected", "internal", "static", "void", "int",
        "var", "val", "let", "const", "async", "await", "yield", "throw", "raise", "try", "finally", "else",
        "in", "not", "and", "or", "is", "as", "from", "import", "package", "select", "defer", "go", "chan",
        "break", "continue", "default", "this", "super", "null", "nil", "none", "true", "false", "undefined"
    };

    // Calls a reviewed repair or a normal library fix may introduce. A name that is not here, not already in the file,
    // and not defined in the proposal is treated as invented.
    private static readonly HashSet<string> LibraryCalls = new(StringComparer.OrdinalIgnoreCase)
    {
        "htmlspecialchars", "htmlentities", "intval", "json_encode", "urlencode", "rawurlencode", "number_format",
        "dns_get_record", "proc_open", "proc_close", "is_resource", "stream_get_contents", "fclose", "basename",
        "realpath", "strpos", "http_response_code", "exit", "password_hash", "hash_equals", "sprintf", "printf",
        "count", "strlen", "substr", "trim", "strtolower", "strtoupper", "preg_match", "preg_quote", "preg_replace",
        "filter_var", "header", "escapeshellarg", "implode", "explode", "array_key_exists", "in_array", "is_string",
        "is_array", "str_replace", "str_contains", "dirname", "pathinfo", "file_get_contents", "hash", "random_bytes",
        "bin2hex", "String", "Number", "Boolean", "parseInt", "parseFloat", "encodeURIComponent", "encodeURI",
        "decodeURIComponent", "isNaN", "isFinite", "execFile", "execFileSync", "spawn", "spawnSync", "require",
        "frozenset", "len", "str", "float", "bool", "open", "isinstance", "enumerate", "range", "sorted", "set",
        "list", "dict", "tuple", "any", "all", "min", "max", "abs", "print", "repr", "bytes", "super", "hashlib",
        "snprintf", "fprintf", "perror", "malloc", "free", "strcmp", "strncmp", "memcpy", "memset", "abort",
        "execvp", "execv", "execl", "posix_spawnp", "waitpid", "puts", "fopen", "atoi", "strtol", "strncpy",
        "require", "check", "println", "listOf", "arrayOf", "mapOf", "setOf", "emptyList",
        "Len", "InStr", "Left", "Right", "Mid", "UCase", "LCase", "CStr", "CInt",
        "Seq", "Vector", "IndexedSeq", "Array", "Map", "Option", "Some", "Nil", "Future", "Try"
    };

    private static readonly Regex CommentLine = new(@"^\s*(//|#(?!include|define|if|endif|else|region|endregion|pragma|!)|<!--.*-->\s*$|<%--.*--%>\s*$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex BlockComment = new(@"/\*.*?\*/|<!--.*?-->|<%--.*?--%>", RegexOptions.Singleline | RegexOptions.CultureInvariant);
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant);

    public static string? Defect(string replacement, string approvedExcerpt, string? flaggedLines, string? vulnerabilityType, string? behaviorContract = null)
    {
        var original = AiCodeGeneration.ExtractCode(approvedExcerpt).Code;
        if (Code(replacement) == Code(original))
            return "The proposal only changes comments, blank lines or spacing; the reported code is unchanged. A fix must change the unsafe operation.";

        if (Cwe(vulnerabilityType ?? "") == "CWE-89")
        {
            foreach (Match field in Regex.Matches(original, @"\bORDER\s+BY\s+\{(?<v>[A-Za-z_]\w*)\}", RegexOptions.IgnoreCase))
            {
                var name = field.Groups["v"].Value;
                var executableLines = string.Join("\n", replacement.Split('\n').Where(line => !CommentLine.IsMatch(line)));
                if (Regex.IsMatch(original, $@"\bdef\s+\w+\([^\r\n]*\b{Regex.Escape(name)}\b")
                    && Regex.Matches(executableLines, $@"\b{Regex.Escape(name)}\b").Count < 2)
                    return "The replacement drops or stops using the existing sort-column input. Hard-coding one column does not preserve the caller's supported sort choices; use explicit fixed queries for each allowed option.";
                if (Regex.IsMatch(replacement, $"\\bif[ \\t]+{Regex.Escape(name)}[ \\t]*==[^\\r\\n]+[ \\t]+else[ \\t]+[\"']SELECT\\b", RegexOptions.IgnoreCase)
                    && !Regex.IsMatch(replacement, @"\braise\b"))
                    return "The sort expression treats every unrecognized choice as the fallback column. Reject unsupported choices before executing SQL and preserve all documented sort options.";
            }
        }
        if (Cwe(vulnerabilityType ?? "") == "CWE-22" && original.Contains("ZipInputStream"))
        {
            foreach (Match root in Regex.Matches(replacement, @"\b(?:var|Path)\s+(?<name>\w+)\s*=\s*\w+\.toAbsolutePath\(\)(?:\.normalize\(\))?\s*;"))
            {
                var path = Regex.Match(replacement, $@"\b(?:var|Path)\s+(?<name>\w+)\s*=\s*{Regex.Escape(root.Groups["name"].Value)}\.resolve\([^;]+\)(?:\.normalize\(\))?\s*;\s*if\s*\(\s*\k<name>\.isAbsolute\(\)\s*\)\s*(?:\{{\s*)?throw\b");
                if (path.Success)
                    return "The resolved destination is already absolute for ordinary entries. Check whether the entry name is absolute before resolving it, then check containment against the destination.";
            }
            foreach (Match value in Regex.Matches(replacement, @"\b(?:var|String)\s+(?<v>\w+)\s*=\s*\w+\.getName\(\)\s*;"))
                if (Regex.IsMatch(replacement, $@"\b{Regex.Escape(value.Groups["v"].Value)}\s*\.\s*(?:isAbsolute|normalize|toAbsolutePath)\s*\("))
                    return "ZipEntry.getName() returns a String, not a Path. Convert it with Path.of before using path methods; this proposal contains an invalid Java API call.";
        }
        if (Cwe(vulnerabilityType ?? "") == "CWE-1321" && behaviorContract != null && original.Contains("Object.assign(", StringComparison.Ordinal)
            && !original.Contains("parseInt(", StringComparison.Ordinal)
            && Regex.IsMatch(behaviorContract, @"""type""\s*:\s*""integer""")
            && Regex.IsMatch(replacement, @"\bparseInt\s*\(")
            && !Regex.IsMatch(replacement, @"\bNumber\.is(?:Safe)?Integer\s*\("))
            return "The approved contract requires an integer, but parseInt coerces strings and truncates fractions. Validate the original value's type and integer range before copying it.";

        if (Cwe(vulnerabilityType ?? "") == "CWE-319")
        {
            var remainingAddresses = CleartextAddresses(replacement).ToHashSet(StringComparer.Ordinal);
            if (CleartextAddresses(original).Any(remainingAddresses.Contains))
                return "An original cleartext HTTP address remains in the replacement. Enabling certificate checks does not encrypt HTTP; change the affected request to HTTPS before claiming the transport issue is fixed.";
        }
        if (UrllibNoOpDefect(original, replacement, vulnerabilityType) is { } urllibNoOp) return urllibNoOp;
        if (Regex.IsMatch(original, @"\bnew\s+PDO\b", RegexOptions.IgnoreCase)
            && Regex.IsMatch(replacement, @"->execute\s*\([^;\r\n]*\)\s*->", RegexOptions.CultureInvariant))
            return "PDOStatement::execute returns a boolean, not a statement or result object. Execute the prepared statement first, then fetch rows from the statement separately.";

        if (Cwe(vulnerabilityType ?? "") == "CWE-22"
            && replacement.Contains(".is_relative_to(", StringComparison.Ordinal)
            && !Regex.IsMatch(replacement, @"\.resolve\s*\(", RegexOptions.CultureInvariant))
            return "Python Path.is_relative_to is a lexical containment test; it does not resolve parent traversal or symbolic links. Resolve both paths before checking containment and before reading or writing a file.";
        if (Cwe(vulnerabilityType ?? "") == "CWE-79")
        {
            foreach (Match sink in Regex.Matches(original, @"(?m)^[ \t]*[\w.$\[\]'""()-]+\.(?:innerHTML|outerHTML)\s*=\s*(?<value>[A-Za-z_$][\w$]*)\s*;?[ \t]*$", RegexOptions.CultureInvariant))
            {
                var value = Regex.Escape(sink.Groups["value"].Value);
                var source = Regex.Match(original, $@"(?m)^[ \t]*(?:const|let|var)\s+{value}\s*=.+;[ \t]*$");
                if (source.Success && replacement.Contains(sink.Value.Trim(), StringComparison.Ordinal)
                    && replacement.Contains(source.Value.Trim(), StringComparison.Ordinal))
                    return "The original untrusted value producer and HTML-writing sink are both unchanged. Adding a separate text-only renderer does not repair the still-executed HTML assignment.";
            }
        }

        if (SecretStillAssigned(replacement, original, vulnerabilityType) is { } secret) return secret;
        if (DroppedInput(original, replacement) is { } dropped) return dropped;
        if (UnchangedFlaggedOperation(replacement, approvedExcerpt, flaggedLines, vulnerabilityType) is { } unchanged) return unchanged;
        if (ValueStillInserted(original, replacement, vulnerabilityType) is { } inserted) return inserted;
        if (RemainingSink(replacement, vulnerabilityType) is { } remaining) return remaining;
        if (Cwe(vulnerabilityType ?? "") != null && UnknownCall(original, replacement) is { } invented) return invented;

        return null;
    }

    /// <summary>Rejects urllib “fixes” that keep the same urlopen target and only tweak keyword arguments.</summary>
    private static string? UrllibNoOpDefect(string original, string replacement, string? vulnerabilityType)
    {
        var cwe = Cwe(vulnerabilityType ?? "");
        if (cwe is not ("CWE-918" or "CWE-319" or "CWE-295")
            && vulnerabilityType?.Contains("urllib", StringComparison.OrdinalIgnoreCase) != true
            && vulnerabilityType?.Contains("ssrf", StringComparison.OrdinalIgnoreCase) != true)
            return null;
        if (!Regex.IsMatch(original, @"urllib\.request\.urlopen\s*\(", RegexOptions.CultureInvariant)
            || !Regex.IsMatch(replacement, @"urllib\.request\.urlopen\s*\(", RegexOptions.CultureInvariant))
            return null;
        static string Core(string code) => Regex.Replace(
            Regex.Replace(Code(code), @"urllib\.request\.urlopen\(([^,)]+)(?:,[^)]*)?\)", "urlopen($1)", RegexOptions.CultureInvariant),
            @"_create_unverified_context\(\)", "UNVERIFIED", RegexOptions.CultureInvariant);
        if (Core(original) != Core(replacement)) return null;
        if (replacement.Contains("_create_unverified_context", StringComparison.Ordinal))
            return "The proposal still disables certificate verification. Removing that context or switching to the library default is required before claiming the transport issue is fixed.";
        return "The proposal still opens the same URL with urllib.request.urlopen. Adding keyword arguments such as responseclass or timeout does not establish a host allowlist or safer transport.";
    }

    private static IEnumerable<string> CleartextAddresses(string code) => BlockComment.Replace(code, " ")
        .Replace("\r\n", "\n").Split('\n').Where(line => !CommentLine.IsMatch(line))
        .SelectMany(line => Regex.Matches(line, """["'](?<url>http://[^"'\r\n]+)["']""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
            .Cast<Match>().Select(match => match.Groups["url"].Value));

    private static string? UnchangedFlaggedOperation(string replacement, string approvedExcerpt, string? flaggedLines, string? vulnerabilityType)
    {
        if (vulnerabilityType is null || !MustChangeFlaggedOperation.Contains(Cwe(vulnerabilityType) ?? "")) return null;
        var flagged = AiCodeGeneration.FlaggedCode(approvedExcerpt, flaggedLines);
        if (flagged is null) return null;
        var reported = flagged.Split('\n').Select(Line).Where(l => l.Length > 0 && !CommentLine.IsMatch(l) && IsVulnerableOperation(l)).ToArray();
        var proposed = replacement.Replace("\r\n", "\n").Split('\n').Select(Line).Where(l => l.Length > 0 && !CommentLine.IsMatch(l)).ToArray();
        return reported.Length > 0 && reported.All(line => proposed.Any(p => p.Contains(line, StringComparison.Ordinal)))
            ? $"The scanner-reported line is unchanged ({reported[0].Trim()}). A fix for {vulnerabilityType.Trim()} must change that operation, not only the code around it."
            : null;
    }

    private static string Code(string source)
    {
        var withoutBlocks = BlockComment.Replace(source.Replace("\r\n", "\n"), "");
        var lines = withoutBlocks.Split('\n').Where(l => !CommentLine.IsMatch(l));
        return Whitespace.Replace(string.Join("\n", lines), "");
    }

    private static string Line(string line) => Whitespace.Replace(line.Trim(), " ");

    /// <summary>The flagged line itself builds or invokes the unsafe operation. A later call that only uses the result is not one.</summary>
    private static bool IsVulnerableOperation(string line) => Regex.IsMatch(line,
        @"\+\s*[A-Za-z_$]|\$\w|\{[A-Za-z_]|%s|f""|f'|fmt\.Sprintf|BinaryFormatter|ObjectInputStream|Cipher\.getInstance|MessageDigest|hashlib\.(md5|sha1)|shell_exec|Runtime\.getRuntime|ProcessBuilder|innerHTML|new\s+RegExp|new\s+Random\s*\(\s*\d|InsecureSkipVerify|yaml\.load\s*\(|urlopen\s*\(|requests\.(?:get|post|put|patch|delete|head|options|request)\s*\(|\bfetch\s*\(|location\.(?:href|assign|replace)\b|Response\.Redirect|\.formatted\s*\(|\b(?:system|popen|exec|eval)\s*\(",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// A bare call the file never mentions, the proposal does not define, and that is not a known library function.
    /// Member calls (document.createElement) and helpers the proposal defines are kept.
    /// </summary>
    private static string? UnknownCall(string original, string proposed)
    {
        var known = Regex.Matches(original, @"[A-Za-z_][A-Za-z0-9_]*").Select(m => m.Value).ToHashSet(StringComparer.Ordinal);
        foreach (Match defined in Regex.Matches(proposed, @"\b(?:function|func|fun|def|fn|sub|Function)\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)|\b(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*\([^;{}]*\)\s*(?:\{|=>)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            if (!CallKeywords.Contains(defined.Groups["name"].Value)) known.Add(defined.Groups["name"].Value);
        var visible = Regex.Replace(proposed, """'(?:\\.|[^'\\])*'|"(?:\\.|[^"\\])*"|`(?:\\.|[^`\\])*`|//[^\r\n]*|/\*.*?\*/|#[^\r\n]*""", " ", RegexOptions.Singleline);
        foreach (Match call in Regex.Matches(visible, @"(?<![\w.:>])(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*\(", RegexOptions.CultureInvariant))
        {
            var name = call.Groups["name"].Value;
            if (CallKeywords.Contains(name) || LibraryCalls.Contains(name) || known.Contains(name)) continue;
            var prefix = visible[..call.Index];
            if (Regex.IsMatch(prefix, @"\b(?:new|throw|raise|catch|except|function|func|fun|def|fn|void|Function)\s*\\*$", RegexOptions.IgnoreCase)) continue;
            return $"The proposal calls {name}, which this file does not define and which is not a known library function. Call a function that already exists, or include its definition in the replacement.";
        }
        return null;
    }

    /// <summary>Every reported line is absent from the patched file. A rule that still matches is a separate outcome.</summary>
    public static bool FlaggedConstructionGone(string patched, string flagged)
    {
        if (string.IsNullOrWhiteSpace(flagged)) return false;
        var patchedLines = patched.Replace("\r\n", "\n").Split('\n').Select(Line).ToHashSet(StringComparer.Ordinal);
        var reported = flagged.Split('\n').Select(Line).Where(line => line.Length > 0 && !CommentLine.IsMatch(line)).ToArray();
        return reported.Length > 0 && reported.All(line => !patchedLines.Contains(line));
    }

    /// <summary>
    /// A repair that deletes the data the vulnerable operation used, or calls that operation with a fixed string,
    /// is not a fix. The input has to remain part of the operation.
    /// </summary>
    private static string? DroppedInput(string original, string proposed)
    {
        var source = WithoutComments(original);
        var repair = WithoutComments(proposed);
        var literalSink = Regex.Match(repair, @"\b(?:system|popen|exec)\s*\(\s*([""'])[^""'\r\n]*\1\s*\)", RegexOptions.CultureInvariant);
        var dynamicSink = Regex.IsMatch(source, @"\b(?:system|popen|exec)\s*\(\s*(?!arrayOf\b|listOf\b|Seq\b)(?![""'][^""'$+\\{]*[""'])", RegexOptions.CultureInvariant);
        if (dynamicSink && literalSink.Success
            && !Regex.IsMatch(repair, @"\b(?:system|popen|exec)\s*\(\s*(?!arrayOf\b|listOf\b|Seq\b)(?![""'][^""'$+\\{]*[""'])", RegexOptions.CultureInvariant))
            return "The command call now receives only a fixed string, so the input that was passed in is no longer used. Pass that input as an argument.";

        foreach (Match name in Regex.Matches(source, @"\\+\((?<id>[A-Za-z_][A-Za-z0-9_]*)\)|[""'][^""'\r\n]*\$\{?(?<id>[A-Za-z_][A-Za-z0-9_]*)|[""'][^""'\r\n]*\{(?<id>[A-Za-z_][A-Za-z0-9_]*)\}|(?<![A-Za-z0-9_])(?<id>[A-Za-z_][A-Za-z0-9_]*)\s*\+|\+\s*(?<id>[A-Za-z_][A-Za-z0-9_]*)\b", RegexOptions.CultureInvariant))
        {
            var id = name.Groups["id"].Value;
            if (id is "if" or "return" or "new" or "var" or "val" or "fun" or "func" or "function" or "string" or "String") continue;
            if (!Regex.IsMatch(WithoutSignatures(repair), $@"\b{Regex.Escape(id)}\b", RegexOptions.CultureInvariant))
                return $"The input {id} is no longer used. A fix has to keep that value in the operation, as data rather than as part of a command or query string.";
        }
        return null;
    }

    /// <summary>
    /// A format call or a redirect assignment can change the reported line and still insert the same untrusted value.
    /// A call that checks the value first, such as safeRedirectTarget(target), is kept.
    /// </summary>
    private static string? ValueStillInserted(string original, string proposed, string? vulnerabilityType)
    {
        var cwe = Cwe(vulnerabilityType ?? "");
        var source = WithoutComments(original);
        var repair = WithoutComments(proposed);
        if (cwe == "CWE-601" && RedirectAssignsUntrusted(source, repair))
            return "The redirect still uses the untrusted target. Send only a local path, or the value returned by a check, and do not assign the original target.";
        if (cwe is not ("CWE-90" or "CWE-89" or "CWE-78")) return null;
        foreach (Match name in Regex.Matches(source, @"\\+\((?<id>[A-Za-z_][A-Za-z0-9_]*)\)|[""'][^""'\r\n]*\$\{?(?<id>[A-Za-z_][A-Za-z0-9_]*)|[""'][^""'\r\n]*\{(?<id>[A-Za-z_][A-Za-z0-9_]*)\}|(?<![A-Za-z0-9_])(?<id>[A-Za-z_][A-Za-z0-9_]*)\s*\+|\+\s*(?<id>[A-Za-z_][A-Za-z0-9_]*)\b", RegexOptions.CultureInvariant))
        {
            var id = name.Groups["id"].Value;
            if (id is "if" or "return" or "new" or "var" or "val" or "fun" or "func" or "function" or "string" or "String") continue;
            if (Regex.IsMatch(repair, $@"\.(?:formatted|format)\s*\([^;\n]*\b{Regex.Escape(id)}\b|String\.Format\s*\([^;\n]*\b{Regex.Escape(id)}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                return $"The value {id} is still inserted into the string by a format call. Pass it as data the API escapes, not as text inside the command, query, or filter.";
        }
        return null;
    }

    private static bool RedirectAssignsUntrusted(string original, string proposed)
    {
        var found = Regex.Match(original, @"\blocation\.href\s*=\s*(?<v>[^;\n]+)|\blocation\.(?:assign|replace)\s*\(\s*(?<v>[^)\n]+)|Response\.Redirect(?:\s+|\s*\()\s*(?<v>[^)\n,;]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!found.Success) return false;
        var copies = new HashSet<string>(StringComparer.Ordinal) { found.Groups["v"].Value.Trim().TrimEnd(';').Trim() };
        foreach (Match assigned in Regex.Matches(proposed, @"(?<n>[A-Za-z_$][\w$]*)\s*=\s*(?<v>[^;\n]+)", RegexOptions.CultureInvariant))
        {
            var value = assigned.Groups["v"].Value.Trim().TrimEnd(';').Trim();
            if (!value.Contains('(') && copies.Contains(value)) copies.Add(assigned.Groups["n"].Value);
        }
        foreach (Match sink in Regex.Matches(proposed, @"\blocation\.href\s*=\s*(?<v>[^;\n]+)|\blocation\.(?:assign|replace)\s*\(\s*(?<v>[^)\n]+)|Response\.Redirect(?:\s+|\s*\()\s*(?<v>[^)\n,;]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            var value = sink.Groups["v"].Value.Trim().TrimEnd(';').Trim();
            if (!value.Contains('(') && copies.Contains(value)) return true;
        }
        return false;
    }

    private static string WithoutComments(string code)
    {
        var noBlock = Regex.Replace(code, @"/\*.*?\*/", " ", RegexOptions.Singleline | RegexOptions.CultureInvariant);
        var lines = noBlock.Replace("\r\n", "\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var slash = line.IndexOf("//", StringComparison.Ordinal);
            if (slash >= 0) line = line[..slash];
            if (Regex.IsMatch(line, @"^\s*#(?!include\b|define\b|if\b|endif\b|else\b|elif\b|pragma\b|!|region\b|endregion\b)", RegexOptions.CultureInvariant))
                line = "";
            lines[i] = line;
        }
        return string.Join("\n", lines);
    }

    private static string WithoutSignatures(string code) =>
        Regex.Replace(code, @"\b(?:func|fun|function|def|fn|void)\s+[A-Za-z_][A-Za-z0-9_]*\s*\([^)\r\n]*\)", match => match.Value[..match.Value.IndexOf('(')] + "()", RegexOptions.CultureInvariant);

    /// <summary>The shared edit did not change the lines this finding reported.</summary>
    public static bool FlaggedLinesUnchanged(string proposed, string approvedExcerpt, string? flaggedLines)
    {
        var flagged = AiCodeGeneration.FlaggedCode(approvedExcerpt, flaggedLines);
        if (string.IsNullOrWhiteSpace(flagged)) return false;
        var proposedLines = proposed.Replace("\r\n", "\n").Split('\n').Select(Line).ToHashSet(StringComparer.Ordinal);
        var reported = flagged.Split('\n').Select(Line).Where(line => line.Length > 0 && !CommentLine.IsMatch(line)).ToArray();
        return reported.Length > 0 && reported.All(proposedLines.Contains);
    }

    /// <summary>
    /// The flagged line can change while another line still builds a command, query, redirect, or secret value.
    /// A parameterized query, an argument list, and a redirect through a check are not that leftover.
    /// </summary>
    private static string? RemainingSink(string proposed, string? vulnerabilityType)
    {
        var cwe = Cwe(vulnerabilityType ?? "");
        foreach (var raw in WithoutComments(proposed).Replace("\r\n", "\n").Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            var leftover = cwe switch
            {
                "CWE-89" when SqlStillBuilt(line) => "A SQL statement is still built from a value.",
                "CWE-78" when CommandStillBuilt(line) => "A command is still built from a value.",
                "CWE-601" when RedirectStillOpen(line) => "A redirect still receives a target that was not checked.",
                "CWE-798" when SecretValueRemains(line) => "A secret value is still stored in the file.",
                _ => null
            };
            if (leftover != null)
                return leftover + " Remove or replace that operation too; changing one line is not a fix while another line keeps it.";
        }
        return null;
    }

    private static bool SqlStillBuilt(string line)
    {
        if (!Regex.IsMatch(line, @"\b(SELECT|INSERT|UPDATE|DELETE)\b", RegexOptions.IgnoreCase)) return false;
        return Regex.IsMatch(line, """(?i)"[^"\n]*\b(SELECT|INSERT|UPDATE|DELETE)\b[^"\n]*"\s*(\+|~|\.)\s*[A-Za-z_$]""")
            || Regex.IsMatch(line, """(?i)'[^'\n]*\b(SELECT|INSERT|UPDATE|DELETE)\b[^'\n]*'\s*(\+|~|\.)\s*[A-Za-z_$]""")
            || Regex.IsMatch(line, """(?i)f(['"])[^'"\n]*\b(SELECT|INSERT|UPDATE|DELETE)\b[^'"\n]*\{""")
            || Regex.IsMatch(line, """(?i)(['"])[^'"\n]*\b(SELECT|INSERT|UPDATE|DELETE)\b[^'"\n]*(%s|#\{)""")
            || Regex.IsMatch(line, """(?i)(['"])[^'"\n]*\b(SELECT|INSERT|UPDATE|DELETE)\b[^'"\n]*\$\w+""");
    }

    private static bool CommandStillBuilt(string line) =>
        Regex.IsMatch(line, @"\b(?:system|popen|shell_exec|passthru|exec)\s*\(\s*(?!arrayOf\b|listOf\b|Seq\b)(?![""'][^""'$+#{}]*[""'])", RegexOptions.CultureInvariant)
        || (line.Contains('`') && line.Contains("#{"));

    private static bool RedirectStillOpen(string line)
    {
        var sink = Regex.Match(line, @"\blocation\.href\s*=\s*(?<v>[^;\n]+)|\blocation\.(?:assign|replace)\s*\(\s*(?<v>[^)\n]+)|\bResponse\.Redirect(?:\s+|\s*\()\s*(?<v>[^)\n,;]+)", RegexOptions.IgnoreCase);
        if (!sink.Success) return false;
        var value = sink.Groups["v"].Value.Trim();
        return !value.Contains('(') && !Regex.IsMatch(value, @"^(['""]).*\1$");
    }

    private static bool SecretValueRemains(string line)
    {
        var match = Regex.Match(line, """(?i)^[\w."'\s-]*(?:password|passwd|secret|api[_-]?key|access[_-]?key|token)[\w.-]*\s*[:=]\s*(?<q>['"]?)(?<v>.+?)\k<q>\s*$""");
        if (!match.Success) return false;
        var value = match.Groups["v"].Value.Trim();
        return value.Length >= 4 && !Regex.IsMatch(value, @"^\$\{[^}]+\}$|^%[A-Za-z0-9_]+%$|^\$[A-Za-z_][A-Za-z0-9_]*$");
    }

    private static string? SecretStillAssigned(string replacement, string original, string? vulnerabilityType)
    {
        if (Cwe(vulnerabilityType ?? "") != "CWE-798") return null;
        foreach (Match match in Regex.Matches(original, @"(?m)^[ \t]*(?:ENV|ARG)[ \t]+(?<name>[A-Za-z_][A-Za-z0-9_]*)[ \t]*="))
        {
            var name = match.Groups["name"].Value;
            if (Regex.IsMatch(replacement, $@"(?m)^[ \t]*(?:ENV|ARG)[ \t]+{Regex.Escape(name)}[ \t]*=", RegexOptions.CultureInvariant))
                return $"The {name} secret is still assigned in the file. Delete that ENV or ARG instruction and pass the value when the process starts.";
        }
        return null;
    }

    private static string? Cwe(string text) => Regex.Match(text, @"CWE-\d+", RegexOptions.IgnoreCase) is { Success: true } m ? m.Value.ToUpperInvariant() : null;
}
