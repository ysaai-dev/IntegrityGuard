using System.Text.Json;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Options;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class SecurityUserSettingsStore(IOptions<IntegrityGuardOptions> options) : ISecurityUserSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly object _lock = new();

    public string? GetDependencyCheckNvdApiKey()
    {
        lock (_lock)
        {
            return ReadDocument()?.DependencyCheckNvdApiKey;
        }
    }

    public bool? GetEnableDependencyCheckScanner()
    {
        lock (_lock)
        {
            return ReadDocument()?.EnableDependencyCheckScanner;
        }
    }

    public Task SaveDependencyCheckNvdApiKeyAsync(string? apiKey, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var doc = ReadDocument() ?? new SecurityUserSettingsDocument();
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                doc.DependencyCheckNvdApiKey = null;
            }
            else
            {
                doc.DependencyCheckNvdApiKey = apiKey.Trim();
            }

            WriteDocumentOrDeleteIfEmpty(doc);
        }

        return Task.CompletedTask;
    }

    public Task SaveEnableDependencyCheckScannerAsync(bool enabled, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var doc = ReadDocument() ?? new SecurityUserSettingsDocument();
            doc.EnableDependencyCheckScanner = enabled;
            WriteDocumentOrDeleteIfEmpty(doc);
        }

        return Task.CompletedTask;
    }

    private string SettingsPath =>
        Path.Combine(options.Value.DataDirectory, "Config", "security-user.json");

    private SecurityUserSettingsDocument? ReadDocument()
    {
        var path = SettingsPath;
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<SecurityUserSettingsDocument>(File.ReadAllText(path));
        }
        catch
        {
            return null;
        }
    }

    private void WriteDocumentOrDeleteIfEmpty(SecurityUserSettingsDocument doc)
    {
        var path = SettingsPath;
        if (IsDocumentEmpty(doc))
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            return;
        }

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(doc, JsonOptions);
        File.WriteAllText(path, json);
    }

    private static bool IsDocumentEmpty(SecurityUserSettingsDocument doc) =>
        string.IsNullOrWhiteSpace(doc.DependencyCheckNvdApiKey)
        && doc.EnableDependencyCheckScanner is null;

    private sealed class SecurityUserSettingsDocument
    {
        public string? DependencyCheckNvdApiKey { get; set; }

        public bool? EnableDependencyCheckScanner { get; set; }
    }
}
