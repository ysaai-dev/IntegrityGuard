using System.Text.RegularExpressions;

namespace IntegrityGuard.Application.Security;

public sealed record MaliciousContentSignal(string Id, string Description, int Line, bool Strong);

/// <summary>
/// Language-neutral content checks for files that look planted rather than merely vulnerable. A file is reported when it
/// shows one strong signal, or at least two different supporting signals; a single risky API call is never enough.
/// </summary>
public static class MaliciousContentHeuristics
{
    public const int MaxFileBytes = 2 * 1024 * 1024;
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(1);
    private const string Eicar = @"X5O!P%@AP[4\PZX54(P^)7CC)7}$EICAR-STANDARD-ANTIVIRUS-TEST-FILE!$H+H*";

    private const string Decoder = @"(base64_decode|b64decode|atob\s*\(|FromBase64String|base64\s+(-d|--decode)|gzinflate|gzuncompress|str_rot13|unhexlify|fromCharCode)";
    private const string ExecutionSink = @"((?<![.\w])(system|passthru|shell_exec|popen|proc_open|eval|assert|exec)\s*\(|\b(execSync|spawnSync)\s*\(|Runtime\.getRuntime\(\)\.exec|new\s+ProcessBuilder|Process\.Start|subprocess\.|os\.(system|popen)|child_process|Invoke-Expression|\bIEX\b|`[^`\n]*\$)";
    private const string CommandParameter = @"['""](cmd|command|exec|execute|shell)['""]";

    private static readonly (string Id, string Description, Regex Pattern)[] StrongLine =
    [
        ("reverse-shell", "interactive shell redirected to a network socket", Rx(@"/dev/tcp/[^\s/]+/\d+|\bnc(at)?(\.exe)?\b[^\n]*\s-[ec]\s|\bbash\s+-i\s*>&|pty\.spawn\s*\(")),
        ("download-execute", "downloads code and executes it", Rx(@"\b(curl|wget)\b[^\n|]*\|\s*(sudo\s+)?(ba|z|da)?sh\b|\b(IEX|Invoke-Expression)\b[^\n]*(DownloadString|DownloadFile|Invoke-WebRequest|Invoke-RestMethod|\biwr\b|\birm\b)|(DownloadString|Invoke-WebRequest|Invoke-RestMethod)[^\n]*\|\s*(IEX|Invoke-Expression)\b")),
        ("decode-execute", "executes decoded or encoded content", Rx(@"((?<![.\w])(eval|exec|assert|system|passthru|popen)\s*\(|(?<![.\w])eval\s+[""'$]|\b(Invoke-Expression|IEX)\b|\bnew\s+Function\s*\()[^\n]{0,120}?" + Decoder)),
    ];

    private static readonly (string Id, string Description, Regex Pattern)[] SupportingLine =
    [
        ("obfuscation", "obfuscated identifiers, encoded literals or split keywords", Rx(@"\b_0x[0-9a-f]{2,}|String\.fromCharCode\(\s*\d+\s*,|-Enc(odedCommand)?\s+\S|['""][A-Za-z-]{1,8}['""]\s*\+\s*['""][A-Za-z-]{1,8}['""]\s*\+\s*['""]|['""](?![0-9a-f]+['""])[A-Za-z0-9+/]{60,}={0,2}['""]")),
        ("dynamic-execution", "executes code built at run time", Rx(@"(?<![.\w])eval\s*\(\s*[$\w]|\bnew\s+Function\s*\(|(?<![.\w])assert\s*\(\s*\$|^\s*@?\$\w+\s*\(\s*\$|^\s*&\s*\$\w+\s|(?<![.\w])exec\s*\(\s*(compile|base64|\w+\()")),
        ("hidden-launch", "launches a hidden or profile-less interpreter", Rx(@"-W(indowStyle)?\s+Hidden\b|-NoP(rofile)?\b[^\n]*-(Enc|EncodedCommand)\b")),
    ];

