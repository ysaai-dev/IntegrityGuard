using System.Runtime.InteropServices;
using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Read-only checks. Never starts a runtime or downloads/loads a model.</summary>
public sealed class LocalAiReadinessService : ILocalAiReadinessService, IDisposable
{
    private readonly HttpClient _client;
    private static readonly Uri Endpoint = new("http://127.0.0.1:11434/");

    // The production client disables proxies and redirects. The endpoint is fixed
    // to a numeric loopback address so readiness checks cannot contact the cloud.
    public LocalAiReadinessService(HttpClient client) => _client = client;
    public void Dispose() => _client.Dispose();

    public async Task<LocalAiRuntimeStatus> CheckRuntimeAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            using var version = await GetDocumentAsync("api/version", timeout.Token);
            var text = version.RootElement.GetProperty("version").GetString();
            if (string.IsNullOrWhiteSpace(text)) throw new JsonException();
            using var tags = await GetDocumentAsync("api/tags", timeout.Token);
            var entries = tags.RootElement.GetProperty("models");
            if (entries.ValueKind != JsonValueKind.Array || entries.GetArrayLength() > 500) throw new JsonException();
            var models = new List<LocalAiModel>();
            foreach (var entry in entries.EnumerateArray())
            {
                var name = entry.GetProperty("name").GetString();
                var size = entry.GetProperty("size").GetInt64();
                var digest = entry.GetProperty("digest").GetString();
                if (string.IsNullOrWhiteSpace(name) || name.Length > 256 || name.Any(char.IsControl)
                    || size < 0 || string.IsNullOrWhiteSpace(digest)) throw new JsonException();
                models.Add(new(name, size, digest));
            }
            return new(true, models.Count == 0 ? "Ollama is running. No models are installed." : "Ollama is running. Installed models are listed below.",
                text, models.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToArray());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        { return new(false, "The local runtime did not respond within five seconds. Check Ollama and retry.", null, []); }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or OverflowException)
        { return new(false, "The local service returned an unexpected response. Check that Ollama is running on port 11434.", null, []); }
        catch (HttpRequestException)
        { return new(false, "Ollama is unavailable. It may not be installed or running. Start Ollama, then refresh.", null, []); }
    }

    private async Task<JsonDocument> GetDocumentAsync(string path, CancellationToken ct)
    {
        using var response = await _client.GetAsync(new Uri(Endpoint, path), HttpCompletionOption.ResponseHeadersRead, ct);
        if ((int)response.StatusCode is >= 300 and < 400)
            throw new JsonException("Runtime redirects are not supported.");
        response.EnsureSuccessStatusCode();
        await response.Content.LoadIntoBufferAsync(1024 * 1024, ct);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
    }

    public LocalAiHardwareStatus CheckHardware()
    {
        long? total = null, available = null, disk = null;
        if (OperatingSystem.IsWindows())
        {
            var memory = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
            if (GlobalMemoryStatusEx(ref memory))
            { total = (long)memory.TotalPhysical; available = (long)memory.AvailablePhysical; }
        }
        try
        {
            var root = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            if (!string.IsNullOrEmpty(root)) disk = new DriveInfo(root).AvailableFreeSpace;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { }
        return new(Environment.ProcessorCount, RuntimeInformation.OSArchitecture.ToString(), total, available, disk);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length, MemoryLoad;
        public ulong TotalPhysical, AvailablePhysical, TotalPageFile, AvailablePageFile,
            TotalVirtual, AvailableVirtual, AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
}
