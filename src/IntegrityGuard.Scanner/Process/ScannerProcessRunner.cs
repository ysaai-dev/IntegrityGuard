using System.Diagnostics;
using System.Text;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Scanner.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Scanner.Process;

public sealed class ScannerProcessRunner(
    IOptions<IntegrityGuardOptions> options,
    ILogger<ScannerProcessRunner> logger) : IScannerProcessRunner
{
    public async Task<ProcessRunResult> RunAsync(ProcessRunRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.ExecutablePath))
        {
            throw new ArgumentException("Executable path is required.", nameof(request));
        }

        if (!File.Exists(request.ExecutablePath))
        {
            throw new FileNotFoundException($"Scanner executable was not found: {request.ExecutablePath}", request.ExecutablePath);
        }

        var timeout = request.Timeout > TimeSpan.Zero
            ? request.Timeout
            : TimeSpan.FromSeconds(options.Value.ScannerTimeoutSeconds);

        using var process = new System.Diagnostics.Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = request.ExecutablePath,
            WorkingDirectory = string.IsNullOrWhiteSpace(request.WorkingDirectory)
                ? Path.GetDirectoryName(request.ExecutablePath) ?? Environment.CurrentDirectory
                : request.WorkingDirectory,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (var argument in request.Arguments)
        {
            process.StartInfo.ArgumentList.Add(argument);
        }

        if (request.EnvironmentVariables is not null)
        {
            foreach (var (key, value) in request.EnvironmentVariables)
            {
                process.StartInfo.Environment[key] = value;
            }
        }

        var stopwatch = Stopwatch.StartNew();
        logger.LogDebug(
            "Starting scanner process {Executable} with {ArgumentCount} argument(s).",
            request.ExecutablePath,
            request.Arguments.Count);

        if (!process.Start())
        {
            throw new InvalidOperationException($"Failed to start process: {request.ExecutablePath}");
        }

        // Scanners are non-interactive. Do not inherit the development Agent's
        // open control pipe: Python launchers can wait for input indefinitely.
        process.StandardInput.Close();

        string stdout;
        string stderr;
        var timedOut = false;

        if (request.OnOutputLine is not null)
        {
            (stdout, stderr, timedOut) = await RunWithStreamingAsync(process, request, timeout, cancellationToken, logger);
        }
        else
        {
            var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(timeout);

            try
            {
                await process.WaitForExitAsync(timeoutCts.Token);
                await Task.WhenAll(stdoutTask, stderrTask).WaitAsync(timeoutCts.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                timedOut = true;
                TryKillProcess(process, logger);
            }

            catch (OperationCanceledException)
            {
                TryKillProcess(process, logger);
                throw;
            }

            stdout = timedOut ? await SafeReadAsync(stdoutTask) : await stdoutTask;
            stderr = timedOut ? await SafeReadAsync(stderrTask) : await stderrTask;
        }

        stopwatch.Stop();

        if (timedOut)
        {
            logger.LogWarning(
                "Scanner process {Executable} timed out after {TimeoutSeconds}s.",
                request.ExecutablePath,
                timeout.TotalSeconds);
        }

        return new ProcessRunResult
        {
            ExitCode = timedOut ? -1 : process.ExitCode,
            StandardOutput = stdout,
            StandardError = stderr,
            Duration = stopwatch.Elapsed,
            TimedOut = timedOut
        };
    }

    private static async Task<(string StdOut, string StdErr, bool TimedOut)> RunWithStreamingAsync(
        System.Diagnostics.Process process,
        ProcessRunRequest request,
        TimeSpan timeout,
        CancellationToken cancellationToken,
        ILogger logger)
    {
        var stdoutBuilder = new StringBuilder();
        var stderrBuilder = new StringBuilder();

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null)
            {
                return;
            }

            stdoutBuilder.AppendLine(e.Data);
            request.OnOutputLine!(new ProcessStreamLine(e.Data, IsError: false));
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is null)
            {
                return;
            }

            stderrBuilder.AppendLine(e.Data);
            request.OnOutputLine!(new ProcessStreamLine(e.Data, IsError: true));
        };

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout);

        var timedOut = false;
        try
        {
            await process.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            timedOut = true;
            TryKillProcess(process, logger);
        }

        catch (OperationCanceledException)
        {
            TryKillProcess(process, logger);
            throw;
        }

        try
        {
            await Task.Delay(250, CancellationToken.None);
        }
        catch
        {
            // Best-effort drain of async output handlers.
        }

        return (stdoutBuilder.ToString(), stderrBuilder.ToString(), timedOut);
    }

    private static void TryKillProcess(System.Diagnostics.Process process, ILogger logger)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to kill timed-out scanner process {Executable}.", process.StartInfo.FileName);
        }
    }

    private static async Task<string> SafeReadAsync(Task<string> readTask)
    {
        try
        {
            return await readTask.WaitAsync(TimeSpan.FromSeconds(2));
        }
        catch
        {
            return string.Empty;
        }
    }
}
