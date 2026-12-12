using System.Text.Json;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

public static class AiResponsePolicy
{
    public sealed record Decision(AiResponseMode Mode, string Reason);

    public static AiResponseMode Resolve(AiResponseMode requested, string question, AiFindingContext? finding)
        => Decide(requested, question, finding).Mode;

    public const int FastOutputTokenLimit = 512;
    public const int CodeRemediationOutputTokenLimit = 1400;
    public const int DefaultDeepOutputTokenLimit = 4096;
    public static IReadOnlyList<int> DeepOutputBudgets { get; } = Array.AsReadOnly(new[] { 512, 1024, 2048, 4096 });

    public static Decision Decide(AiResponseMode requested, string question, AiFindingContext? finding)
        => requested == AiResponseMode.Auto
            ? new(AiResponseMode.Fast, "Automatic uses Fast with thinking disabled. Select Deep Analysis manually for extended reasoning.")
            : new(requested, "Manual response-mode selection.");

    public static int OutputLimit(AiResponseMode mode, int deepBudget, bool hasChangeList = false, bool hasDiff = false, bool codeSuggestion = false)
    {
        if (mode == AiResponseMode.DeepAnalysis)
        {
            if (deepBudget is < 256 or > 4096)
                throw new InvalidDataException("Choose a Deep Analysis shared reasoning/output budget between 256 and 4096 tokens.");
            return deepBudget;
        }
        if (codeSuggestion && mode is AiResponseMode.Fast or AiResponseMode.Auto)
            return CodeRemediationOutputTokenLimit;
        return mode is AiResponseMode.Fast or AiResponseMode.Auto ? FastOutputTokenLimit : hasChangeList ? 1600 : hasDiff ? 1200 : 600;
    }

    public static bool ShowCpuNotice(AiResponseMode mode, string? confirmedBackend, bool dismissed)
        => mode == AiResponseMode.DeepAnalysis && confirmedBackend == "CPU" && !dismissed;

    public static LocalAiModelCapabilities ReadCapabilities(JsonElement metadata)
    {
        if (metadata.ValueKind != JsonValueKind.Object || !metadata.TryGetProperty("thinking", out var thinking)
            || thinking.ValueKind != JsonValueKind.Object || !thinking.TryGetProperty("values", out var values)
            || values.ValueKind != JsonValueKind.Array || values.GetArrayLength() == 0)
            return LocalAiModelCapabilities.Unknown;
        return new(values.EnumerateArray().Any(v => v.ValueKind == JsonValueKind.False),
            values.EnumerateArray().Any(v => v.ValueKind == JsonValueKind.True));
    }

    public static bool SelectThinking(JsonElement metadata, bool deep)
    {
        var capabilities = ReadCapabilities(metadata);
        // Thinking-on support does not imply thinking-off support. Some models put
        // deliberation in content even with think:false, so stream-channel checks alone are insufficient.
        if (deep ? capabilities.Deep == true : capabilities.CanRequestFast) return deep;
        throw new InvalidDataException(deep
            ? "Deep Analysis requires a selected model with verified thinking support. Choose a compatible installed model in Settings → Ask yAI. The finding was not sent; no faster model was substituted."
            : "The selected model does not expose verified boolean thinking controls. Fast requires think:false support. Choose a compatible installed model in Settings → Ask yAI, or explicitly select Deep Analysis for this request. Reviewed product help can still answer without a model. Fast will not be silently promoted to Deep Analysis; no model was changed automatically.");
    }
}
