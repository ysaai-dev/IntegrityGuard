using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Allowlisted numeric diagnostics only. Never contains source, questions, answers or reasoning.</summary>
public sealed class AiRequestDiagnostics
{
    public Guid RequestId { get; } = Guid.NewGuid();
    public string Outcome { get; internal set; } = "Preparing";
    public string? FailureKind { get; internal set; }
    public string? Model { get; internal set; }
    public bool? Think { get; internal set; }
    public int? ContextTokens { get; internal set; }
    public int? OutputTokenLimit { get; internal set; }
    public long? RequestBytes { get; internal set; }
    public long? PromptUtf8Bytes { get; internal set; }
    public long? EstimatedPromptTokens { get; internal set; }
    public string EstimateMethod => "ceil(message UTF-8 bytes / 4); heuristic, excludes template; not a context safety guarantee";
    public double? ConstructionMs { get; internal set; }
    public double? PreparationMs { get; internal set; }
    public double? RequestInspectionMs { get; internal set; }
    public bool RequestWasSent { get; internal set; }
    public int? HttpStatus { get; internal set; }
    public double? HttpHeadersMs { get; internal set; }
    public double? FirstStreamEventMs { get; internal set; }
    public double? FirstThinkingMs { get; internal set; }
    public double? FirstContentMs { get; internal set; }
    public double? FirstFinalAnswerMs { get; internal set; }
    public double? FirstUiDraftMs { get; internal set; }
    public double? StreamDoneMs { get; internal set; }
    public double? ThinkingSpanMs { get; internal set; }
    public double TotalMs { get; internal set; }
    public long Events { get; internal set; }
    public long ThinkingChunks { get; internal set; }
    public long ThinkingCharacters { get; internal set; }
    public long ContentChunks { get; internal set; }
    public long ContentCharacters { get; internal set; }
    public long? ThinkingTokens { get; internal set; }
    public string? DoneReason { get; internal set; }
    public double? LoadMs { get; internal set; }
    public double? PromptEvalMs { get; internal set; }
    public double? EvalMs { get; internal set; }
    public long? PromptTokens { get; internal set; }
    public long? CachedPromptTokens { get; internal set; }
    public long? EvalTokens { get; internal set; }
    public double? GenerationTokensPerSecond { get; internal set; }
    public bool CallerCancellationRequested { get; internal set; }
    public bool CancellationObserved { get; internal set; }
}

