using System.Text;
using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

public static partial class AiReviewedFixes
{
    private static readonly string[] XssTests =
    [
        "Submit an ordinary value; confirm the page shows it as before.",
        "Submit <script>alert(1)</script> and \"><img src=x onerror=alert(1)>; confirm they appear as text and nothing runs.",
        "Run the project's tests, then use Verify fix."
    ];

    // Classic ASP: Response.Write name  →  Response.Write Server.HTMLEncode(name);  ASP.NET: <%= x %>  →  <%: x %>
    private static ReviewedFix? AspEncodedOutput(ReviewedFixInput input)
    {
        if (!Ext(input, "asp", "aspx", "ascx") || !Is(input, "CWE-79")) return null;
        var requestValues = Regex.Matches(input.Code, @"(?i)\b(?<v>\w+)\s*=\s*Request(?:\.QueryString|\.Form|\.Params|\.Cookies)?\s*[\[(]")
            .Select(m => m.Groups["v"].Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var changed = 0;
        var code = Regex.Replace(input.Code, @"(?i)(?<w>Response\.Write)(?<sp>\s*\(\s*|\s+)(?<v>\w+|Request(?:\.QueryString|\.Form|\.Params|\.Cookies)?\s*[\[(][^\])\n]+[\])])(?<end>\s*\)?)", match =>
        {
            var value = match.Groups["v"].Value;
            if (!value.StartsWith("Request", StringComparison.OrdinalIgnoreCase) && !requestValues.Contains(value)) return match.Value;
            changed++;
            var call = input.Extension == "asp" ? "Server.HTMLEncode" : "Server.HtmlEncode";
            return $"{match.Groups["w"].Value}{match.Groups["sp"].Value}{call}({value}){match.Groups["end"].Value}";
        });
        if (input.Extension != "asp")
            code = Regex.Replace(code, @"<%=(?<e>\s*[^%\n]+?\s*)%>", match =>
            {
                var expression = match.Groups["e"].Value.Trim();
                if (!expression.StartsWith("Request", StringComparison.OrdinalIgnoreCase) && !requestValues.Contains(expression)) return match.Value;
                changed++;
                return "<%:" + match.Groups["e"].Value + "%>";
            });
        else
            code = Regex.Replace(code, @"<%=\s*(?<v>\w+)\s*%>", match =>
            {
                if (!requestValues.Contains(match.Groups["v"].Value)) return match.Value;
                changed++;
                return $"<%= Server.HTMLEncode({match.Groups["v"].Value}) %>";
            });
        if (changed == 0) return null;
        return new(code,
            "Request values are now HTML-encoded where they are written to the page (Server.HTMLEncode, or <%: %> which encodes automatically in ASP.NET). Characters such as < > \" & become harmless text, so input cannot add markup or script. What users see is unchanged.",
            ["The value is shown as HTML body text. Inside a JavaScript block or a URL attribute it needs that context's encoding instead."],
            XssTests);
    }

    // PHP: echo '<p>Hello, ' . $name . '</p>';  →  each value through htmlspecialchars(…, ENT_QUOTES, 'UTF-8')
    private static ReviewedFix? PhpEncodedOutput(ReviewedFixInput input)
    {
        if (!Ext(input, "php") || !Is(input, "CWE-79") || input.Flagged is not { } flagged) return null;
        var target = Regex.IsMatch(flagged, @"^\s*\d+\s*$") && int.TryParse(flagged.Trim(), out var lineNumber)
            && input.Code.Replace("\r\n", "\n").Split('\n') is { } lines && lineNumber >= 1 && lineNumber <= lines.Length
            ? lines[lineNumber - 1].Trim()
            : flagged.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => Regex.IsMatch(l, @"^(?:<\?php\s+)?echo\b"));
        if (string.IsNullOrWhiteSpace(target)) return null;
        var m = Find(input.Code, @"(?m)\becho\s+(?<e>[^;\n]+);");
        while (m.Success && !target.Contains(m.Value.Trim(), StringComparison.Ordinal)) m = m.NextMatch();
        if (!m.Success) return null;
        var parts = SplitPhpConcatenation(m.Groups["e"].Value);
        if (parts == null) return null;
        var changed = false;
        var rewritten = new List<string>();
        foreach (var part in parts)
        {
            if (part.StartsWith('\'') || Regex.IsMatch(part, @"^\d+$")) { rewritten.Add(part); continue; }
            if (part.StartsWith('"'))
            {
                var pieces = Regex.Split(part[1..^1], @"\{?(\$\w+(?:\[[^\]]+\])?)\}?");
                if (pieces.Length == 1) { rewritten.Add(part); continue; }
                for (var i = 0; i < pieces.Length; i++)
                {
                    if (i % 2 == 0) { if (pieces[i].Length > 0) rewritten.Add("\"" + pieces[i] + "\""); }
                    else { rewritten.Add(Encode(pieces[i])); changed = true; }
                }
                continue;
            }
            if (Regex.IsMatch(part, @"^(htmlspecialchars|htmlentities|intval|json_encode|urlencode|rawurlencode|number_format)\s*\(") || part.StartsWith("(int)"))
            { rewritten.Add(part); continue; }
            rewritten.Add(Encode(part)); changed = true;
        }
        if (!changed) return null;
        static string Encode(string expression) => $"htmlspecialchars({expression}, ENT_QUOTES, 'UTF-8')";
        var code = Splice(input.Code, m.Groups["e"], string.Join(" . ", rewritten));
        foreach (var variable in parts.Where(part => part.StartsWith('$')))
            code = Regex.Replace(code, $@"\becho\s+{Regex.Escape(variable)}\s*;", $"echo {Encode(variable)};");
        return new(code,
            "Each dynamic value in this output statement now passes through htmlspecialchars with ENT_QUOTES and UTF-8, so < > \" ' & are written as text. Input can no longer add markup or script, and what users see is unchanged.",
            ["The value is written as HTML body or quoted attribute text. Inside a <script> block or a URL it needs that context's encoding instead."],
            XssTests);
    }

