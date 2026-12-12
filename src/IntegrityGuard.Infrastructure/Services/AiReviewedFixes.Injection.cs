using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

public static partial class AiReviewedFixes
{
    private static readonly string[] SqlAssumptions =
    [
        "The database driver supports the placeholder style used here; check it against the project's driver.",
        "LIKE wildcards typed by the user (% and _) still widen the search; escape them if that matters."
    ];
    private static string[] SqlTests(string value) =>
    [
        $"Run the query with an ordinary {value}; confirm the same rows come back as before.",
        $"Use a {value} containing a quote and SQL such as ' OR '1'='1; confirm it is treated as text and returns no extra rows.",
        "Run the project's tests, then use Verify fix."
    ];

    // command.CommandText = "SELECT ... '%" + term + "%'";  →  parameters created through the command.
    private static ReviewedFix? CSharpSqlCommandText(ReviewedFixInput input)
    {
        if (!Ext(input, "cs") || !Is(input, "CWE-89")) return null;
        var m = Find(input.Code, @"(?m)^(?<i>[ \t]*)(?<cmd>\w+)\.CommandText\s*=\s*(?<expr>""[^""\n]*""(?:\s*\+\s*(?:[\w.]+|""[^""\n]*""))+)\s*;[ \t]*$");
        if (!m.Success) return null;
        var (literals, values) = SplitConcatenation(m.Groups["expr"].Value, '"', "+");
        if (values.Any(v => !Regex.IsMatch(v, @"^[A-Za-z_][\w.]*$"))) return null;
        var names = values.Select(v => v.Split('.')[^1]).ToArray();
        if (names.Distinct().Count() != names.Length) return null;
        var bound = BindValues(literals, values, i => "@" + names[i]);
        if (bound is not { } b) return null;
        var indent = m.Groups["i"].Value; var cmd = m.Groups["cmd"].Value;
        var lines = new List<string> { $"{indent}{cmd}.CommandText = \"{b.Sql}\";" };
        for (var i = 0; i < b.Values.Count; i++)
        {
            var p = names[i] + "Parameter";
            if (input.Code.Contains(p)) return null;
            lines.Add($"{indent}var {p} = {cmd}.CreateParameter();");
            lines.Add($"{indent}{p}.ParameterName = \"@{names[i]}\";");
            lines.Add($"{indent}{p}.Value = {Wrap(b.Values[i], "\"", " + ")};");
            lines.Add($"{indent}{cmd}.Parameters.Add({p});");
        }
        return new(Splice(input.Code, m, string.Join("\n", lines)),
            "The query text no longer contains the user's value. It uses a named placeholder, and the value is sent separately as a command parameter, so quotes or SQL in the input cannot change the query. Any LIKE wildcards are kept in the parameter value, so search behavior is unchanged.",
            ["The provider accepts @name placeholders (SQL Server, SQLite and most ADO.NET providers do; some ODBC/OLE DB drivers need ?).", SqlAssumptions[1]],
            SqlTests("search term"));
    }

    // query := fmt.Sprintf("... '%%%s%%'", term); db.Query(query)  →  db.Query("... ?", "%"+term+"%")
    private static ReviewedFix? GoFormattedSql(ReviewedFixInput input)
    {
        if (!Ext(input, "go") || !Is(input, "CWE-89")) return null;
        var m = Find(input.Code, @"(?m)^[ \t]*(?<q>\w+)\s*:=\s*fmt\.Sprintf\(\s*""(?<fmt>[^""\n]*)""\s*,\s*(?<args>[\w.]+(?:\s*,\s*[\w.]+)*)\s*\)[ \t]*\n");
        if (!m.Success) return null;
        var q = m.Groups["q"].Value;
        var withoutComments = Regex.Replace(input.Code, @"//[^\n]*|/\*.*?\*/", "", RegexOptions.Singleline);
        if (Count(withoutComments, $@"\b{q}\b") != 2) return null;
        var call = Find(input.Code, $@"\b(?<call>\w+\.(?:Query|QueryRow|Exec)(?:Context)?)\(\s*(?<ctx>\w+\s*,\s*)?{q}\s*\)");
        if (!call.Success || call.Index < m.Index) return null;
        var literals = new List<string>(); var current = new System.Text.StringBuilder(); var verbs = 0;
        var format = m.Groups["fmt"].Value;
        for (var i = 0; i < format.Length; i++)
        {
            if (format[i] != '%') { current.Append(format[i]); continue; }
            if (i + 1 >= format.Length) return null;
            var next = format[++i];
            if (next == '%') { current.Append('%'); continue; }
            if (next is not ('s' or 'd' or 'v')) return null;
            literals.Add(current.ToString()); current.Clear(); verbs++;
        }
        literals.Add(current.ToString());
        var args = m.Groups["args"].Value.Split(',').Select(a => a.Trim()).ToArray();
        if (args.Length != verbs) return null;
        var postgres = Regex.IsMatch(input.Code, @"""github\.com/(lib/pq|jackc/pgx)");
        var bound = BindValues(literals, args, i => postgres ? "$" + (i + 1) : "?");
        if (bound is not { } b) return null;
        var arguments = new List<string>();
        var assignments = new List<string>();
        for (var i = 0; i < b.Values.Count; i++)
        {
            var value = Wrap(b.Values[i], "\"", "+");
            if (!value.Contains('+')) { arguments.Add(value); continue; }
            var name = Regex.Replace(b.Values[i].Expression, @"\W", "") + "Pattern";
            if (name == "Pattern" || arguments.Contains(name) || assignments.Any(a => a.StartsWith(name + " :=", StringComparison.Ordinal)))
                name += (i + 1).ToString();
            assignments.Add(name + " := " + value);
            arguments.Add(name);
        }
        var lineStart = input.Code.LastIndexOf('\n', call.Index) + 1;
        var whitespace = 0;
        while (lineStart + whitespace < call.Index && char.IsWhiteSpace(input.Code[lineStart + whitespace])) whitespace++;
        var indent = input.Code.Substring(lineStart, whitespace);
        var prepared = assignments.Count == 0 ? "" : string.Join("\n", assignments.Select(a => indent + a)) + "\n";
        var between = input.Code[(m.Index + m.Length)..call.Index];
        var adjacent = Regex.IsMatch(between, @"\A[ \t]*(?:return[ \t]+)?\z");
        string code;
        if (adjacent)
        {
            // Prefer Prepare so the SQL text is fixed before any user value is supplied.
            var receiver = call.Groups["call"].Value;
            var db = receiver.Contains('.') ? receiver[..receiver.LastIndexOf('.')] : "db";
            var method = receiver[(receiver.LastIndexOf('.') + 1)..];
            var queryMethod = method.StartsWith("QueryRow", StringComparison.Ordinal) ? "QueryRow"
                : method.StartsWith("Exec", StringComparison.Ordinal) ? "Exec" : "Query";
            if (method.EndsWith("Context", StringComparison.Ordinal)) queryMethod += "Context";
            var ctx = call.Groups["ctx"].Value;
            var returnsRows = queryMethod.StartsWith("Query", StringComparison.Ordinal);
            var errReturn = returnsRows ? "nil, err" : "err";
            var stmtBlock = $"{indent}stmt, err := {db}.Prepare(\"{b.Sql}\")\n"
                + $"{indent}if err != nil {{\n{indent}\treturn {errReturn}\n{indent}}}\n"
                + $"{indent}defer stmt.Close()\n"
                + prepared
                + $"{indent}return stmt.{queryMethod}({ctx}{string.Join(", ", arguments)})";
            var blockEnd = call.Index + call.Length;
            while (blockEnd < input.Code.Length && input.Code[blockEnd] is ' ' or '\t') blockEnd++;
            if (blockEnd < input.Code.Length && input.Code[blockEnd] == '\r') blockEnd++;
            if (blockEnd < input.Code.Length && input.Code[blockEnd] == '\n') blockEnd++;
            code = input.Code[..m.Index] + stmtBlock + input.Code[blockEnd..];
        }
        else
        {
            code = input.Code[..lineStart] + prepared + input.Code[lineStart..call.Index]
                + $"{call.Groups["call"].Value}({call.Groups["ctx"].Value}\"{b.Sql}\", {string.Join(", ", arguments)})"
                + input.Code[(call.Index + call.Length)..];
            code = code.Remove(m.Index, m.Length);
        }
        if (input.WholeFile && !code.Contains("fmt.")) code = Regex.Replace(code, @"(?m)^[ \t]*""fmt""[ \t]*\n", "");
        return new(code,
            adjacent
                ? "The query is prepared with a fixed SQL string and a placeholder. The user's value is passed only as a bound argument, so quotes or SQL in the input cannot change the query. LIKE wildcards are built in their own variable before that call. Matching is unchanged."
                : "The query is no longer assembled with fmt.Sprintf. The SQL text keeps a placeholder, and the user's value is passed to the database as a separate argument, so quotes or SQL in the input cannot change the query. LIKE wildcards are built in their own variable before that call, so the database call itself is not string concatenation. Matching is unchanged.",
            [postgres ? "PostgreSQL drivers use $1, $2 … placeholders, as written here." : "MySQL and SQLite drivers use ? placeholders, as written here; PostgreSQL drivers need $1, $2 … instead.",
             SqlAssumptions[1],
             "Some scanners still report a Query that receives a user-derived LIKE pattern even after the SQL text is fixed. Confirm the placeholder and use Verify fix."],
            SqlTests("search term"));
    }

    // query = f"SELECT a, b FROM t ORDER BY {sort_by} {direction}"  →  sort column limited to the selected columns.
    private static ReviewedFix? PythonFormattedSql(ReviewedFixInput input)
    {
        if (!Ext(input, "py") || !Is(input, "CWE-89")) return null;
        var m = Find(input.Code, @"(?m)^(?<i>[ \t]*)(?<q>\w+)\s*=\s*f""(?<sql>SELECT\s+(?<cols>[\w, ]+?)\s+FROM\s+\w+[^""\n]*)""[ \t]*$", RegexOptions.IgnoreCase);
        if (!m.Success) return null;
        var sql = m.Groups["sql"].Value;
        var fields = Regex.Matches(sql, @"\{(?<v>\w+)\}");
        if (fields.Count == 0 || Regex.IsMatch(sql, @"\{(?!\w+\})")) return null;
        var columns = m.Groups["cols"].Value.Split(',').Select(c => c.Trim()).ToArray();
        if (columns.Any(c => !Regex.IsMatch(c, @"^\w+$"))) return null;
        var indent = m.Groups["i"].Value;
        var sortFields = new List<string>();
        var literalFields = new List<string>();
        foreach (Match field in fields)
        {
            var name = field.Groups["v"].Value;
            var literalChoice = Find(input.Code, $@"(?m)^[ \t]*{name}\s*=\s*(""\w+""|'\w+')\s+if\s+.+\s+else\s+(""\w+""|'\w+')[ \t]*$");
            if (literalChoice.Success)
            {
                var choices = Regex.Matches(literalChoice.Value, "[\"'](?<v>\\w+)[\"']")
                    .Select(x => x.Groups["v"].Value).ToHashSet(StringComparer.Ordinal);
                if (!choices.SetEquals(["ASC", "DESC"])) return null;
                literalFields.Add(name); continue;
            }
            var before = sql[..field.Index];
            if (!Regex.IsMatch(before, @"\b(ORDER|GROUP)\s+BY\s+(\{\w+\}\s*,?\s*)*$", RegexOptions.IgnoreCase)) return null;
            if (input.Code.Contains("allowed_" + name)) return null;
            sortFields.Add(name);
        }
        if (sortFields.Count != 1 || literalFields.Count > 1) return null;
        var sortName = sortFields[0];
        var directionName = literalFields.Count == 1 ? literalFields[0] : null;
        // Do not drop LIMIT/OFFSET/other suffix behavior while building fixed queries.
        var ending = directionName is null ? $"{{{sortName}}}" : $"{{{sortName}}} {{{directionName}}}";
        if (!sql.EndsWith(ending, StringComparison.Ordinal)) return null;
        var head = Regex.Match(sql, @"^(?<h>.*?\bORDER\s+BY\s+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!head.Success) return null;
        var prefix = head.Groups["h"].Value.TrimEnd();
        var entries = new List<string>();
        foreach (var column in columns)
        {
            if (directionName is null) entries.Add($"\"{column}\": \"{prefix} {column}\"");
            else
            {
                entries.Add($"(\"{column}\", \"ASC\"): \"{prefix} {column} ASC\"");
                entries.Add($"(\"{column}\", \"DESC\"): \"{prefix} {column} DESC\"");
            }
        }
        var allowed = "allowed_" + sortName;
        var key = directionName is null ? sortName : $"({sortName}, {directionName})";
        var block = $"{indent}{allowed} = {{\n{indent}    {string.Join(",\n" + indent + "    ", entries)}\n{indent}}}\n"
            + $"{indent}if {key} not in {allowed}:\n"
            + $"{indent}    raise ValueError(f\"Unsupported sort column: {{{sortName}!r}}\")\n"
            + $"{indent}{m.Groups["q"].Value} = {allowed}[{key}]";
        return new(Splice(input.Code, m, block),
            "Column names cannot be sent as query parameters, so each allowed column and direction is a complete, fixed query string. The user's sort value only chooses one of those strings; it is never inserted into SQL. Anything else raises ValueError before a query runs.",
            ["Sorting by a column that is not in the SELECT list is no longer accepted; add a fixed query for it if it is needed.", "Callers that pass an unexpected sort value now get ValueError instead of a database error."],
            ["Call with each allowed column and both directions; confirm the order is as before.", "Call with sort_by=\"name; DROP TABLE products\"; confirm ValueError is raised and no query runs.", "Run the project's tests, then use Verify fix."]);
    }

    // User.where("name = '#{params[:name]}'")  →  User.where("name = ?", params[:name])
    private static ReviewedFix? RubyInterpolatedSql(ReviewedFixInput input)
    {
        if (!Ext(input, "rb") || !Is(input, "CWE-89")) return null;
        var changed = 0;
        var code = Regex.Replace(input.Code, @"\.(?<m>where|find_by_sql|exists\?|delete_by|delete_all|update_all|count_by_sql)\(\s*""(?<s>[^""\n]*#\{[^}\n]+\}[^""\n]*)""\s*\)", match =>
        {
            var parts = Regex.Split(match.Groups["s"].Value, @"#\{([^}\n]+)\}");
            var literals = parts.Where((_, i) => i % 2 == 0).ToArray();
            var values = parts.Where((_, i) => i % 2 == 1).Select(v => v.Trim()).ToArray();
            var sql = literals[0].TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) ? literals : literals.Select((l, i) => i == 0 ? "SELECT " + l : l).ToArray();
            var bound = BindValues(sql, values, _ => "?");
            if (bound is not { } b) return match.Value;
            var text = literals[0].TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) ? b.Sql : b.Sql["SELECT ".Length..];
            var args = string.Join(", ", b.Values.Select(v => v.Prefix.Length + v.Suffix.Length == 0 ? v.Expression : $"\"{v.Prefix}#{{{v.Expression}}}{v.Suffix}\""));
            changed++;
            var method = match.Groups["m"].Value;
            return method is "find_by_sql" or "count_by_sql" ? $".{method}([\"{text}\", {args}])" : $".{method}(\"{text}\", {args})";
        });
        if (changed == 0) return null;
        return new(code,
            "Request values are no longer interpolated into SQL fragments. Each query uses ? placeholders and passes the values as bind arguments, which ActiveRecord quotes safely. LIKE wildcards stay in the bound value, so search behavior is unchanged.",
            ["ActiveRecord (Rails) handles the bind arguments, as in the original code.", SqlAssumptions[1]],
            SqlTests("parameter value"));
    }

    // new ProcessBuilder("/bin/sh", "-c", "/usr/bin/printf '%s' " + message)  →  new ProcessBuilder("/usr/bin/printf", "%s", message)
    private static ReviewedFix? JavaShellCommand(ReviewedFixInput input)
    {
        if (!Ext(input, "java") || !Is(input, "CWE-78", "CWE-77")) return null;
        var m = Find(input.Code, @"new ProcessBuilder\(\s*""(?:/bin/)?(?:ba)?sh""\s*,\s*""-c""\s*,\s*""(?<cmd>[^""\n]*\s)""\s*\+\s*(?<v>[\w.]+)\s*\)");
        var words = m.Success ? ShellWords(m.Groups["cmd"].Value) : [];
        if (words.Length == 0) return null;
        var arguments = string.Join(", ", words.Select(w => "\"" + w.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"").Append(m.Groups["v"].Value));
        return new(Splice(input.Code, m, $"new ProcessBuilder({arguments})"),
            "The command no longer runs through /bin/sh -c. The program and each argument are passed to ProcessBuilder separately, so the user's text is one literal argument: shell characters such as ; | $( ) have no effect. The command and its output are unchanged.",
            ["The user's value is still passed to the program. If it can start with '-', the program may read it as an option; validate it if that matters."],
            ["Run with an ordinary message; confirm the same output.", "Run with a message like \"hi; touch /tmp/pwned\"; confirm it is printed literally and no file is created.", "Run the project's tests, then use Verify fix."]);
    }

    // exec('tar -czf /tmp/backup.tgz ' + name, cb)  →  execFile('tar', ['-czf', '/tmp/backup.tgz', name], cb)
    private static ReviewedFix? NodeShellCommand(ReviewedFixInput input)
    {
        if (!Ext(input, "js", "mjs", "cjs", "ts") || !Is(input, "CWE-78", "CWE-77")) return null;
        var m = Find(input.Code, @"(?<!\.)\b(?<obj>\w+\.)?exec\(\s*(?<q>['""])(?<cmd>[^'""\n]*\s)\k<q>\s*\+\s*(?<v>[\w.]+)\s*(?=[,)])");
        var words = m.Success ? ShellWords(m.Groups["cmd"].Value) : [];
        if (words.Length == 0) return null;
        var obj = m.Groups["obj"].Value;
        var code = input.Code;
        if (obj.Length == 0)
        {
            var import = Find(code, @"\{\s*exec\s*\}\s*=\s*require\(\s*['""]child_process['""]\s*\)");
            if (!import.Success) return null;
            var otherExec = Count(code, @"(?<![\w.])exec\(") > 1;
            code = Splice(code, import, (otherExec ? "{ exec, execFile }" : "{ execFile }") + import.Value[(import.Value.IndexOf('}') + 1)..]);
            m = Find(code, @"(?<!\.)\bexec\(\s*(?<q>['""])(?<cmd>[^'""\n]*\s)\k<q>\s*\+\s*(?<v>[\w.]+)\s*(?=[,)])");
        }
        var quote = m.Groups["q"].Value;
        var arguments = string.Join(", ", words.Skip(1).Select(w => quote + w + quote).Append(m.Groups["v"].Value));
        code = Splice(code, m, $"{obj}execFile({quote}{words[0]}{quote}, [{arguments}]");
        return new(code,
            "The command no longer goes through a shell. execFile starts the program directly with an argument list, so the user's value is a single literal argument and shell characters such as ; | $( ) have no effect. The callback receives the same (err, stdout, stderr) values.",
            ["The program is found on PATH as before.", "The user's value is still passed to the program. If it can start with '-', the program may read it as an option; validate it if that matters."],
            ["Call with an ordinary value; confirm the same result.", "Call with a value like \"x; touch /tmp/pwned\"; confirm no file is created and the value is used literally.", "Run the project's tests, then use Verify fix."]);
    }

    // shell_exec('nslookup ' . $host) → argument list, or dns_get_record when the command is nslookup.
    private static ReviewedFix? PhpShellCommand(ReviewedFixInput input)
    {
        if (!Ext(input, "php") || !Is(input, "CWE-78", "CWE-77")) return null;
        var lookup = Find(input.Code, @"shell_exec\(\s*'nslookup '\s*\.\s*(?<v>\$\w+)\s*\)");
        if (lookup.Success && Count(input.Code, @"\b(shell_exec|exec|system|passthru|proc_open|popen)\s*\(") == 1)
        {
            var host = lookup.Groups["v"].Value;
            var code = Splice(input.Code, lookup,
                "(($records = dns_get_record(" + host + ", DNS_A + DNS_AAAA)) === false ? throw new RuntimeException('Lookup failed') : json_encode($records, JSON_THROW_ON_ERROR))");
            return new(code,
                "The host name is no longer passed to a shell. PHP looks up the DNS records directly, so characters such as ; | $( ) cannot run another command. The return value is JSON (name, type, address) instead of nslookup's text.",
                ["Callers that parsed nslookup's text need to read the JSON records instead.", "The host must be a name DNS can resolve; IP-only lookups that nslookup printed as text now return no address records."],
                ["Look up a known name; confirm the address is present in the JSON.", "Pass \"example.com; id\"; confirm it fails the lookup and runs no command.", "Run the project's tests, then use Verify fix."]);
        }
        var changed = 0;
        var rewritten = Regex.Replace(input.Code, @"\b(?<f>shell_exec|exec|system|passthru|popen)\(\s*(?<lit>(?<q>['""])[^'""\n$]*\s\k<q>)\s*\.\s*(?<v>\$\w+(?:\[[^\]\n]+\])?)\s*(?=[,)])", match =>
        {
            changed++;
            var words = ShellWords(match.Groups["lit"].Value.Trim(match.Groups["q"].Value[0]));
            if (words.Length == 0) return match.Value;
            var list = string.Join(", ", words.Select(w => "'" + w.Replace("'", "\\'") + "'").Append(match.Groups["v"].Value));
            return "shell_command([" + list + "]";
        });
        if (changed == 0 || rewritten.Contains("shell_exec") || rewritten.Contains("passthru")) return null;
        if (!rewritten.Contains("function shell_command"))
            rewritten += "\nfunction shell_command(array $arguments): string|false {\n    $process = proc_open($arguments, [1 => ['pipe', 'w'], 2 => ['pipe', 'w']], $pipes);\n    if (!is_resource($process)) return false;\n    $output = stream_get_contents($pipes[1]);\n    fclose($pipes[1]); fclose($pipes[2]); proc_close($process);\n    return $output;\n}\n";
        return new(rewritten,
            "The command is no longer a shell string. proc_open receives the program and the user's value as separate arguments, so ; | $( ) and backticks cannot start another command.",
            ["The value is still passed to the program. If it can start with '-', the program may read it as an option."],
            ["Call with an ordinary value; confirm the same output.", "Call with a value like \"example.com; id\"; confirm the extra command does not run.", "Run the project's tests, then use Verify fix."]);
    }

    // `ping -c 1 #{host}`  →  Open3.capture2("ping", "-c", "1", host);  system("nslookup #{host}")  →  Resolv.getaddresses(host)
    private static ReviewedFix? RubyShellCommand(ReviewedFixInput input)
    {
        if (!Ext(input, "rb") || !Is(input, "CWE-78", "CWE-77", "CWE-95", "CWE-94")) return null;
        var changed = 0;
        string? Rewrite(Match match, bool backtick)
        {
            var words = ShellWords(match.Groups["cmd"].Value);
            if (words.Length == 0) return null;
            changed++;
            if (words.Length == 1 && words[0] == "nslookup")
                return "Resolv.getaddresses(" + match.Groups["v"].Value + ")";
            var args = string.Join(", ", words.Select(w => "\"" + w + "\"").Append(match.Groups["v"].Value));
            return backtick ? $"Open3.capture2({args}).first" : $"Open3.capture2({args})";
        }
        var code = Regex.Replace(input.Code, @"`(?<cmd>[^`#\n]*\s)#\{(?<v>\w+)\}`",
            match => Rewrite(match, true) ?? match.Value);
        code = Regex.Replace(code, @"\b(?<f>system|exec|spawn)\(\s*""(?<cmd>[^""#\n]*\s)#\{(?<v>\w+)\}""\s*\)",
            match => Rewrite(match, false) ?? match.Value);
        if (code.Contains("Open3.capture2") && !code.Contains("require \"open3\"") && !code.Contains("require 'open3'"))
            code = "require \"open3\"\n" + code;
        if (code.Contains("Resolv.getaddresses") && !code.Contains("require \"resolv\"") && !code.Contains("require 'resolv'"))
            code = "require \"resolv\"\n" + code;
        code = Regex.Replace(code, @"(\w+)\s*=\s*Open3\.capture2\(([^)\n]+)\)\.first", "$1, status = Open3.capture2($2)");
        if (code.Contains("status = Open3.capture2")) code = code.Replace("$?", "status");
        if (changed == 0) return null;
        return new(code,
            "Commands no longer pass through a shell. Open3.capture2 starts a program that has its own arguments, and the user's value is one of those arguments, so shell characters have no effect. A plain nslookup is replaced with Resolv.getaddresses, which looks up the name without a shell. capture2 returns the output; the exit status is the second value.",
            ["The user's value is still passed to the program. If it can start with '-', the program may read it as an option; validate it if that matters."],
            ["Call with an ordinary host name; confirm the same output and success check.", "Call with \"example.com; touch /tmp/pwned\"; confirm no file is created.", "Run the project's tests, then use Verify fix."]);
    }

    // snprintf(command, ..., "tar ... %s", name); system(command);  →  posix_spawnp argument list
    private static ReviewedFix? CCommandArguments(ReviewedFixInput input)
    {
        if (!Ext(input, "c", "h") || !Is(input, "CWE-78", "CWE-77")) return null;
        var m = Find(input.Code, """(?m)^(?<i>[ \t]*)char (?<buf>\w+)\s*\[\s*\d+\s*\]\s*;[ \t]*\r?\n[ \t]*snprintf\(\s*\k<buf>\s*,\s*sizeof\s+\k<buf>\s*,\s*"(?<fmt>[^"\n]*)"\s*,\s*(?<v>\w+)\s*\)\s*;[ \t]*\r?\n[ \t]*system\(\s*\k<buf>\s*\)\s*;""");
        if (!m.Success) return null;
        var format = m.Groups["fmt"].Value;
        if (format.Length < 2 || !format.EndsWith("%s", StringComparison.Ordinal) || format.IndexOf('%') != format.Length - 2) return null;
        var words = ShellWords(format[..^2]);
        if (words.Length == 0) return null;
        var list = string.Join(", ", words.Select(w => "\"" + w.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"").Append("(char *)" + m.Groups["v"].Value).Append("NULL"));
        var indent = m.Groups["i"].Value;
        var code = Splice(input.Code, m,
            $"{indent}char *argv[] = {{ {list} }};\n{indent}pid_t child;\n{indent}if (posix_spawnp(&child, argv[0], NULL, NULL, argv, environ) == 0)\n{indent}    waitpid(child, NULL, 0);");
        if (!code.Contains("<spawn.h>", StringComparison.Ordinal))
        {
            var includes = Find(code, """(?m)^(?:#include\s*[<"][^>"\n]+[>"]\s*\n)+""");
            if (!includes.Success) return null;
            code = Splice(code, includes, includes.Value + "#include <spawn.h>\n#include <sys/wait.h>\nextern char **environ;\n");
        }
        return new(code,
            "The name is no longer copied into a shell command. posix_spawnp starts tar directly and passes the name as one argument, so characters such as ; | $( ) cannot start another command. The function still waits for tar to finish, as system did.",
            ["This uses the POSIX spawn API (spawn.h and sys/wait.h) and the process environ pointer. On Windows the same shape is an argument list passed to CreateProcess.", "tar is found on PATH, as the shell would have found it.", "The name is still passed to tar. If it can start with '-', tar may read it as an option."],
            ["Call with an ordinary file name; confirm the archive is created.", "Call with a name like \"x; touch /tmp/pwned\"; confirm no extra file is created and tar sees that text as the path.", "Run the project's tests, then use Verify fix."]);
    }

    // Runtime.getRuntime.exec("tar ... " + name)  →  new ProcessBuilder("tar", ..., name).start()
    private static ReviewedFix? ScalaCommandArguments(ReviewedFixInput input)
    {
        if (!Ext(input, "scala") || !Is(input, "CWE-78", "CWE-77")) return null;
        var m = Find(input.Code, @"Runtime\.getRuntime(?:\(\))?\.exec\(\s*""(?<cmd>[^""\n]*\s)""\s*\+\s*(?<v>\w+)\s*\)");
        var words = m.Success ? ShellWords(m.Groups["cmd"].Value) : [];
        if (words.Length == 0) return null;
        var arguments = string.Join(", ", words.Select(w => "\"" + w.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"").Append(m.Groups["v"].Value));
        var code = Splice(input.Code, m, $"new ProcessBuilder({arguments}).start()");
        if (Regex.IsMatch(code, @"\.exec\s*\(")) return null;
        return new(code,
            "The command no longer goes through a shell. ProcessBuilder starts tar directly and passes the name as one argument, so characters such as ; | $( ) cannot start another command. start() still returns the process.",
            ["tar is found on PATH, as the shell would have found it.", "The name is still passed to tar. If it can start with '-', tar may read it as an option."],
            ["Call with an ordinary file name; confirm the archive is created.", "Call with a name like \"x; touch /tmp/pwned\"; confirm no extra file is created.", "Run the project's tests, then use Verify fix."]);
    }

    // return "SELECT ... '%\(term)%'"  →  ("SELECT ... ?", "%" + term + "%")
    private static ReviewedFix? SwiftBoundSql(ReviewedFixInput input)
    {
        if (!Ext(input, "swift") || !Is(input, "CWE-89")) return null;
        var m = Find(input.Code, """(?m)^(?<i>[ \t]*)return "(?<sql>SELECT\b[^"\\\n]*)\\\((?<v>\w+)\)(?<tail>[^"\n]*)"[ \t]*$""");
        if (!m.Success) return null;
        var sql = m.Groups["sql"].Value;
        var tail = m.Groups["tail"].Value;
        var value = m.Groups["v"].Value;
        string query, bound;
        if (sql.EndsWith("'%", StringComparison.Ordinal) && tail == "%'")
        {
            query = sql[..^2] + "?";
            bound = "\"%\" + " + value + " + \"%\"";
        }
        else if (sql.EndsWith("'", StringComparison.Ordinal) && tail.StartsWith("'", StringComparison.Ordinal))
        {
            query = sql[..^1] + "?" + tail[1..];
            bound = value;
        }
        else return null;
        var signatures = Regex.Matches(input.Code, @"(?m)^func\s+\w+\s*\([^)\n]*\)\s*->\s*String\b");
        var signature = signatures.Cast<Match>().LastOrDefault(s => s.Index < m.Index);
        if (signature == null) return null;
        var code = Splice(input.Code, m, $"{m.Groups["i"].Value}return (\"{query}\", {bound})");
        code = code[..signature.Index] + signature.Value.Replace("-> String", "-> (String, String)") + code[(signature.Index + signature.Length)..];
        if (code.Contains("\\(", StringComparison.Ordinal)) return null;
        return new(code,
            "The function no longer returns a finished SQL string. It returns the query with a ? placeholder and the search text, including the LIKE percent signs, as a separate value. The caller prepares that query and binds the second value, so quotes or SQL in the term cannot change the query.",
            ["Callers that used the old String return must take the pair and bind the second value. A column or table name still cannot be bound this way.", "LIKE wildcards typed by the user (% and _) still widen the search; escape them if that matters."],
            ["Call with an ordinary term; confirm the bound value is %term% and the same rows come back.", "Call with a term like ' OR '1'='1; confirm it is bound as text and returns no extra rows.", "Run the project's tests, then use Verify fix."]);
    }

    // String filter = "(&(uid=" + username + "))"; ctx.search(base, filter, controls)  →  "{0}" filter argument
    private static ReviewedFix? JavaLdapFilter(ReviewedFixInput input)
    {
        if (!Ext(input, "java") || !Is(input, "CWE-90") && !input.Rule.Contains("ldap", StringComparison.OrdinalIgnoreCase)) return null;
        var m = Find(input.Code, @"(?m)^(?<i>[ \t]*)String (?<f>\w+)\s*=\s*""(?<a>[^""\n]*=)""\s*\+\s*(?<v>[\w.]+)\s*\+\s*""(?<b>\)[^""\n]*)"";[ \t]*$");
        if (!m.Success) return null;
        var f = m.Groups["f"].Value;
        var search = Find(input.Code, $@"\.search\((?<base>""[^""\n]*""|[\w.]+)\s*,\s*{Regex.Escape(f)}\s*,\s*(?<controls>[^;\n]+)\)\s*;");
        var withoutComments = Regex.Replace(input.Code, @"//[^\n]*|/\*.*?\*/", "", RegexOptions.Singleline);
        if (!search.Success || search.Index < m.Index || Count(withoutComments, $@"\b{Regex.Escape(f)}\b") != 2) return null;
        var code = Splice(input.Code, search, $".search({search.Groups["base"].Value}, {f}, new Object[] {{ {m.Groups["v"].Value} }}, {search.Groups["controls"].Value});");
        code = code[..m.Index] + $"{m.Groups["i"].Value}String {f} = \"{m.Groups["a"].Value}{{0}}{m.Groups["b"].Value}\";" + code[(m.Index + m.Length)..];
        return new(code,
            "The user's value is no longer concatenated into the LDAP filter. The filter uses the {0} placeholder and the value is passed as a filter argument, which JNDI escapes (*, (, ), \\ and NUL), so it can only match the attribute value and cannot add filter clauses.",
            ["The directory server and JNDI provider are the standard ones used before; the search base and controls are unchanged."],
            ["Search for an existing user; confirm the same entry is returned.", "Search for \"*)(uid=*\"; confirm it matches nothing instead of every user.", "Run the project's tests, then use Verify fix."]);
    }

    // new RegExp(query, 'i')  →  new RegExp(escapeRegExp(query), 'i')
    private static ReviewedFix? JavaScriptRegExp(ReviewedFixInput input)
    {
        if (!Ext(input, "js", "mjs", "cjs", "ts") || !Is(input, "CWE-1333", "CWE-625", "CWE-185")) return null;
        var m = Find(input.Code, @"new RegExp\(\s*(?<v>[A-Za-z_$][\w$]*)\s*(?=[,)])");
        if (!m.Success || input.Code.Contains("escapeRegExp") || input.Code.Contains(".includes(")) return null;
        var value = m.Groups["v"].Value;
        var literalSearch = Find(input.Code, $@"new RegExp\(\s*{value}\s*,\s*['""]i['""]\s*\)[\s\S]{{0,200}}?\.test\(");
        if (literalSearch.Success)
        {
            var assignment = Find(input.Code, $@"(?m)^(?<i>[ \t]*)(?:const|let|var)\s+\w+\s*=\s*new RegExp\(\s*{value}\s*,\s*['""]i['""]\s*\)\s*;[ \t]*\r?\n");
            var code = assignment.Success
                ? Splice(input.Code, assignment, $"{assignment.Groups["i"].Value}const needle = String({value}).toLowerCase();\n")
                : Splice(input.Code, m, $"String({value})");
            code = Regex.Replace(code, @"\b\w+\.test\(\s*(?<label>\w+)\s*\)", "String($1).toLowerCase().includes(needle)");
            return new(code,
                "The search no longer builds a regular expression from the user's text. It compares lower-case text with includes, so characters like ( * + ? are matched literally and cannot cause catastrophic backtracking.",
                ["This is a literal, case-insensitive search. Callers that relied on entering real regular expressions need a different, bounded pattern feature."],
                ["Search for ordinary text; confirm the same labels match.", "Search for \"(a+)+$\"; confirm it is treated as plain text and returns immediately.", "Run the project's tests, then use Verify fix."]);
        }
        var declaration = TopLevelDeclarationBefore(input.Code, m.Index, @"(?:export\s+)?(?:async\s+)?function|const|let|var|class");
        if (declaration is not { } at) return null;
        var escaped = Splice(input.Code, m, $"new RegExp(escapeRegExp({value})");
        escaped = InsertBeforeLine(escaped, at, "function escapeRegExp(value) {\n  return String(value).replace(/[.*+?^${}()|[\\]\\\\]/g, '\\\\$&');\n}\n\n");
        return new(escaped,
            "The search text is escaped before it becomes a regular expression, so characters like ( * + ? are matched literally. A user can no longer supply a pattern with catastrophic backtracking (ReDoS), and plain-text searches behave as before.",
            ["Callers search for literal text. If users are meant to enter real regular expressions, this changes behavior; use a safe-regex library instead."],
            ["Search for ordinary text; confirm the same matches.", "Search for \"(a+)+$\" against a long string of a's; confirm it returns immediately with no match.", "Run the project's tests, then use Verify fix."]);
    }

    // val query = "SELECT ... '%$term%'"; connection.createStatement().executeQuery(query)
    private static ReviewedFix? KotlinPreparedSql(ReviewedFixInput input)
    {
        if (!Ext(input, "kt", "kts") || !Is(input, "CWE-89")) return null;
        var m = Find(input.Code, """(?m)^(?<i>[ \t]*)val (?<q>\w+)\s*=\s*"(?<sql>SELECT\b[^"$\n]*)\$(?<v>\w+)(?<tail>[^"\n]*)"[ \t]*\r?\n(?<j>[ \t]*)val (?<r>\w+)\s*=\s*(?<conn>[\w.]+)\.createStatement\(\)\.executeQuery\((?<q2>\w+)\)""");
        if (!m.Success || m.Groups["q"].Value != m.Groups["q2"].Value) return null;
        var sql = m.Groups["sql"].Value;
        var tail = m.Groups["tail"].Value;
        var value = m.Groups["v"].Value;
        string queryText, bound;
        if (sql.EndsWith("'%", StringComparison.Ordinal) && tail == "%'")
        {
            queryText = sql[..^2] + "?";
            bound = "\"%\" + " + value + " + \"%\"";
        }
        else if (sql.EndsWith("'", StringComparison.Ordinal) && tail.StartsWith("'", StringComparison.Ordinal))
        {
            queryText = sql[..^1] + "?" + tail[1..];
            bound = value;
        }
        else return null;
        var replacement = $"{m.Groups["i"].Value}val statement = {m.Groups["conn"].Value}.prepareStatement(\"{queryText}\")\n"
            + $"{m.Groups["j"].Value}statement.setString(1, {bound})\n"
            + $"{m.Groups["j"].Value}val {m.Groups["r"].Value} = statement.executeQuery()";
        return new(Splice(input.Code, m, replacement),
            "The search text is no longer interpolated into the SQL. prepareStatement keeps a placeholder, and setString sends the value separately, so quotes or SQL in the input cannot change the query. LIKE wildcards stay in the value, so the same rows match.",
            ["The driver accepts ? placeholders."],
            ["Search for an ordinary name; confirm the same rows.", "Search for a quote and SQL; confirm it is treated as text.", "Run the project's tests, then use Verify fix."]);
    }

    /// <summary>Splits <c>"a" + x + "b"</c> (or PHP's <c>.</c>) into literal and value parts.</summary>
    private static (List<string> Literals, List<string> Values) SplitConcatenation(string expression, char quote, string op)
    {
        var literals = new List<string>(); var values = new List<string>();
        var pieces = Regex.Matches(expression, $@"{Regex.Escape(quote.ToString())}(?<lit>[^{Regex.Escape(quote.ToString())}\n]*){Regex.Escape(quote.ToString())}|(?<val>[\w.$\[\]'()]+)");
        var expectLiteral = true;
        foreach (Match piece in pieces)
        {
            if (piece.Groups["lit"].Success)
            {
                if (expectLiteral) literals.Add(piece.Groups["lit"].Value); else literals[^1] += piece.Groups["lit"].Value;
                expectLiteral = false;
            }
            else
            {
                if (expectLiteral) literals.Add("");
                values.Add(piece.Groups["val"].Value);
                expectLiteral = true;
            }
        }
        if (expectLiteral) literals.Add("");
        return (literals, values);
    }

    private static string Wrap(BoundValue value, string quote, string op) =>
        (value.Prefix.Length > 0 ? quote + value.Prefix + quote + op : "") + value.Expression + (value.Suffix.Length > 0 ? op + quote + value.Suffix + quote : "");
}