/// <summary>Observes existing boundaries without changing routing, budgets, retry or timeout policy.</summary>
public sealed class AiRequestTrace(ILogger? logger = null, Action<AiRequestDiagnostics>? observer = null,
    CancellationToken callerToken = default) : IDisposable
{
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly AiRequestDiagnostics data = new();
    private readonly StringBuilder content = new(); // transient in-memory text only, never emitted
    private double constructionStart;
    private double? sentAt;
    private bool disposed;
    public void BeginConstruction() => constructionStart = clock.Elapsed.TotalMilliseconds;
    public async Task RequestReadyAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var start = clock.Elapsed.TotalMilliseconds;
        var bytes = await request.Content!.ReadAsByteArrayAsync(ct);
        using var json = JsonDocument.Parse(bytes);
        var body = json.RootElement;
        data.Model = body.GetProperty("model").GetString();
        data.Think = body.GetProperty("think").GetBoolean();
        data.ContextTokens = body.GetProperty("options").GetProperty("num_ctx").GetInt32();
        data.OutputTokenLimit = body.GetProperty("options").GetProperty("num_predict").GetInt32();
        data.RequestBytes = bytes.LongLength;
        data.PromptUtf8Bytes = body.GetProperty("messages").EnumerateArray()
            .Sum(m => (long)Encoding.UTF8.GetByteCount(m.GetProperty("content").GetString() ?? ""));
        data.EstimatedPromptTokens = (data.PromptUtf8Bytes + 3) / 4;
        data.RequestInspectionMs = clock.Elapsed.TotalMilliseconds - start;
        data.ConstructionMs = clock.Elapsed.TotalMilliseconds - constructionStart;
        data.PreparationMs = clock.Elapsed.TotalMilliseconds;
    }
    internal void Selected(string model, bool think) { data.Model = model; data.Think = think; }
    public void Sending() { data.RequestWasSent = true; sentAt = clock.Elapsed.TotalMilliseconds; }
    private double SinceSend => clock.Elapsed.TotalMilliseconds - (sentAt ?? 0);
    public void Headers(HttpStatusCode status) { data.HttpHeadersMs = SinceSend; data.HttpStatus = (int)status; }
    public void Event(JsonElement root)
    {
        var now = SinceSend;
        data.FirstStreamEventMs ??= now;
        data.Events++;
        if (root.TryGetProperty("message", out var message))
        {
            if (message.TryGetProperty("thinking", out var thinking) && thinking.ValueKind == JsonValueKind.String
                && thinking.GetString() is { Length: > 0 } thought)
            {
                data.FirstThinkingMs ??= now;
                data.ThinkingChunks++;
                data.ThinkingCharacters += thought.Length;
                data.ThinkingSpanMs = now - data.FirstThinkingMs;
            }
            if (message.TryGetProperty("content", out var chunk) && chunk.ValueKind == JsonValueKind.String
                && chunk.GetString() is { Length: > 0 } text)
            {
                data.FirstContentMs ??= now;
                data.ContentChunks++;
                data.ContentCharacters += text.Length;
                if (content.Length + text.Length <= 72000)
                {
                    content.Append(text);
                    if (data.FirstFinalAnswerMs == null && AiStreamingAnswer.Preview(content.ToString(), 12000).Length > 0)
                        data.FirstFinalAnswerMs = now;
                }
            }
        }
        if (root.TryGetProperty("done", out var done) && done.ValueKind == JsonValueKind.True)
        {
            data.StreamDoneMs = now;
            var reason = root.TryGetProperty("done_reason", out var dr) ? dr.GetString() : null;
            data.DoneReason = reason is "stop" or "length" ? reason : "other";
            data.LoadMs = Number("load_duration") / 1e6;
            data.PromptEvalMs = Number("prompt_eval_duration") / 1e6;
            data.EvalMs = Number("eval_duration") / 1e6;
            data.PromptTokens = Number("prompt_eval_count");
            data.CachedPromptTokens = Number("prompt_eval_cached_count");
            data.EvalTokens = Number("eval_count");
            data.ThinkingTokens = Number("thinking_eval_count");
            if (data.EvalMs > 0 && data.EvalTokens is long tokens)
                data.GenerationTokensPerSecond = tokens * 1000d / data.EvalMs;
        }
        long? Number(string name) => root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number
            && v.TryGetInt64(out var n) && n >= 0 ? n : null;
    }
    public Guid RequestId => data.RequestId;
    public long? UiDraft()
    {
        if (data.FirstUiDraftMs != null) return null;
        data.FirstUiDraftMs = SinceSend;
        return Stopwatch.GetTimestamp();
    }
    public void Complete() => data.Outcome = "Completed";
    public void Failed(Exception ex)
    {
        data.FailureKind = ex.GetType().Name; // exception messages can contain confidential data
        data.CancellationObserved = ex is OperationCanceledException;
        data.Outcome = callerToken.IsCancellationRequested ? "CancelledByCaller"
            : ex is OperationCanceledException ? "TimeoutOrTransportCancellation" : "Failed";
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        data.TotalMs = clock.Elapsed.TotalMilliseconds;
        data.CallerCancellationRequested = callerToken.IsCancellationRequested;
        if (sentAt == null && data.Outcome == "Preparing") data.Outcome = "NoInference";
        content.Clear();
        try { logger?.LogInformation("Ask yAI diagnostic {Diagnostic}", JsonSerializer.Serialize(data)); } catch { /* Diagnostics cannot break inference. */ }
        try { observer?.Invoke(data); } catch { /* External diagnostic sinks are not part of inference. */ }
    }
}