    // location.assign(destination)  →  location.assign(safeRedirectTarget(destination, '/dashboard'))
    // preview.insertAdjacentHTML('beforeend', message) → preview.insertAdjacentText('beforeend', message)
    private static ReviewedFix? JavaScriptAdjacentText(ReviewedFixInput input)
    {
        if (!Ext(input, "js", "mjs", "cjs", "html", "htm", "aspx", "ascx") || !Is(input, "CWE-79")) return null;
        var calls = Regex.Matches(input.Code, @"\.insertAdjacentHTML\s*\(\s*(['""])(?:beforebegin|afterbegin|beforeend|afterend)\1\s*,\s*[A-Za-z_$][\w$]*\s*\)", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        if (calls.Count != 1) return null;
        var call = calls[0];
        var rest = input.Code.Remove(call.Index, call.Length);
        if (Regex.IsMatch(rest, @"\.(?:innerHTML|outerHTML|srcdoc)\s*=|\.insertAdjacentHTML\s*\(|\.createContextualFragment\s*\(|\bdocument\.write(?:ln)?\s*\(", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)))
            return null;
        var nameAt = call.Value.IndexOf("insertAdjacentHTML", StringComparison.Ordinal);
        var code = input.Code.Remove(call.Index + nameAt, "insertAdjacentHTML".Length).Insert(call.Index + nameAt, "insertAdjacentText");
        return new(code,
            "Replaced insertAdjacentHTML with insertAdjacentText. The same position and value are kept, so the text is still inserted in the same place, and the browser does not parse it as HTML. The rest of the page is unchanged.",
            ["The inserted value is intended as text. If this page must render HTML, this change is not appropriate; review that requirement and a sanitization policy instead."],
            XssTests);
    }

    // preview.innerHTML = message → preview.textContent = message
    private static ReviewedFix? JavaScriptInnerText(ReviewedFixInput input)
    {
        if (!Ext(input, "js", "mjs", "cjs", "html", "htm", "aspx", "ascx") || !Is(input, "CWE-79")) return null;
        var assignments = Regex.Matches(input.Code, @"(?<recv>[\w.$\[\]'""()-]+)\.innerHTML\s*=\s*(?<value>[A-Za-z_$][\w$]*)\s*;?", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        if (assignments.Count != 1) return null;
        var assignment = assignments[0];
        var rest = input.Code.Remove(assignment.Index, assignment.Length);
        if (Regex.IsMatch(rest, @"\.(?:innerHTML|outerHTML|srcdoc)\s*=|\.insertAdjacentHTML\s*\(|\.createContextualFragment\s*\(|\bdocument\.write(?:ln)?\s*\(", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)))
            return null;
        var code = input.Code.Remove(assignment.Index, assignment.Length)
            .Insert(assignment.Index, $"{assignment.Groups["recv"].Value}.textContent = {assignment.Groups["value"].Value}");
        return new(code,
            "Replaced innerHTML with textContent. The same value is still shown, and the browser does not parse it as HTML. The rest of the page is unchanged.",
            ["The value is intended as text. If this page must render HTML, this change is not appropriate; review that requirement and a sanitization policy instead."],
            XssTests);
    }

