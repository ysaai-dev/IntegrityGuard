using System.Diagnostics;
using System.IO;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Infrastructure.Services;

namespace IntegrityGuard.Desktop.Services;

public static class DevelopmentAgent
{
#if DEBUG
    public static bool IsDevelopment => true;
#else
    public static bool IsDevelopment => false;
#endif
    private static Process? _process;
    public static bool UseLocal { get; private set; }
    private static readonly object LogGate = new();
    public static string? Error { get; private set; }
    public static bool IsRunning => _process is { HasExited: false };
    public static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IntegrityGuard", "DevelopmentAgent");
    public static string LogPath => Path.Combine(Root, "agent.log");
    public static AgentScheduleStore Store => UseLocal
        ? new AgentScheduleStore(Path.Combine(Root, "Config")) : new AgentScheduleStore();

    public static async Task StartAsync(IntegrityGuardOptions options)
    {
        if (!IsDevelopment || IsRunning) return;
        try
        {
            // Never run a second scheduler alongside an installed Windows service.
            if (await AgentSettingsControl.GetWindowsStatusAsync() != "Not installed") return;
            UseLocal = true;
            var executable = Path.Combine(AppContext.BaseDirectory, "DevelopmentAgent", "IntegrityGuard.Agent.exe");
            if (!File.Exists(executable)) throw new FileNotFoundException("Local Agent build is missing. Rebuild the Desktop project.");
            Directory.CreateDirectory(Root);
            if (!File.Exists(Store.SchedulePath)) Store.Save(new AgentScheduleOptions { Enabled = false });
            var start = new ProcessStartInfo(executable)
            {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(executable),
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
            };
            start.Environment["DOTNET_ENVIRONMENT"] = "Production";
            start.ArgumentList.Add("--AgentControl:Directory=" + Store.DirectoryPath);
            start.ArgumentList.Add("--AgentControl:ParentProcessId=" + Environment.ProcessId);
            start.ArgumentList.Add("--AgentControl:ParentStartTicks=" + Process.GetCurrentProcess().StartTime.ToUniversalTime().Ticks);
            start.ArgumentList.Add("--IntegrityGuard:DataDirectory=" + options.DataDirectory);
            foreach (var (key, value) in IntegrityGuard.Application.Security.AgentScannerConfiguration.Create(options))
                start.ArgumentList.Add("--IntegrityGuard:" + key + "=" + value);
            _process = new Process { StartInfo = start };
            _process.OutputDataReceived += (_, e) => Log(e.Data);
            _process.ErrorDataReceived += (_, e) => Log(e.Data);
            _process.Start();
            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();
            await Task.Delay(700);
            if (_process.HasExited) throw new InvalidOperationException("Local Agent exited. See " + LogPath);
            Error = null;
        }
        catch (Exception ex) { Error = ex.Message; }
    }

    private static void Log(string? line)
    {
        if (line is null) return;
        try { lock (LogGate) File.AppendAllText(LogPath, line + Environment.NewLine); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static async Task StopAsync()
    {
        if (_process is null) return;
        try
        {
            if (!_process.HasExited)
            {
                await _process.StandardInput.WriteLineAsync("stop");
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                try { await _process.WaitForExitAsync(timeout.Token); }
                catch (OperationCanceledException) { if (!_process.HasExited) _process.Kill(entireProcessTree: true); }
            }
        }
        catch (IOException) { }
        catch (InvalidOperationException) { }
        finally { _process.Dispose(); _process = null; }
    }
}
