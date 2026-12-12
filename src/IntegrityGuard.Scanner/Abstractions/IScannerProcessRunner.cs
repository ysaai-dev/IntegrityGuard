namespace IntegrityGuard.Scanner.Abstractions;

public interface IScannerProcessRunner
{
    Task<ProcessRunResult> RunAsync(ProcessRunRequest request, CancellationToken cancellationToken = default);
}

public sealed class ProcessRunRequest
{
    public required string ExecutablePath { get; init; }
    public IReadOnlyList<string> Arguments { get; init; } = [];
    public string WorkingDirectory { get; init; } = string.Empty;
    public TimeSpan Timeout { get; init; } = TimeSpan.FromMinutes(10);
    public IReadOnlyDictionary<string, string>? EnvironmentVariables { get; init; }

    /// <summary>When set, stdout/stderr lines are reported as they arrive (full output is still captured).</summary>
    public Action<ProcessStreamLine>? OnOutputLine { get; init; }
}

public readonly record struct ProcessStreamLine(string Text, bool IsError);

public sealed class ProcessRunResult
{
    public int ExitCode { get; init; }
    public string StandardOutput { get; init; } = string.Empty;
    public string StandardError { get; init; } = string.Empty;
    public TimeSpan Duration { get; init; }
    public bool TimedOut { get; init; }
}
