using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace IntegrityGuard.Desktop.Services;

public interface ILocalAiRuntimeLauncher
{
    bool CanInstall { get; }
    bool IsInstalled { get; }
    void Start();
    void OpenInstaller(string path);
}

public sealed class LocalAiRuntimeLauncher : ILocalAiRuntimeLauncher
{
    public bool CanInstall => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19045)
        && RuntimeInformation.OSArchitecture == Architecture.X64;

    private static string? InstalledPath => new[]
    {
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama", "ollama.exe"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Ollama", "ollama.exe")
    }.FirstOrDefault(File.Exists);

    public bool IsInstalled => InstalledPath != null;

    public void Start()
    {
        var executable = InstalledPath ?? throw new FileNotFoundException("Ollama was not found in its standard installation folders. Start a custom installation from the Windows Start menu, then refresh.");
        var start = new ProcessStartInfo(executable)
        { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(executable)! };
        start.ArgumentList.Add("serve");
        start.Environment["OLLAMA_HOST"] = "127.0.0.1:11434";
        start.Environment["OLLAMA_NO_CLOUD"] = "1";
        using var process = Process.Start(start) ?? throw new IOException("Ollama could not be started.");
    }

    public void OpenInstaller(string path)
    {
        using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })
            ?? throw new IOException("The verified installer could not be opened.");
    }
}