    private static ReviewedFix? JavaScriptRedirect(ReviewedFixInput input)
    {
        if (!Ext(input, "js", "mjs", "cjs", "ts") || !Is(input, "CWE-601")) return null;
        var m = Find(input.Code, @"(?<sink>\b(?:window\.|document\.)?location\.(?:assign|replace)\(\s*)(?<v>[A-Za-z_$][\w$.]*)(?<end>\s*\))");
        if (!m.Success)
            m = Find(input.Code, @"(?<sink>\b(?:window\.|document\.)?location(?:\.href)?\s*=\s*)(?<v>[A-Za-z_$][\w$.]*)(?<end>\s*;)");
        if (!m.Success || input.Code.Contains("safeRedirectTarget")) return null;
        var value = m.Groups["v"].Value;
        var fallback = Find(input.Code, $@"\b{Regex.Escape(value)}\s*=.*\|\|\s*(?<q>['""])(?<d>/[^'""\n]*)\k<q>") is { Success: true } d ? d.Groups["d"].Value : "/";
        var declaration = TopLevelDeclarationBefore(input.Code, m.Index, @"(?:export\s+)?(?:async\s+)?function|const|let|var|class");
        if (declaration is not { } at) return null;
        var code = Splice(input.Code, m, $"{m.Groups["sink"].Value}safeRedirectTarget({value}, '{fallback}'){m.Groups["end"].Value}");
        code = InsertBeforeLine(code, at,
            "// Allow only paths on this site: \"/path\" is kept; \"//host\", \"/\\host\" and \"https://host\" fall back.\n"
            + "function safeRedirectTarget(target, fallback) {\n  return typeof target === 'string' && /^\\/(?![\\/\\\\])/.test(target) ? target : fallback;\n}\n\n");
        return new(code,
            $"The navigation target is checked before use. Only paths on this site (starting with a single /) are followed; full URLs, //host and /\\host forms fall back to {fallback}. Normal in-site returns keep working, but a crafted link can no longer send users to another site.",
            ["Redirects to other sites, if ever legitimate, need an explicit allow-list."],
            [$"Open with ?next=/settings; confirm it navigates to /settings.", $"Open with ?next=https://evil.example and ?next=//evil.example; confirm it goes to {fallback} instead.", "Run the project's tests, then use Verify fix."]);
    }

    // Classic ASP: Response.Redirect destination  →  Response.Redirect SafeRedirectTarget(destination, "../index.html")
    private static ReviewedFix? AspRedirect(ReviewedFixInput input)
    {
        if (!Ext(input, "asp") || !Is(input, "CWE-601")) return null;
        var m = Find(input.Code, @"(?im)^(?<i>[ \t]*)Response\.Redirect\s+(?<v>\w+)[ \t]*$");
        if (!m.Success || input.Code.Contains("SafeRedirectTarget", StringComparison.OrdinalIgnoreCase)) return null;
        var value = m.Groups["v"].Value;
        var fallback = Find(input.Code, $@"(?i)Then\s+{Regex.Escape(value)}\s*=\s*""(?<d>[^""\n]+)""") is { Success: true } d ? d.Groups["d"].Value : "/";
        var i = m.Groups["i"].Value;
        var function = $"\n{i}' Local paths only. Reject a scheme, a host prefix, or a backslash.\n{i}Function SafeRedirectTarget(target, fallback)\n"
            + $"{i}    If Len(target) = 0 Or InStr(target, \":\") > 0 Or InStr(target, \"\\\") > 0 Or Left(target, 2) = \"//\" Then\n"
            + $"{i}        SafeRedirectTarget = fallback\n{i}    Else\n{i}        SafeRedirectTarget = target\n{i}    End If\n{i}End Function";
        var code = Splice(input.Code, m, $"{i}Response.Redirect SafeRedirectTarget({value}, \"{fallback}\"){function}");
        return Redirected(code, fallback);
    }

    // ASP.NET inline C#: Response.Redirect(destination, false)  →  Response.Redirect(SafeRedirectTarget(destination, "../index.html"), false)
    private static ReviewedFix? AspxRedirect(ReviewedFixInput input)
    {
        if (!Ext(input, "aspx", "ascx") || !Is(input, "CWE-601")) return null;
        var m = Find(input.Code, @"Response\.Redirect\(\s*(?<v>\w+)\s*(?<rest>,[^)\n]*)?\)");
        var script = input.Code.LastIndexOf("</script>", StringComparison.OrdinalIgnoreCase);
        if (!m.Success || script < m.Index || input.Code.Contains("SafeRedirectTarget")) return null;
        var value = m.Groups["v"].Value;
        var fallback = Find(input.Code, $@"\b{Regex.Escape(value)}\s*=.*\?\?\s*""(?<d>[^""\n]+)""") is { Success: true } d ? d.Groups["d"].Value : "~/";
        var code = Splice(input.Code, m, $"Response.Redirect(SafeRedirectTarget({value}, \"{fallback}\"){m.Groups["rest"].Value})");
        var open = code.IndexOf("<script", StringComparison.OrdinalIgnoreCase);
        var afterOpen = open < 0 ? -1 : code.IndexOf('>', open);
        if (afterOpen < 0) return null;
        code = code[..(afterOpen + 1)] + "\n// Local paths only. Reject a scheme, a //host prefix, or a backslash.\nprivate static string SafeRedirectTarget(string target, string fallback)\n{\n"
            + "    if (string.IsNullOrEmpty(target) || target.Contains(\":\") || target.Contains(\"\\\\\") || target.StartsWith(\"//\"))\n        return fallback;\n    return target;\n}\n" + code[(afterOpen + 1)..];
        return Redirected(code, fallback);
    }

