namespace IntegrityGuard.Application.Interfaces;

public sealed record AiDocumentationSource(string Reference, string StableId, string Title, string Text)
{
    public string Label => $"[{Reference}] {Title}";
}
public sealed record AiAnswerUpdate(string Answer, bool IsComplete,
    IReadOnlyList<AiDocumentationSource>? Sources = null, string? Warning = null, string? ContextQuestion = null, bool IsDirectDocumentation = false,
    AiResponseMode? Mode = null, string? Stage = null, AiPerformanceMetrics? Metrics = null, string? DecisionReason = null, bool IsClarification = false, IReadOnlyList<string>? HelpTopicIds = null, bool IsEvidenceSummary = false, string? ImmediateGuidance = null, Guid? DiagnosticRequestId = null, long? ProgressReportedTimestamp = null, AiCodeProposalReview? CodeReview = null, string? ProposalRevisionQuestion = null, AiRepairAttempt? RevisionAttempt = null);

public sealed record AiCodeProposalReview(string OriginalExcerpt, string ProposedCode, IReadOnlyList<string> MissingItems, string CompletionQuestion)
{
    public IReadOnlyList<AiCodeValidationCheck> ValidationChecks { get; init; } = [];
    public AiCodeValidationState ValidationState => NeedsCompletion && !ValidationChecks.Any(check => check.Status == AiCodeCheckStatus.Failed)
        ? AiCodeValidationState.Proposed : AiCodeValidation.State(ValidationChecks);
    public string ValidationLabel => AiCodeValidation.Label(ValidationState);
    public bool NeedsCompletion => MissingItems.Count > 0;
    public string ValidationSummary { get; init; } = "Untested model proposal; response structure alone does not establish a correct or secure fix.";
}

public enum AiResponseMode { Auto, Fast, Balanced, DeepAnalysis }

/// <summary>Numeric request diagnostics only; contains no prompts, answers or reasoning.</summary>
public sealed record AiPerformanceMetrics(string Model, string Backend, double WallSeconds,
    double? FirstAnswerSeconds, double? LoadSeconds, double? PromptSeconds,
    long? PromptTokens, long? CachedPromptTokens, long? OutputTokens,
    double? GenerationSeconds, double? TokensPerSecond, double? ThinkingSeconds = null);
public sealed record AiConversationTurn(string Question, string Answer, string? Topic = null, IReadOnlyList<string>? HelpTopicIds = null);

public interface IProductKnowledgeService
{
    IReadOnlyList<AiDocumentationSource> Search(string question);
}

public interface ILocalAiAssistantService
{
    Task<AiAnswerUpdate> AskAsync(string question, IProgress<AiAnswerUpdate> progress, CancellationToken cancellationToken,
        IReadOnlyList<AiConversationTurn>? history = null, AiFindingContext? finding = null,
        AiResponseMode mode = AiResponseMode.Auto, int deepOutputTokenLimit = 4096);
}

public sealed record AiFindingField(string Name, string Value);
public sealed record AiRepairAttempt(string CandidateCode,string Feedback);
public sealed record AiFindingContext(IReadOnlyList<AiFindingField> Fields)
{
    // Explicit revision only; never substitute candidate code for the approved original.
    public AiRepairAttempt? RepairAttempt { get; init; }
    // Kept on the existing attachment contract so all consumers share one session lifecycle.
    public bool IsScan { get; init; }
    public bool HasOmittedEvidence => Fields.Any(f => f.Value.Contains("[Evidence shortened", StringComparison.Ordinal)
        || f.Value.Contains("[Excerpt shortened", StringComparison.Ordinal) || f.Value.Contains("[Additional code omitted", StringComparison.Ordinal));
    private static string Bound(string value, int limit)
    {
        if (value.Length <= limit) return value;
        var notice = $"\n[Evidence shortened: {value.Length} characters originally; remaining text omitted.]";
        return value[..Math.Max(0, limit - notice.Length)] + notice;
    }
    public static AiFindingContext CreateScan(IEnumerable<AiFindingField> fields)
    {
        var allowed = new HashSet<string>(StringComparer.Ordinal)
        { "Scan status", "Started at", "Completed at", "Trigger", "Changes", "Errors", "Folder name",
          "Change type", "Relative path", "Previous relative path", "Baseline hash", "Recorded current hash",
          "Baseline size", "Recorded current size", "Review status", "File changes", "Diff excerpt" };
        return new(Array.AsReadOnly(fields.Where(f => allowed.Contains(f.Name) && !string.IsNullOrWhiteSpace(f.Value))
            .DistinctBy(f => f.Name).Select(f => new AiFindingField(f.Name,
                Bound(f.Value, f.Name is "File changes" or "Diff excerpt" ? 6000 : 400))).ToArray())) { IsScan = true };
    }
    public AiFindingContext Sanitize()
    {
        var context=IsScan?CreateScan(Fields):Create(Fields);
        if(RepairAttempt==null || IsScan)return context;
        if(RepairAttempt.CandidateCode.Length>12000 || RepairAttempt.Feedback.Length>3000)
            throw new InvalidDataException("The revision context is too large. Review and reduce the supplied context; it was not silently shortened.");
        return context with {RepairAttempt=RepairAttempt};
    }

    public static AiFindingContext Create(IEnumerable<AiFindingField> fields)
    {
        var allowed = new HashSet<string>(StringComparer.Ordinal)
        { "Title", "Scanner", "Rule", "Severity", "CVE", "Package", "Installed version", "Fixed version", "Description",
          "Vulnerability type", "Fix guidance", "Scanner message", "Flagged lines", "Scanner suggested fix", "References", "Handling",
          "Recommendation", "Relative path", "Line", "Recorded at", "Last verification", "Automatic fix", "Code excerpt", "Scanner match", "Related code", "Project details", "Behavior to preserve" };
        return new(Array.AsReadOnly(fields.Where(f => allowed.Contains(f.Name) && !string.IsNullOrWhiteSpace(f.Value))
            .DistinctBy(f => f.Name).Select(f => new AiFindingField(f.Name,
                Bound(f.Value, f.Name is "Code excerpt" or "Related code" ? 3000
                    : f.Name is "Description" or "Recommendation" or "Scanner match" or "Project details" or "Behavior to preserve"
                        or "Fix guidance" or "Scanner message" or "Scanner suggested fix" or "References" or "Handling" ? 1200 : 240))).ToArray()));
    }
}
