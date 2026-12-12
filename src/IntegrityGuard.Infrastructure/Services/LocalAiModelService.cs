using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class LocalAiModelService(HttpClient client, string selectionPath,
    Func<long?>? getModelFreeBytes = null) : ILocalAiModelService, IDisposable
{
    private static readonly Uri Endpoint = new("http://127.0.0.1:11434/");

    private static LocalAiModelOption Validate(string name) => LocalAiModelCatalog.Options.FirstOrDefault(x => x.Name == name)
        ?? throw new InvalidDataException("Choose a supported local model. Remote and cloud models are not supported.");

    public async Task<string> GetExecutionAsync(LocalAiModelSelection selection, CancellationToken cancellationToken)
    {
        Validate(selection.Name);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        try
        {
            using var response = await client.GetAsync(new Uri(Endpoint, "api/ps"), HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            await response.Content.LoadIntoBufferAsync(1024 * 1024, timeout.Token);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
            foreach (var row in json.RootElement.GetProperty("models").EnumerateArray())
                if (row.GetProperty("name").GetString() == selection.Name && row.GetProperty("digest").GetString() == selection.Digest
                    && row.TryGetProperty("size", out var size) && size.TryGetInt64(out var bytes) && bytes > 0
                    && row.TryGetProperty("size_vram", out var vram) && vram.TryGetInt64(out var gpu) && gpu >= 0)
                    return gpu == 0 ? "CPU" : gpu >= bytes ? "GPU" : "Mixed";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException or InvalidOperationException or KeyNotFoundException) { }
        return "Unknown";
    }

    public async Task<LocalAiModelCapabilities> GetCapabilitiesAsync(string model, CancellationToken cancellationToken)
    {
        Validate(model);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Endpoint, "api/show"))
            { Content = JsonContent.Create(new { model }) };
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            await response.Content.LoadIntoBufferAsync(2 * 1024 * 1024, timeout.Token);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
            return AiResponsePolicy.ReadCapabilities(json.RootElement);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return LocalAiModelCapabilities.Unknown; }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException)
        { return LocalAiModelCapabilities.Unknown; }
    }

    public async Task PullAsync(string model, IProgress<LocalAiModelProgress> progress, CancellationToken cancellationToken)
    {
        var option = Validate(model);
        var freeBytes = getModelFreeBytes != null ? getModelFreeBytes() : GetExpectedFreeBytes();
        if (freeBytes is { } free && free < option.ApproximateBytes * 2 + 1_000_000_000)
            throw new IOException("Not enough free space on the expected model drive. Free space or check Ollama's model storage configuration before downloading.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromHours(2));
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Endpoint, "api/pull"))
        { Content = JsonContent.Create(new { model, stream = true, insecure = false }) };
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.EnsureSuccessStatusCode(); // Production handler never follows redirects.
        await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var buffer = new char[4096];
        var line = new StringBuilder();
        var succeeded = false;
        long lastProgress = 0;
        string? lastStatus = null;
        var layerProgress = new Dictionary<string, long>(StringComparer.Ordinal);
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token);
        stall.CancelAfter(TimeSpan.FromMinutes(5));
        while (true)
        {
            using var idle = CancellationTokenSource.CreateLinkedTokenSource(stall.Token);
            idle.CancelAfter(TimeSpan.FromMinutes(2));
            int count;
            try
            {
                count = await reader.ReadAsync(buffer.AsMemory(), idle.Token);
            }
            catch (OperationCanceledException) when (idle.IsCancellationRequested && !timeout.IsCancellationRequested)
            {
                throw new IOException("The model download stopped making progress. Select Download model again to retry. Ollama may reuse downloaded layers.");
            }
            if (count == 0) break;
            for (var i = 0; i < count; i++)
            {
                if (buffer[i] != '\n')
                {
                    if (line.Length >= 16384) throw new InvalidDataException("Model download response is too large.");
                    line.Append(buffer[i]);
                    continue;
                }
                ConsumeLine();
            }
            if (succeeded) break;
        }
        if (line.Length > 0 && !succeeded) ConsumeLine();
        if (!succeeded) throw new InvalidDataException("Model download ended before Ollama confirmed success. Retry to resume.");
        await FindInstalledAsync(model, timeout.Token);
        progress.Report(new("Model download verified and installed. Select Use this model to save your choice.", 1, 1));

        void ConsumeLine()
        {
            var text = line.ToString().Trim();
            line.Clear();
            if (text.Length == 0) return;
            using var json = JsonDocument.Parse(text);
            var item = json.RootElement;
            if (item.TryGetProperty("error", out _))
                throw new InvalidDataException("Ollama reported a model download error. Check disk space and internet access, then retry.");
            var status = item.GetProperty("status").GetString() ?? "";
            var total = item.TryGetProperty("total", out var t) ? t.GetInt64() : 0;
            var completed = item.TryGetProperty("completed", out var c) ? c.GetInt64() : 0;
            if (total < 0 || completed < 0 || (total > 0 && completed > total))
                throw new InvalidDataException("Invalid model download progress.");
            var layer = item.TryGetProperty("digest", out var digest) ? digest.GetString() ?? status : status;
            if (total > 0 && (!layerProgress.TryGetValue(layer, out var previous) || completed > previous))
            {
                layerProgress[layer] = completed;
                stall.CancelAfter(TimeSpan.FromMinutes(5));
            }
            else if (total == 0 && status != lastStatus)
            {
                stall.CancelAfter(TimeSpan.FromMinutes(5));
            }
            var message = status switch
            {
                "success" => "Ollama confirmed the download. Checking installed model…",
                "verifying sha256 digest" => "Ollama is verifying model integrity…",
                "writing manifest" => "Saving model information…",
                "pulling manifest" => "Checking model information…",
                _ => total > 0 ? $"Downloading layer: {completed / 1_000_000d:0} / {total / 1_000_000d:0} MB" : "Preparing local model…"
            };
            if (status != lastStatus || Environment.TickCount64 - lastProgress >= 200)
            {
                progress.Report(new(message, completed, total));
                lastProgress = Environment.TickCount64;
                lastStatus = status;
            }
            if (status == "success") succeeded = true;
        }
    }

    public async Task RemoveAsync(string model, CancellationToken cancellationToken)
    {
        Validate(model);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        using var request = new HttpRequestMessage(HttpMethod.Delete, new Uri(Endpoint, "api/delete"))
        { Content = JsonContent.Create(new { model }) };
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.EnsureSuccessStatusCode();
        // Only clear this app's selection if it pointed at the explicitly removed model.
        var selection = await GetSelectionAsync(timeout.Token);
        if (selection?.Name == model && File.Exists(selectionPath)) File.Delete(selectionPath);
    }

    public async Task<LocalAiModelSelection> SelectAsync(string model, CancellationToken cancellationToken)
    {
        Validate(model);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        var selection = await FindInstalledAsync(model, timeout.Token);
        var directory = Path.GetDirectoryName(Path.GetFullPath(selectionPath))!;
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(selection), timeout.Token);
            File.Move(temporary, selectionPath, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
        return selection;
    }

    public async Task<LocalAiModelSelection?> GetSelectionAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(selectionPath)) return null;
        if (new FileInfo(selectionPath).Length > 4096) throw new InvalidDataException("Saved AI model preference is invalid.");
        var selection = JsonSerializer.Deserialize<LocalAiModelSelection>(await File.ReadAllTextAsync(selectionPath, cancellationToken));
        if (selection == null) throw new InvalidDataException("Saved AI model preference is invalid.");
        Validate(selection.Name);
        if (!Regex.IsMatch(selection.Digest ?? "", "^[a-fA-F0-9]{64}$")) throw new InvalidDataException("Saved model digest is invalid.");
        return selection;
    }

    private async Task<LocalAiModelSelection> FindInstalledAsync(string model, CancellationToken ct)
    {
        using var response = await client.GetAsync(new Uri(Endpoint, "api/tags"), HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await response.Content.LoadIntoBufferAsync(1024 * 1024, ct);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        foreach (var entry in json.RootElement.GetProperty("models").EnumerateArray())
        {
            if (entry.GetProperty("name").GetString() != model) continue;
            var digest = entry.GetProperty("digest").GetString() ?? "";
            if (!Regex.IsMatch(digest, "^[a-fA-F0-9]{64}$") || entry.GetProperty("size").GetInt64() <= 0)
                throw new InvalidDataException("The installed model could not be verified.");
            return new(model, digest);
        }
        throw new InvalidDataException("The model is not installed. Refresh the list or download it first.");
    }

    private static long? GetExpectedFreeBytes()
    {
        var configured = Environment.GetEnvironmentVariable("OLLAMA_MODELS");
        var path = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ollama", "models")
            : Environment.ExpandEnvironmentVariables(configured);
        if (!Path.IsPathFullyQualified(path)) return null;
        var drive = new DriveInfo(Path.GetPathRoot(path)!);
        return drive.AvailableFreeSpace;
    }

    public void Dispose() => client.Dispose();
}