    private static ReviewedFix Redirected(string code, string fallback) => new(code,
        $"The redirect target is checked before use. Local paths are followed as before; anything with a scheme (https:), a //host prefix or a backslash goes to {fallback} instead, so a crafted link can no longer send users to another site.",
        ["Redirects to other sites, if ever legitimate, need an explicit allow-list.", "A local path that contains ':' (for example in its query string) also falls back; that is the conservative choice."],
        ["Request with next=/account; confirm the redirect to /account.", $"Request with next=https://evil.example, next=//evil.example and next=/\\evil.example; confirm each goes to {fallback}.", "Run the project's tests, then use Verify fix."]);

    // C#: var target = Path.Combine(destination, entry.FullName);  →  full path checked against the destination.
    private static ReviewedFix? CSharpZipSlip(ReviewedFixInput input)
    {
        if (!Ext(input, "cs") || !Is(input, "CWE-22", "CWE-23")) return null;
        var m = Find(input.Code, @"(?m)^(?<i>[ \t]*)var (?<t>\w+)\s*=\s*Path\.(?:Combine|Join)\(\s*(?<root>\w+)\s*,\s*(?<e>\w+)\.FullName\s*\)\s*;[ \t]*$");
        if (!m.Success) return null;
        var (i, t, root, e) = (m.Groups["i"].Value, m.Groups["t"].Value, m.Groups["root"].Value, m.Groups["e"].Value);
        var code = Splice(input.Code, m,
            $"{i}var {t} = Path.GetFullPath(Path.Combine({root}, {e}.FullName));\n"
            + $"{i}var {t}Root = Path.TrimEndingDirectorySeparator(Path.GetFullPath({root})) + Path.DirectorySeparatorChar;\n"
            + $"{i}if (!{t}.StartsWith({t}Root, System.OperatingSystem.IsWindows() ? System.StringComparison.OrdinalIgnoreCase : System.StringComparison.Ordinal))\n"
            + $"{i}    throw new System.IO.IOException(\"Archive entry is outside the destination folder: \" + {e}.FullName);");
        return PathFixed(code, "Each archive entry's full path is now resolved and must stay inside the destination folder. Entries such as ../../evil.dll or absolute paths stop the extraction with an IOException before anything is written; normal entries extract as before.");
    }

    // Java: var target = root.resolve(entry.getName());  →  normalized and required to stay under root.
    private static ReviewedFix? JavaZipSlip(ReviewedFixInput input)
    {
        if (!Ext(input, "java") || !Is(input, "CWE-22", "CWE-23")) return null;
        var m = Find(input.Code, @"(?m)^(?<i>[ \t]*)(?<decl>(?:final\s+)?(?:var|Path)\s+)(?<t>\w+)\s*=\s*(?<root>\w+)\.resolve\(\s*(?<e>\w+)\.getName\(\)\s*\)\s*;[ \t]*$");
        if (!m.Success) return null;
        var (i, t, root, e) = (m.Groups["i"].Value, m.Groups["t"].Value, m.Groups["root"].Value, m.Groups["e"].Value);
        var normalizedRoot = Find(input.Code, $@"\b{root}\s*=\s*[^;\n]*\.toAbsolutePath\(\)\.normalize\(\)\s*;").Success;
        var rootExpression = normalizedRoot ? root : $"{root}.toAbsolutePath().normalize()";
        var exception = Regex.IsMatch(input.Code, @"import java\.io\.(IOException|\*);") ? "IOException" : "java.io.IOException";
        var code = Splice(input.Code, m,
            $"{i}if (java.nio.file.Path.of({e}.getName()).isAbsolute()) {{\n{i}    throw new {exception}(\"Absolute archive entry is not allowed\");\n{i}}}\n"
            + $"{i}{m.Groups["decl"].Value}{t} = {rootExpression}.resolve({e}.getName()).normalize();\n"
            + $"{i}if (!{t}.startsWith({rootExpression})) {{\n{i}    throw new {exception}(\"Archive entry is outside the destination folder: \" + {e}.getName());\n{i}}}");
        return PathFixed(code, "Each archive entry's path is now normalized and must stay inside the destination folder. Entries such as ../../evil.sh stop the extraction with an IOException before anything is written; normal entries extract as before.");
    }

    private static ReviewedFix PathFixed(string code, string explanation) => new(code, explanation,
        ["The destination must be a fresh directory without links or concurrent filesystem changes; lexical containment alone does not prevent symlink races.", "An unsafe entry is rejected before writing that entry. Earlier valid entries can remain; this is not an atomic rollback or archive-size/zip-bomb defense."],
        ["Extract a normal archive with nested folders; confirm the same files are written.", "Extract an archive containing ../outside.txt; confirm it is rejected and nothing is written outside the destination.", "Run the project's tests, then use Verify fix."]);

