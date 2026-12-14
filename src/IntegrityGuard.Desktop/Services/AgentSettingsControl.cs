using System.Diagnostics;
using System.Text;
using System.Text.Json;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Infrastructure.Services;
using IntegrityGuard.Infrastructure.Security;
using System.Security.Cryptography;

namespace IntegrityGuard.Desktop.Services;

public static class AgentSettingsControl
{
    public static async Task ExecuteAsync(string action, AgentScheduleOptions? schedule = null)
    {
        if (DevelopmentAgent.UseLocal)
        {
            if (action == "save" && schedule is not null) DevelopmentAgent.Store.Save(schedule);
            else if (action == "run") DevelopmentAgent.Store.RequestRun();
            else throw new ArgumentException("Unknown development Agent operation.");
            return;
        }
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas" };
        start.ArgumentList.Add("--agent-control");
        start.ArgumentList.Add(action);
        if (schedule is not null)
            start.ArgumentList.Add(Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(schedule))));
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not open Agent settings helper.");
        await process.WaitForExitAsync();
        if (process.ExitCode != 0) throw new InvalidOperationException("Agent operation was not completed. Check the helper error message.");
    }

    public static async Task JobsAsync(string action, List<AgentJob>? jobs = null, Guid? id = null)
    {
        if (action is not ("save-jobs" or "run-job")) throw new ArgumentException("Unknown job operation.");
        var payload = action == "save-jobs" ? JsonSerializer.Serialize(jobs ?? throw new ArgumentNullException(nameof(jobs))) : (id ?? throw new ArgumentNullException(nameof(id))).ToString();
        if (DevelopmentAgent.UseLocal)
        {
            var store = new AgentJobStore(DevelopmentAgent.Store.DirectoryPath);
            if (action == "save-jobs") store.Save(jobs!);
            else store.Request(id!.Value);
            return;
        }
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas" };
        start.ArgumentList.Add("--agent-control"); start.ArgumentList.Add(action);
        start.ArgumentList.Add(Convert.ToBase64String(Encoding.UTF8.GetBytes(payload)));
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not open job helper.");
        await process.WaitForExitAsync();
        if (process.ExitCode != 0) throw new InvalidOperationException("Job operation was not completed.");
    }
    private sealed record EmailSavePayload(EmailNotificationSettings Settings, string DataDirectory);
    private sealed record FtpCredentialPayload(Guid ProfileId, string Binding, string Password);

    public static async Task SaveAgentFtpPasswordAsync(Guid profileId, string binding, string password)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas" };
        start.ArgumentList.Add("--agent-control");
        start.ArgumentList.Add("save-ftp-credential");
        var payload = JsonSerializer.SerializeToUtf8Bytes(new FtpCredentialPayload(profileId, binding, password));
        try
        {
            start.ArgumentList.Add(Convert.ToBase64String(ProtectedData.Protect(payload, null, DataProtectionScope.CurrentUser)));
        }
        finally { CryptographicOperations.ZeroMemory(payload); }
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not open the Agent FTP settings helper.");
        await process.WaitForExitAsync();
        if (process.ExitCode != 0) throw new InvalidOperationException("The password was not saved for the Windows Agent.");
    }

    public static async Task SaveEmailAsync(EmailNotificationSettings settings, string dataDirectory)
    {
        // Only machine-encrypted ciphertext is passed to the administrator helper, never the password.
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true, Verb = "runas" };
        start.ArgumentList.Add("--agent-control"); start.ArgumentList.Add("save-email");
        var payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new EmailSavePayload(settings, dataDirectory)));
        // Wrap the entire IPC payload for this user so machine-decryptable credentials are not exposed in process arguments.
        start.ArgumentList.Add(Convert.ToBase64String(System.Security.Cryptography.ProtectedData.Protect(payload, null,
            System.Security.Cryptography.DataProtectionScope.CurrentUser)));
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not open email settings helper.");
        await process.WaitForExitAsync();
        if (process.ExitCode != 0) throw new InvalidOperationException("Email settings were not saved. Check the helper error message.");
    }

    public static void Handle(string[] args)
    {
        var store = new AgentScheduleStore();
        if (args.Length == 3 && args[1] == "save-email")
        {
            var decoded = System.Security.Cryptography.ProtectedData.Unprotect(Convert.FromBase64String(args[2]), null,
                System.Security.Cryptography.DataProtectionScope.CurrentUser);
            var payload = JsonSerializer.Deserialize<EmailSavePayload>(Encoding.UTF8.GetString(decoded))
                ?? throw new ArgumentException("Invalid email settings.");
            if (!System.IO.Path.IsPathFullyQualified(payload.DataDirectory)) throw new ArgumentException("Invalid application data directory.");
            payload.Settings.ReaderSid = System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value;
            new EmailSettingsStore(Microsoft.Extensions.Options.Options.Create(new IntegrityGuardOptions { DataDirectory = payload.DataDirectory })).Save(payload.Settings);
        }
        else if (args.Length == 3 && args[1] == "save-ftp-credential")
        {
            var decoded = ProtectedData.Unprotect(Convert.FromBase64String(args[2]), null, DataProtectionScope.CurrentUser);
            try
            {
                var payload = JsonSerializer.Deserialize<FtpCredentialPayload>(decoded)
                    ?? throw new ArgumentException("Invalid Agent FTP settings.");
                AgentFtpCredentialStore.Save(payload.ProfileId, payload.Binding, payload.Password);
            }
            finally { CryptographicOperations.ZeroMemory(decoded); }
        }
        else if (args.Length == 3 && args[1] == "save-jobs")
            new AgentJobStore(store.DirectoryPath).Save(JsonSerializer.Deserialize<List<AgentJob>>(Encoding.UTF8.GetString(Convert.FromBase64String(args[2]))) ?? throw new ArgumentException("Invalid jobs."));
        else if (args.Length == 3 && args[1] == "run-job")
            new AgentJobStore(store.DirectoryPath).Request(Guid.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(args[2]))));
        else if (args.Length == 3 && args[1] == "save")
            store.Save(JsonSerializer.Deserialize<AgentScheduleOptions>(Encoding.UTF8.GetString(Convert.FromBase64String(args[2])))
                ?? throw new ArgumentException("Invalid Agent settings."));
        else if (args.Length == 2 && args[1] == "run") store.RequestRun();
        else if (args.Length == 2 && args[1] == "start")
        {
            using var process = Process.Start(new ProcessStartInfo("sc.exe", "start IntegrityGuardAgent")
                { UseShellExecute = false, CreateNoWindow = true }) ?? throw new InvalidOperationException("Could not start Agent.");
            process.WaitForExit();
            if (process.ExitCode != 0 && process.ExitCode != 1056)
                throw new InvalidOperationException($"Windows could not start the Agent (code {process.ExitCode}).");
        }
        else throw new ArgumentException("Unknown Agent operation.");
    }

    public static async Task<string> GetStatusAsync()
    {
        if (DevelopmentAgent.UseLocal)
            return DevelopmentAgent.IsRunning ? "Running (development)" : "Stopped (development)";
        return await GetWindowsStatusAsync();
    }

    public static async Task<string> GetWindowsStatusAsync()
    {
        using var process = Process.Start(new ProcessStartInfo("sc.exe", "query IntegrityGuardAgent")
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true })
            ?? throw new InvalidOperationException("Could not inspect the Windows Agent.");
        var output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        if (process.ExitCode == 1060) return "Not installed";
        if (process.ExitCode != 0) return "Unavailable (check Windows service access)";
        // Numeric SCM state codes remain stable across Windows display languages.
        var state = System.Text.RegularExpressions.Regex.Match(output, @":\s+([1-7])\s+\S+\s*(?:\r?\n)");
        return state.Groups[1].Value switch { "4" => "Running", "1" => "Stopped", _ => "Changing state" };
    }
}
