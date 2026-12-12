using System.Net.Http.Json;
using System.Text.Json;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Durable per-user activation outbox. No machine identifiers or IP addresses are collected.</summary>
public sealed class LicenseActivationReporter(HttpClient client, string statePath, Uri endpoint,
    Func<string, Guid, CancellationToken, Task<bool>>? onReported = null,
    Func<string, string, CancellationToken, Task<bool>>? onDeferred = null)
{
    private readonly object _gate = new();
    private readonly SemaphoreSlim _sendGate = new(1, 1);
    private readonly SemaphoreSlim _wake = new(0, 1);
    private readonly Dictionary<Guid, string> _lastFailure = [];

    public Task<bool> WaitForWorkAsync(CancellationToken ct) => _wake.WaitAsync(TimeSpan.FromMinutes(5), ct);

    public void Queue(string licenseId, string licenseKey, string appVersion)
    {
        lock (_gate)
        {
            var state = Read();
            if (state.Acknowledged.Contains(licenseId) || state.Pending.Any(x => x.LicenseId == licenseId)) return;
            state.Pending.Add(new PendingActivation(licenseId, Guid.NewGuid(), state.InstallationId, licenseKey, appVersion));
            Save(state);
            if (_wake.CurrentCount == 0) _wake.Release();
        }
    }

    public async Task SendPendingAsync(CancellationToken ct)
    {
        if (endpoint.Scheme != Uri.UriSchemeHttps) return;
        await _sendGate.WaitAsync(ct);
        try
        {
            List<PendingActivation> pending;
            lock (_gate) pending = Read().Pending.ToList();
            foreach (var item in pending)
            {
                try
                {
                    using var response = await client.PostAsJsonAsync(endpoint, new
                    {
                        item.EventId, item.InstallationId, item.LicenseKey, item.AppVersion
                    }, ct);
                    if (!response.IsSuccessStatusCode)
                    {
                        await RecordDeferredAsync(item, $"HTTP {(int)response.StatusCode}", ct);
                        continue;
                    }
                    if (onReported != null && !await onReported(item.LicenseId, item.EventId, ct))
                    {
                        await RecordDeferredAsync(item, "Portal accepted; local acknowledgement could not be saved", ct);
                        continue;
                    }
                    lock (_gate)
                    {
                        var state = Read();
                        state.Pending.RemoveAll(x => x.EventId == item.EventId);
                        state.Acknowledged.Add(item.LicenseId);
                        Save(state);
                        _lastFailure.Remove(item.EventId);
                    }
                }
                catch (Exception ex) when (ex is HttpRequestException or IOException
                    || ex is OperationCanceledException && !ct.IsCancellationRequested)
                {
                    await RecordDeferredAsync(item, ex is OperationCanceledException ? "Request timeout" : ex.GetType().Name, ct);
                }
            }
        }
        finally { _sendGate.Release(); }
    }

    private async Task RecordDeferredAsync(PendingActivation item, string reason, CancellationToken ct)
    {
        // Log the first failure and changes in failure reason once per app session.
        // Never pass the license key, response body, or exception message to audit.
        if (onDeferred == null || (_lastFailure.TryGetValue(item.EventId, out var previous) && previous == reason)) return;
        if (await onDeferred(item.LicenseId, reason, ct)) _lastFailure[item.EventId] = reason;
    }

    private Outbox Read() => File.Exists(statePath)
        ? JsonSerializer.Deserialize<Outbox>(File.ReadAllText(statePath)) ?? throw new InvalidDataException("Activation outbox is invalid.")
        : new Outbox();

    private void Save(Outbox state)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(statePath)!);
        var temporary = statePath + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(state));
            File.Move(temporary, statePath, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public sealed class Outbox
    {
        public Guid InstallationId { get; set; } = Guid.NewGuid();
        public HashSet<string> Acknowledged { get; set; } = [];
        public List<PendingActivation> Pending { get; set; } = [];
    }
    public sealed record PendingActivation(string LicenseId, Guid EventId, Guid InstallationId, string LicenseKey, string AppVersion);
}