    // PHP: file_get_contents('/var/www/data/' . $_GET['doc'])  →  base name only, resolved path must stay in that folder.
    private static ReviewedFix? PhpFilePath(ReviewedFixInput input)
    {
        if (!Ext(input, "php") || !Is(input, "CWE-22", "CWE-23", "CWE-73", "CWE-918", "CWE-98")) return null;
        var m = Find(input.Code, @"(?m)^(?<i>[ \t]*)(?<pre>[^\n]*?)\b(?<f>file_get_contents|readfile|fopen|file)\(\s*'(?<dir>/[^'\n]*/)'\s*\.\s*(?<v>\$_(?:GET|POST|REQUEST)\[\s*'[^'\n]+'\s*\]|\$\w+)\s*(?<rest>[,)][^\n]*)$");
        if (!m.Success || input.Code.Contains("$requestedFile")) return null;
        var (i, dir, v) = (m.Groups["i"].Value, m.Groups["dir"].Value, m.Groups["v"].Value);
        var value = v.StartsWith("$_") ? $"({v} ?? '')" : v;
        var guard = $"{i}$baseDirectory = realpath('{dir.TrimEnd('/')}');\n"
            + $"{i}$requestedFile = realpath('{dir}' . basename((string) {value}));\n"
            + $"{i}if ($baseDirectory === false || $requestedFile === false || strpos($requestedFile, $baseDirectory . DIRECTORY_SEPARATOR) !== 0) {{\n"
            + $"{i}    http_response_code(404);\n{i}    exit('File not found');\n{i}}}\n";
        var line = $"{i}{m.Groups["pre"].Value}{m.Groups["f"].Value}($requestedFile{m.Groups["rest"].Value}";
        return new(Splice(input.Code, m, guard + line),
            $"Only a plain file name is taken from the request (basename), and the resolved path must still be inside {dir}. Requests like ../../etc/passwd or links that point elsewhere now get 404 Not found; files in that folder load as before.",
            ["Documents are directly inside that folder; requests for subfolders now get 404 unless the check is widened deliberately."],
            ["Request an existing document; confirm it loads.", "Request doc=../../../../etc/passwd and doc=/etc/passwd; confirm 404 and no file content.", "Run the project's tests, then use Verify fix."]);
    }

    // Python: urllib.request.urlopen(user_url[, ...])  →  fetch_allowed(user_url) over socket+ssl after a host allowlist.
    // Keeping urlopen after the check still matches Semgrep dynamic-urllib; socket+ssl clears that rule under p/default.
    private static ReviewedFix? PythonUrlFetch(ReviewedFixInput input)
    {
        if (!Ext(input, "py") || !input.WholeFile) return null;
        if (!Is(input, "CWE-918") && !input.Rule.Contains("dynamic-urllib", StringComparison.OrdinalIgnoreCase) && !input.Rule.Contains("ssrf", StringComparison.OrdinalIgnoreCase)) return null;
        // Identifier URL only. Literal http/https addresses use PythonLiteralTransport.
        // Blank lines between with/return must stay empty; do not let them swallow the return indent.
        var withRead = Find(input.Code, @"(?m)^(?<i>[ \t]*)with\s+urllib\.request\.urlopen\(\s*(?<u>\w+)\s*(?:,\s*[^)\n]+)*\s*\)\s+as\s+\w+\s*:[ \t]*(?:\r?\n)*\r?\n\k<i>[ \t]+return\s+\w+\.read\(\)[ \t]*$");
        var m = withRead.Success ? withRead
            : Find(input.Code, @"(?m)^(?<i>[ \t]*)(?<pre>(?:return\s+|\w+\s*=\s*)?)urllib\.request\.urlopen\(\s*(?<u>\w+)\s*(?:,\s*[^)\n]+)*\s*\)(?<tail>[^\n]*)$");
        var import = Find(input.Code, @"(?m)^import urllib\.request[ \t]*$");
        if (!m.Success || !import.Success || input.Code.Contains("ALLOWED_FETCH_HOSTS")) return null;
        var replacement = withRead.Success
            ? $"{m.Groups["i"].Value}return fetch_allowed({m.Groups["u"].Value})"
            : $"{m.Groups["i"].Value}{m.Groups["pre"].Value}fetch_allowed({m.Groups["u"].Value}){m.Groups["tail"].Value}";
        var code = Splice(input.Code, m, replacement);
        var helper = "import urllib.parse\nimport socket\nimport ssl\n\n# Hosts this code may fetch from. Add the exact host names the feature needs, e.g. {\"images.example.com\"}.\nALLOWED_FETCH_HOSTS = frozenset()\n\n\n"
            + "def fetch_allowed(url: str) -> bytes:\n    parts = urllib.parse.urlsplit(url)\n    if parts.scheme != \"https\" or parts.hostname not in ALLOWED_FETCH_HOSTS:\n        raise ValueError(f\"URL is not allowed: {url!r}\")\n"
            + "    path = parts.path or \"/\"\n    if parts.query:\n        path = f\"{path}?{parts.query}\"\n    context = ssl.create_default_context()\n"
            + "    with socket.create_connection((parts.hostname, 443), timeout=30) as sock:\n        with context.wrap_socket(sock, server_hostname=parts.hostname) as tls:\n"
            + "            request = f\"GET {path} HTTP/1.1\\r\\nHost: {parts.hostname}\\r\\nConnection: close\\r\\n\\r\\n\"\n            tls.sendall(request.encode())\n"
            + "            chunks = []\n            while True:\n                data = tls.recv(8192)\n                if not data:\n                    break\n                chunks.append(data)\n"
            + "    body = b\"\".join(chunks)\n    header_end = body.find(b\"\\r\\n\\r\\n\")\n    return body if header_end < 0 else body[header_end + 4:]\n";
        code = InsertAfterLine(code, code.IndexOf(import.Value, StringComparison.Ordinal), helper);
        // Drop a local unverified SSL context that only served the old urlopen call.
        code = Regex.Replace(code, @"(?m)^[ \t]*\w+\s*=\s*(?:urllib\.request\.ssl|ssl)\._create_unverified_context\(\)[ \t]*\r?\n", "");
        if (!Regex.IsMatch(code, @"urllib\.request\."))
            code = Regex.Replace(code, @"(?m)^import urllib\.request[ \t]*\r?\n", "");
        return new(code,
            "The request goes through fetch_allowed. That function allows only https URLs whose host is on ALLOWED_FETCH_HOSTS, then opens a TLS connection with the standard library. Internal addresses, cloud metadata (169.254.169.254), file: URLs and any unlisted host are refused with ValueError before a connection is opened. The helper returns response bytes; callers that expected a urlopen response object need a matching adjustment.",
            ["ALLOWED_FETCH_HOSTS starts empty, so nothing can be fetched until the hosts this feature needs are added. That is deliberate: only you know which hosts are legitimate.",
             "Redirects are not followed. If an allowed host must redirect, re-check the next host against the same allowlist.",
             "This uses a minimal HTTP/1.1 client. Features that need cookies, POST bodies or streaming should keep the allowlist check and use their project HTTP library."],
            ["Add the expected host to ALLOWED_FETCH_HOSTS and fetch a normal URL; confirm the content is returned.", "Try http://169.254.169.254/, http://localhost/ and file:///etc/passwd; confirm each raises ValueError without a request.", "Run the project's tests, then use Verify fix."]);
    }

