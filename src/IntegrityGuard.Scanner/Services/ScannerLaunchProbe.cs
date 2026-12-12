using System.ComponentModel;
using IntegrityGuard.Scanner.Abstractions;
using IntegrityGuard.Scanner.Models;

namespace IntegrityGuard.Scanner.Services;

internal static class ScannerLaunchProbe
{
    public static async Task<ScannerAvailability> CheckAsync(IScannerProcessRunner runner, string name,
        string path, string configuration, Func<string, string, string?> parseVersion, CancellationToken cancellationToken)
    {
        try
        {
            var result = await runner.RunAsync(new ProcessRunRequest
            {
                ExecutablePath = path,
                Arguments = ["--version"],
                Timeout = TimeSpan.FromSeconds(15),
                EnvironmentVariables = name == "Semgrep"
                    ? new Dictionary<string, string> { ["SEMGREP_ENABLE_VERSION_CHECK"] = "0" }
                    : null
            }, cancellationToken);
            if (result.TimedOut)
                return Unavailable("The version check timed out.");
            if (result.ExitCode != 0)
                return Unavailable($"The version check failed (exit code {result.ExitCode}). Check the scanner installation.");

            return new ScannerAvailability
            {
                Name = name,
                IsInstalled = true,
                ExecutablePath = path,
                Version = parseVersion(result.StandardOutput, result.StandardError),
                StatusMessage = $"Ready ({configuration})."
            };
        }
        catch (Win32Exception ex)
        {
            return Unavailable($"Windows could not start the scanner. {ex.Message}");
        }
        catch (IOException ex)
        {
            return Unavailable($"The scanner could not start. {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unavailable($"The scanner could not start. {ex.Message}");
        }

        ScannerAvailability Unavailable(string message) => new()
        {
            Name = name,
            ExecutablePath = path,
            StatusMessage = message
        };
    }
}