    private static readonly Regex RequestCommand = Rx(
        @"\$_(GET|POST|REQUEST|COOKIE)\s*\[\s*" + CommandParameter
        + @"|getParameter\s*\(\s*" + CommandParameter
        + @"|Request(\.QueryString|\.Form|\.Params)?\s*\[\s*" + CommandParameter
        + @"|\breq(uest)?\.(query|body|params|args|form|GET|POST)\s*(\.get\s*\(\s*|\[\s*)" + CommandParameter
        + @"|\breq\.(query|body|params)\.(cmd|command|exec|execute|shell)\b");
    private static readonly Regex Sink = Rx(ExecutionSink + @"|^\s*@?\$\w+\s*\(\s*\$");
    private static readonly Regex SocketConnect = Rx(@"\.connect\s*\(|Net\.Sockets\.TCPClient|new\s+Socket\s*\(|net\.connect\s*\(|socket\.create_connection");
    private static readonly Regex SocketRead = Rx(@"\.recv\s*\(|GetStream\s*\(|getInputStream\s*\(|\.on\s*\(\s*['""]data['""]");
    private static readonly Regex NetworkFetch = Rx(@"\bfetch\s*\(|DownloadString|urlopen\s*\(|requests\.get\s*\(|Invoke-WebRequest|\bcurl\b|\bwget\b|WebClient|HttpClient");
    private static readonly Regex RequestAssignedVariable = Rx(@"\$(?<v>[A-Za-z_]\w*)\s*=\s*(?:\([^;\n]*\)\s*)?\$_(?:GET|POST|REQUEST|COOKIE)\b");
    private static readonly Regex DirectRequestEval = Rx(@"(?<![.\w])(?:eval|assert)\s*\(\s*\$_(?:GET|POST|REQUEST|COOKIE)\b");
    private static readonly Regex EvalOfVariable = Rx(@"(?<![.\w])(?:eval|assert)\s*\(\s*\$(?<v>[A-Za-z_]\w*)");

    /// <summary>Signals found in <paramref name="text"/>; empty when the file does not look malicious.</summary>
    public static IReadOnlyList<MaliciousContentSignal> Inspect(string text)
    {
        if (string.IsNullOrEmpty(text) || text.Contains('\0')) return [];
        var lines = text.Split('\n');
        var signals = new List<MaliciousContentSignal>();
        void Add(string id, string description, int line, bool strong)
        {
            if (signals.All(s => s.Id != id)) signals.Add(new(id, description, line, strong));
        }

        // Antivirus products only treat the EICAR string as the test file when the file starts with it.
        if (text.TrimStart('\uFEFF').StartsWith(Eicar, StringComparison.Ordinal))
            Add("eicar", "EICAR antivirus test signature", 1, true);

        int? requestCommandLine = null, sinkLine = null, connectLine = null, readLine = null, fetchLine = null;
        var requestVariables = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.Length > 4000) line = line[..4000];
            try
            {
                foreach (var (id, description, pattern) in StrongLine)
                    if (pattern.IsMatch(line)) Add(id, description, i + 1, true);
                foreach (var (id, description, pattern) in SupportingLine)
                    if (pattern.IsMatch(line)) Add(id, description, i + 1, false);
                if (RequestCommand.IsMatch(line)) requestCommandLine ??= i + 1;
                if (Sink.IsMatch(line)) sinkLine ??= i + 1;
                if (SocketConnect.IsMatch(line)) connectLine ??= i + 1;
                if (SocketRead.IsMatch(line)) readLine ??= i + 1;
                if (NetworkFetch.IsMatch(line)) fetchLine ??= i + 1;
                foreach (Match assigned in RequestAssignedVariable.Matches(line))
                    requestVariables.Add(assigned.Groups["v"].Value);
                if (DirectRequestEval.IsMatch(line))
                    Add("request-eval", "evaluates code taken from a web request", i + 1, true);
                else if (EvalOfVariable.Match(line) is { Success: true } executed && requestVariables.Contains(executed.Groups["v"].Value))
                    Add("request-eval", "evaluates code taken from a web request", i + 1, true);
            }
            catch (RegexMatchTimeoutException) { }
        }

        if (requestCommandLine is int request && sinkLine is not null)
            Add("web-shell", "runs a command taken from a web request parameter", request, true);
        if (connectLine is int connect && readLine is not null && sinkLine is not null)
            Add("reverse-shell", "executes commands received over a network connection", connect, true);
        if (fetchLine is int fetch && signals.Any(s => s.Id == "dynamic-execution"))
            Add("remote-code", "fetches content from the network and executes code at run time", fetch, false);

        return signals.Any(s => s.Strong) || signals.Count(s => !s.Strong) >= 2
            ? signals.OrderByDescending(s => s.Strong).ThenBy(s => s.Line).ToArray()
            : [];
    }

    private static Regex Rx(string pattern) =>
        new(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled, Budget);
}