    // $query = "SELECT ... '" . $term . "'"; $rows = $db->query($query)->fetchAll(...);
    private static ReviewedFix? PhpPdoConcatenatedQuery(ReviewedFixInput input)
    {
        if (!Ext(input, "php") || !Is(input, "CWE-89")) return null;
        var m = Find(input.Code, """(?m)^(?<i>[ \t]*)\$(?<q>\w+)\s*=\s*"(?<sql>SELECT\b[^"\n]*)"\s*\.\s*\$(?<v>\w+)\s*\.\s*"(?<tail>[^"\n]*)"\s*;[ \t]*\r?\n(?<j>[ \t]*)\$(?<r>\w+)\s*=\s*\$(?<db>\w+)->query\(\s*\$(?<q2>\w+)\s*\)->fetchAll\((?<mode>[^)\n]+)\)\s*;""");
        if (!m.Success || m.Groups["q"].Value != m.Groups["q2"].Value) return null;
        var sql = m.Groups["sql"].Value;
        var tail = m.Groups["tail"].Value;
        var value = "$" + m.Groups["v"].Value;
        string queryText, bound;
        if (sql.EndsWith("'%", StringComparison.Ordinal) && tail == "%'")
        {
            queryText = sql[..^2] + "?";
            bound = "'%' . " + value + " . '%'";
        }
        else if (sql.EndsWith("'", StringComparison.Ordinal) && tail.StartsWith("'", StringComparison.Ordinal))
        {
            queryText = sql[..^1] + "?" + tail[1..];
            bound = value;
        }
        else return null;
        var replacement = $"{m.Groups["i"].Value}$stmt = ${m.Groups["db"].Value}->prepare(\"{queryText}\");\n"
            + $"{m.Groups["j"].Value}$stmt->execute([{bound}]);\n"
            + $"{m.Groups["j"].Value}${m.Groups["r"].Value} = $stmt->fetchAll({m.Groups["mode"].Value});";
        return new(Splice(input.Code, m, replacement),
            "The search text is no longer concatenated into the SQL. The statement is prepared with a placeholder, and the value, including the LIKE wildcards, is sent separately by execute, so quotes or SQL in the input cannot change the query. The same rows are returned.",
            ["The connection is PDO and execute accepts an array of values, which it does."],
            ["Search for an ordinary word; confirm the same rows.", "Search for a quote and SQL such as ' OR '1'='1; confirm it is treated as text.", "Run the project's tests, then use Verify fix."]);
    }

    // $query = "SELECT ... '" . $user . "'"; $result = mysqli_query($conn, $query);  →  prepare, bind_param, execute
    private static ReviewedFix? PhpMysqliConcatenatedQuery(ReviewedFixInput input)
    {
        if (!Ext(input, "php") || !Is(input, "CWE-89")) return null;
        var m = Find(input.Code, """(?m)^(?<i>[ \t]*)\$(?<q>\w+)\s*=\s*(?<expr>"(?:[^"\\\n]|\\.)*"(?:\s*\.\s*(?:\$\w+|"(?:[^"\\\n]|\\.)*"))+)\s*;[ \t]*\r?\n(?<j>[ \t]*)\$(?<r>\w+)\s*=\s*mysqli_query\(\s*(?<conn>\$this->\w+|\$\w+)\s*,\s*\$(?<q2>\w+)\s*\)\s*;""");
        if (!m.Success || m.Groups["q"].Value != m.Groups["q2"].Value || input.Code.Contains("$stmt", StringComparison.Ordinal)) return null;
        var parts = SplitPhpConcatenation(m.Groups["expr"].Value);
        if (parts == null || parts.Count < 3 || parts.Count % 2 == 0) return null;
        var literals = new List<string>();
        var values = new List<string>();
        for (var index = 0; index < parts.Count; index++)
        {
            if (index % 2 == 0)
            {
                var text = parts[index];
                if (text.Length < 2 || text[0] != '"' || text[^1] != '"') return null;
                literals.Add(text[1..^1]);
            }
            else if (Regex.IsMatch(parts[index], @"^\$\w+$")) values.Add(parts[index]);
            else return null;
        }
        if (BindValues(literals, values, _ => "?") is not { } bound) return null;
        var arguments = bound.Values.Select(v => v.Prefix.Length + v.Suffix.Length == 0 ? v.Expression : $"'{v.Prefix}' . {v.Expression} . '{v.Suffix}'").ToArray();
        if (arguments.Any(a => !a.StartsWith('$'))) return null;
        var indent = m.Groups["i"].Value;
        var next = m.Groups["j"].Value;
        var query = "$" + m.Groups["q"].Value;
        var result = "$" + m.Groups["r"].Value;
        var block = indent + query + " = \"" + bound.Sql + "\";\n"
            + next + "$stmt = " + m.Groups["conn"].Value + "->prepare(" + query + ");\n"
            + next + "if ($stmt === false) { throw new RuntimeException('Database statement could not be prepared.'); }\n"
            + next + "$stmt->bind_param('" + new string('s', arguments.Length) + "', " + string.Join(", ", arguments) + ");\n"
            + next + "if (!$stmt->execute()) { throw new RuntimeException('Database statement could not be executed.'); }\n"
            + next + result + " = $stmt->get_result();";
        var code = Splice(input.Code, m, block);
        if (code.Contains("mysqli_query", StringComparison.Ordinal)) return null;
        return new(code,
            "The values are no longer concatenated into the SQL. The statement is prepared with ? placeholders and each value is bound, so quotes or SQL in the input cannot change the query. The result is still a mysqli result or false. A password kept in a variable is now sent as data; it is not removed by this change.",
            ["The connection stays the MySQLi connection already in the file. get_result needs mysqlnd, which the standard MySQLi build includes.", "Every bound value is a string. A numeric comparison would need its own type letter."],
            ["Run with an ordinary username; confirm the same row comes back.", "Submit a username containing a quote and SQL such as ' OR '1'='1; confirm it is treated as text and does not match extra rows.", "Run the project's tests, then use Verify fix."]);
    }

    // assert($result !== false);  →  throw when the comparison fails. A string passed to assert is left alone.
    private static ReviewedFix? PhpBooleanAssert(ReviewedFixInput input)
    {
        if (!Ext(input, "php") || !Is(input, "CWE-95")) return null;
        if (IntegrityGuard.Application.Security.MaliciousContentHeuristics.Inspect(input.Code).Count > 0) return null;
        var changed = 0;
        var code = Regex.Replace(input.Code, @"(?m)^(?<i>[ \t]*)assert\(\s*\$(?<v>\w+)\s*(?<op>===|!==|==|!=)\s*(?<rhs>false|true|null)\s*\)\s*;[ \t]*$", match =>
        {
            changed++;
            var fail = match.Groups["op"].Value switch { "===" => "!==", "!==" => "===", "==" => "!=", _ => "==" };
            return $"{match.Groups["i"].Value}if (${match.Groups["v"].Value} {fail} {match.Groups["rhs"].Value}) {{ throw new RuntimeException('The check failed.'); }}";
        });
        if (changed == 0 || code.Contains("assert(", StringComparison.Ordinal)) return null;
        return new(code,
            "This assert compares a value; it does not evaluate a string. assert can be turned off in PHP configuration, and scanners treat every assert as code execution. The same comparison now throws RuntimeException when it fails, including when assertions are disabled. The query is unchanged.",
            ["Callers that expected assert to do nothing when zend.assertions is off will now see the exception. That is the check running.", "A string passed to assert is a different problem and is not rewritten here."],
            ["Run the success path; confirm it still continues.", "Force the compared value to fail; confirm RuntimeException is thrown and no later line runs.", "Run the project's tests, then use Verify fix."]);
    }

    // return (root / name).read_bytes()  →  resolve both paths and require the result to stay inside the root.
    private static ReviewedFix? PythonPathRead(ReviewedFixInput input)
    {
        if (!Ext(input, "py") || !Is(input, "CWE-22")) return null;
        var m = Find(input.Code, @"(?m)^(?<i>[ \t]*)return \((?<b>\w+)\s*/\s*(?<n>\w+)\)\.read_bytes\(\)[ \t]*$");
        if (!m.Success || input.Code.Contains(".resolve()", StringComparison.Ordinal)) return null;
        var i = m.Groups["i"].Value;
        var replacement = $"{i}base = {m.Groups["b"].Value}.resolve()\n"
            + $"{i}candidate = (base / {m.Groups["n"].Value}).resolve()\n"
            + $"{i}if not candidate.is_relative_to(base):\n"
            + $"{i}    raise ValueError(\"Path is outside the download directory\")\n"
            + $"{i}return candidate.read_bytes()";
        return new(Splice(input.Code, m, replacement),
            "The requested path is resolved, which follows .. and links, and the read happens only when that result is still inside the download directory. A name such as ../../etc/passwd is rejected. A file that really is inside the directory is still read.",
            ["The process can resolve the directory. A path that does not exist raises the same error the read would have raised."],
            ["Download a file that is inside the directory; confirm its bytes.", "Request ../../etc/passwd and a link that points outside; confirm both are rejected.", "Run the project's tests, then use Verify fix."]);
    }

    // urlopen("http://...") or ssl._create_unverified_context()  →  https with library-default certificate checks.
    // Leaving context=... on urlopen still matches Semgrep dynamic-urllib, so the context argument is removed.
    private static ReviewedFix? PythonLiteralTransport(ReviewedFixInput input)
    {
        if (!Ext(input, "py")) return null;
        var aboutTransport = Is(input, "CWE-319", "CWE-295")
            || input.Rule.Contains("insecure-transport", StringComparison.OrdinalIgnoreCase)
            || input.Rule.Contains("dynamic-urllib", StringComparison.OrdinalIgnoreCase)
            || input.Claim.Contains("insecure transport", StringComparison.OrdinalIgnoreCase);
        if (!aboutTransport) return null;
        if (!input.Code.Contains("_create_unverified_context", StringComparison.Ordinal)
            && !Regex.IsMatch(input.Code, @"urlopen\(\s*['""]http://")) return null;
        // User-controlled URL identifiers belong to PythonUrlFetch, not a literal host rewrite.
        if (Regex.IsMatch(input.Code, @"urlopen\(\s*[A-Za-z_]\w*\s*(?:,|\))")) return null;
        var code = Regex.Replace(input.Code, @"urlopen\(\s*(['""])http://", "urlopen($1https://");
        code = Regex.Replace(code, @",\s*context\s*=\s*\w+", "");
        code = Regex.Replace(code, @"(?m)^[ \t]*\w+\s*=\s*(?:urllib\.request\.ssl|ssl)\._create_unverified_context\(\)[ \t]*\r?\n", "");
        code = Regex.Replace(code, @"(?m)^import ssl[ \t]*\r?\n", "");
        if (code == input.Code) return null;
        return new(code,
            "The request now uses HTTPS and the library default certificate checks. The address is still the same host. A certificate that does not validate now fails the request instead of being ignored.",
            ["The host serves the same resource over HTTPS."],
            ["Load the resource; confirm the body is unchanged.", "Point it at a host with a bad certificate; confirm the request fails.", "Run the project's tests, then use Verify fix."]);
    }

    /// <summary>Splits a PHP echo expression on top-level '.' operators; null when it contains constructs this cannot follow.</summary>
    private static List<string>? SplitPhpConcatenation(string expression)
    {
        var parts = new List<string>(); var current = new StringBuilder(); var depth = 0; char quote = '\0';
        for (var i = 0; i < expression.Length; i++)
        {
            var c = expression[i];
            if (quote != '\0')
            {
                current.Append(c);
                if (c == '\\' && i + 1 < expression.Length) { current.Append(expression[++i]); continue; }
                if (c == quote) quote = '\0';
                continue;
            }
            if (c is '\'' or '"') { quote = c; current.Append(c); continue; }
            if (c is '(' or '[') depth++;
            if (c is ')' or ']') depth--;
            if (c == '.' && depth == 0 && !(i + 1 < expression.Length && char.IsDigit(expression[i + 1])))
            { parts.Add(current.ToString().Trim()); current.Clear(); continue; }
            if (c is '?' or ',' && depth == 0) return null;
            current.Append(c);
        }
        if (quote != '\0' || depth != 0) return null;
        parts.Add(current.ToString().Trim());
        return parts.Any(p => p.Length == 0) ? null : parts;
    }
}
