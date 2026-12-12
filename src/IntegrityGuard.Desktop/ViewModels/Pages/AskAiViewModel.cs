using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.Views;
using IntegrityGuard.Infrastructure.Services;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class AskAiViewModel(ILocalAiAssistantService assistant, ILocalAiModelService models,
    INavigationService navigation, ILogger<AskAiViewModel>? logger = null, AiConfiguredRescanService? configuredRescans = null, AiProposalApplyService? proposalApplier = null, IFindingVerificationService? findingVerification = null, ILocalAiReadinessService? readiness = null) : ViewModelBase
{
    public IReadOnlyList<string> ResponseModes { get; } = ["Automatic", "Fast", "Deep Analysis"];
    public IReadOnlyList<int> DeepOutputBudgets => AiResponsePolicy.DeepOutputBudgets;
    [ObservableProperty] private int _deepOutputTokenLimit = AiResponsePolicy.DefaultDeepOutputTokenLimit;
    [ObservableProperty] private string _modeDecisionReason = "Automatic uses Fast with thinking disabled; Deep Analysis is manual.";
    [ObservableProperty] private string _selectedResponseMode = "Automatic";
    [ObservableProperty] private string _executionModeLabel = "Automatic · Fast / thinking off";
    [ObservableProperty] private string _performanceSummary = "";
    private string _confirmedBackend = "Unknown";
    private string? _cpuSelectionKey;
    private bool _cpuNoticeDismissed, _executionCheckedThisRequest;
    private int _executionCheckVersion;
    private string? _proposeReadinessMessage;
    public bool IsDeepAnalysisSelected => RequestedMode == AiResponseMode.DeepAnalysis;
    public string ContextModelLabel => HasGuidedRepair && !IsDeepAnalysisSelected ? "Reviewed first · Fast model if needed" : ModelLabel;
    partial void OnModelLabelChanged(string value) => OnPropertyChanged(nameof(ContextModelLabel));
    public bool ShowCpuAdvisory => AiResponsePolicy.ShowCpuNotice(RequestedMode, _confirmedBackend, _cpuNoticeDismissed);
    public bool HasLimitedEvidence => FindingContext?.HasOmittedEvidence == true;
    public string ResponseModeHint => HasGuidedRepair
        ? "Automatic and Fast explain findings with reviewed guidance. Propose uses a reviewed pattern when one matches; otherwise one Fast local-model request (thinking off). Deep Analysis is for optional explanation only — it does not replace Propose."
        : IsDeepAnalysisSelected
        ? "Deep Analysis uses a shared reasoning/output budget and may finish without an answer. Cancel, select Fast, then press Ask for a manual alternative; nothing restarts automatically."
        : "Automatic and Fast use reviewed answers when available. When a model is needed, Fast skips extended reasoning. Choose Deep Analysis for more detailed explanations. Code proposals that need a model use Fast.";
    public string ProposeReadinessHint => _proposeReadinessMessage ?? "";
    public bool ShowProposeReadinessHint => HasGuidedRepair && !string.IsNullOrWhiteSpace(_proposeReadinessMessage);
    partial void OnSelectedResponseModeChanged(string value)
    {
        OnPropertyChanged(nameof(ResponseModeHint)); OnPropertyChanged(nameof(IsDeepAnalysisSelected)); OnPropertyChanged(nameof(ShowCpuAdvisory)); OnPropertyChanged(nameof(ContextModelLabel));
        if (IsDeepAnalysisSelected) _ = RefreshExecutionAsync();
    }
    [RelayCommand]
    private void DismissCpuAdvisory() { _cpuNoticeDismissed = true; OnPropertyChanged(nameof(ShowCpuAdvisory)); }
    private async Task RefreshExecutionAsync()
    {
        var version = ++_executionCheckVersion;
        try
        {
            var selection = await models.GetSelectionAsync(default);
            var backend = selection == null ? "Unknown" : await models.GetExecutionAsync(selection, default);
            if (version != _executionCheckVersion) return;
            var key = selection == null ? null : selection.Name + "|" + selection.Digest;
            if (key != _cpuSelectionKey) { _cpuSelectionKey = key; _cpuNoticeDismissed = false; }
            _confirmedBackend = backend;
        }
        catch { if (version == _executionCheckVersion) _confirmedBackend = "Unknown"; }
        OnPropertyChanged(nameof(ShowCpuAdvisory));
    }

    private AiResponseMode RequestedMode => SelectedResponseMode switch
    { "Fast" => AiResponseMode.Fast, "Balanced" => AiResponseMode.Balanced, "Deep Analysis" => AiResponseMode.DeepAnalysis, _ => AiResponseMode.Auto };

    [ObservableProperty] private AiCodeProposalReview? _codeReview;
    [ObservableProperty] private string? _proposalRevisionQuestion;
    public bool HasCodeActions => CodeReview != null || !string.IsNullOrWhiteSpace(ProposalRevisionQuestion);
    public bool HasCodeReview => CodeReview != null;
    partial void OnProposalRevisionQuestionChanged(string? value)
    {
        OnPropertyChanged(nameof(HasCodeActions)); OnPropertyChanged(nameof(CodeReviewSummary)); NotifyRepairWorkflow();
        CompleteCodeFixCommand.NotifyCanExecuteChanged();
    }
    public bool NeedsCodeCompletion => CodeReview?.NeedsCompletion == true;
    public string CodeReviewSummary => CodeReview == null ? (HasCodeActions ? "Proposal needs revision. Use Revise this fix to send the recorded reason in one manual request. No retry runs automatically." : "") : CodeReview.NeedsCompletion
        ? "Missing pieces: " + string.Join("; ", CodeReview.MissingItems) + ". These are presence checks, not proof of correctness."
        : AiValidationPresentation.Outcome(CodeReview.ValidationChecks);
    partial void OnCodeReviewChanged(AiCodeProposalReview? value)
    {
        OnPropertyChanged(nameof(HasCodeReview)); OnPropertyChanged(nameof(HasCodeActions)); OnPropertyChanged(nameof(NeedsCodeCompletion));
        OnPropertyChanged(nameof(CodeReviewSummary)); NotifyRepairWorkflow();
        CompleteCodeFixCommand.NotifyCanExecuteChanged(); ReviewCodeFixCommand.NotifyCanExecuteChanged(); ReviewValidationResultsCommand.NotifyCanExecuteChanged(); ValidateProjectCommand.NotifyCanExecuteChanged();
    }
    private bool CanCompleteCodeFix() => !IsBusy && !IsContextLoading && HasCodeActions;
    private bool CanReviewCodeFix() => !IsBusy && !IsContextLoading && !string.IsNullOrWhiteSpace(CodeReview?.ProposedCode);
    [RelayCommand(CanExecute = nameof(CanCompleteCodeFix))]
    private async Task CompleteCodeFixAsync()
    {
        if (!CanCompleteCodeFix()) return;
        Question = ProposalRevisionQuestion ?? CodeReview!.CompletionQuestion;
        await AskCommand.ExecuteAsync(null);
    }
    [RelayCommand(CanExecute = nameof(CanReviewCodeFix))]
    private async Task ReviewCodeFixAsync()
    {
        if (!CanReviewCodeFix() || !await CheckContextFreshnessAsync()) return;
        var dialog = new AiCodeReviewDialog(CodeReview!, FindingContext?.HasOmittedEvidence == true,UseAdvancedValidation);
        DialogOwnerHelper.ApplyOwner(dialog,
            System.Windows.Application.Current.Windows.OfType<AskAiWindow>().FirstOrDefault(x => x.IsActive));
        dialog.ShowDialog();
        if(dialog.ContinueToChecks && CodeReview!=null)
        { _reviewedCode=CodeReview.ProposedCode;_reviewedOriginal=CodeReview.OriginalExcerpt;NotifyRepairWorkflow(); }
    }

    private string? _immediateGuidance;
    private int _contextVersion;
    private bool _scanContext;
    public ObservableCollection<AiContextChoice> ContextChoices { get; } = [];
    [ObservableProperty] private bool _isContextLoading;
    public bool HasContextChoices => ContextChoices.Count > 0;
    public bool CanEditContext => !IsBusy && !IsContextLoading;
    partial void OnIsContextLoadingChanged(bool value)
    { NotifyRepairWorkflow(); AskCommand.NotifyCanExecuteChanged(); CompleteCodeFixCommand.NotifyCanExecuteChanged(); RefreshCodeContextCommand.NotifyCanExecuteChanged(); ReviewCodeFixCommand.NotifyCanExecuteChanged(); ReviewValidationResultsCommand.NotifyCanExecuteChanged(); ValidateProjectCommand.NotifyCanExecuteChanged(); OnPropertyChanged(nameof(CanEditContext)); }
    private void UpdateIncludedContext()
    {
        _conversation.Clear(); CodeReview = null; ProposalRevisionQuestion = null; Answer = ""; Sources.Clear(); PerformanceSummary = "";
        ExecutionModeLabel = $"{SelectedResponseMode} · Automatic uses Fast; select Deep Analysis manually";
        Status = "Included context updated. Previous answers and conversation cleared; press Ask when ready.";
        var fields = ContextChoices.Where(c => c.Include).Select(c => new AiFindingField(c.Name, c.Value));
        FindingContext = _scanContext ? AiFindingContext.CreateScan(fields) : AiFindingContext.Create(fields);
        OnPropertyChanged(nameof(ConversationLabel));
        OnPropertyChanged(nameof(HasContextChoices));
    }
    public async Task PrepareContextAsync(AiFindingContext context, string? root = null, string? path = null, int? line = null, Func<Task<string>>? scanDiff = null,Guid? findingId=null,Func<Task>? refreshFindings=null)
    {
        AttachFinding(context);_repairFindingId=findingId;_refreshFindingList=refreshFindings;
        var version = _contextVersion;
        _snapshotRoot=root;_snapshotPath=path;_snapshotLine=line;_snapshotFingerprint=null;ContextFreshnessMessage="";
        OnPropertyChanged(nameof(HasRefreshableContext));RefreshCodeContextCommand.NotifyCanExecuteChanged();
        if (scanDiff == null && (context.IsScan || root == null || path == null)) return;
        IsContextLoading = true;
        Status = "Preparing limited file content for review…";
        try
        {
            FindingCodeExcerpt.Snapshot? snapshot=null;
            var excerpt = scanDiff != null ? await scanDiff() : (snapshot=await Task.Run(() => FindingCodeExcerpt.ReadSnapshot(root!, path!, line))).Excerpt;
            if (version != _contextVersion) return;
            _snapshotFingerprint=snapshot?.Fingerprint;
            ContextChoices.Add(new AiContextChoice(scanDiff != null ? "Diff excerpt" : "Code excerpt", excerpt, true, UpdateIncludedContext));
            UpdateIncludedContext();
            Status = "Context ready, including a file excerpt. Review or exclude sensitive details below, then Ask. Nothing has been sent.";
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidOperationException or KeyNotFoundException)
        {
            if (version == _contextVersion)
            {
                var local = root != null && path != null ? ConfigSecretValues.TryRepair(root, path) : null;
                _snapshotFingerprint = local?.Fingerprint ?? _snapshotFingerprint;
                Status = local != null
                    ? "This file was not attached because it may contain credentials. Ask for a fix to clear those values on this computer; they are not sent to the model."
                    : "File excerpt unavailable. Recorded details are ready; review included context, then Ask.";
            }
        }
        finally { if (version == _contextVersion) IsContextLoading = false; }
    }

    private readonly AiConversationSession _conversation = new();
    [ObservableProperty] private AiFindingContext? _findingContext;
    public bool HasFindingContext => HasContextChoices;
    public bool HasAutomaticFix => AiFindingPrompt.HasAutomaticFix(FindingContext);
    public string FindingContextLabel => HasFindingContext ? $"Included context · {(_scanContext ? "scan/change" : "finding")} · {FindingContext?.Fields.Count ?? 0} fields"
        + (FindingContext?.Fields.Any(f => f.Name == "Code excerpt") == true ? " · code included" : "") + " · suggestions only" : "";
    public string FindingContextPreview => FindingContext == null ? "" : string.Join("\n\n", FindingContext.Fields.Select(f => $"{f.Name}: {f.Value}"));
    partial void OnFindingContextChanged(AiFindingContext? value)
    {
        _guidedValidationProfilePath = null;
        _detectedValidationProfile = null;
        ResetRepairGuide();
        OnPropertyChanged(nameof(ValidationWorkflowHint));
        OnPropertyChanged(nameof(HasFindingContext));
        OnPropertyChanged(nameof(HasAutomaticFix));
        OnPropertyChanged(nameof(FindingContextLabel));
        OnPropertyChanged(nameof(FindingContextPreview));
        OnPropertyChanged(nameof(ResponseModeHint));
        OnPropertyChanged(nameof(HasLimitedEvidence));
        OnPropertyChanged(nameof(ContextModelLabel));
        OnPropertyChanged(nameof(RecordedDependencyFix));
        OnPropertyChanged(nameof(HasRecordedDependencyFix));
    }
    public void AttachFinding(AiFindingContext context)
    {
        if (IsBusy) return;
        Clear();
        _scanContext = context.IsScan;
        foreach (var field in context.Sanitize().Fields)
            ContextChoices.Add(new AiContextChoice(field.Name, field.Value,
                field.Name is not ("Relative path" or "Previous relative path" or "Folder name"), UpdateIncludedContext));
        UpdateIncludedContext();
        Question = context.IsScan ? (context.Fields.Any(f => f.Name == "File changes")
            ? "Summarize this scan and each included file change in plain English, then suggest what I should review. Distinguish recorded metadata from actual code changes."
            : AiSelectedChangePolicy.DefaultQuestion) : "Explain this finding in plain English and recommend an approach. State important assumptions or missing context. Do not generate replacement code.";
        if (!context.IsScan && AiRepairGuidance.NeedsBehaviorContract(ContextChoices.Select(c => new AiFindingField(c.Name, c.Value))))
        {
            _repairNeedsContext = true;
            Status = "Context ready. This finding needs Add repair context → Behavior to preserve (JSON contract) before Propose. Nothing has been sent.";
            NotifyRepairWorkflow();
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (CanEditContext && FindingContext is { IsScan: false }
                    && AiRepairGuidance.NeedsBehaviorContract(ContextChoices.Select(c => new AiFindingField(c.Name, c.Value))))
                    AddRepairContext();
            }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }
        else
            Status = context.IsScan
                ? "Context ready. Review or exclude details below, then Ask. Nothing has been sent."
                : "Context ready. Use Propose a fix in the panel below, or Ask to explain first. Nothing has been sent.";
        _ = RefreshProposeReadinessAsync();
    }
    public string ConversationLabel => _conversation.Count == 0 ? "New conversation · kept in memory only" : $"{_conversation.Count} recent exchange(s) in context · memory only";
    public void ResetConversation() { _repairFindingId=null;_refreshFindingList=null;_snapshotRoot=null;_snapshotPath=null;_snapshotFingerprint=null;ContextFreshnessMessage="";OnPropertyChanged(nameof(HasRefreshableContext));RefreshCodeContextCommand.NotifyCanExecuteChanged(); CodeReview = null; ProposalRevisionQuestion = null; _contextVersion++; IsContextLoading = false; ContextChoices.Clear(); OnPropertyChanged(nameof(HasContextChoices)); _conversation.Clear(); FindingContext = null; OnPropertyChanged(nameof(ConversationLabel)); }
    public ObservableCollection<AiDocumentationSource> Sources { get; } = [];
    public string DocumentationVersion => $"Product documentation bundled with IntegrityGuard {AppVersionInfo.DisplayVersion}";
    [ObservableProperty] private string _question = string.Empty;
    [ObservableProperty] private string _answer = string.Empty;
    public string AnswerFontFamily => Answer.Contains("```", StringComparison.Ordinal) ? "Consolas" : "Segoe UI";
    public string AnswerHeading => IsBusy && _immediateGuidance != null ? "Reference facts — model answer pending"
        : IsBusy && Answer.Length > 0 ? "Draft answer — not yet validated" : "Answer";
    public bool IsWaitingForAnswer => IsBusy && Answer.Length == 0;
    public bool HasAnswer => !string.IsNullOrWhiteSpace(Answer);
    [ObservableProperty] private int _elapsedSeconds;
    public bool HasElapsedTime => IsBusy || ElapsedSeconds > 0;
    public string WaitingElapsed => $"{ElapsedSeconds}s elapsed";
    partial void OnElapsedSecondsChanged(int value) { OnPropertyChanged(nameof(WaitingElapsed)); OnPropertyChanged(nameof(HasElapsedTime)); }
    partial void OnAnswerChanged(string value)
    { OnPropertyChanged(nameof(AnswerFontFamily)); OnPropertyChanged(nameof(AnswerHeading)); OnPropertyChanged(nameof(IsWaitingForAnswer)); OnPropertyChanged(nameof(HasAnswer)); NotifyAdvice(); }
    [ObservableProperty] private string _status = "Ask a product-help question to get started.";
    [ObservableProperty] private string _modelLabel = "Checking model selection…";
    [ObservableProperty] private bool _isBusy;

    partial void OnQuestionChanged(string value) => AskCommand.NotifyCanExecuteChanged();
    partial void OnIsBusyChanged(bool value)
    { NotifyRepairWorkflow(); CompleteCodeFixCommand.NotifyCanExecuteChanged(); ReviewCodeFixCommand.NotifyCanExecuteChanged(); ReviewValidationResultsCommand.NotifyCanExecuteChanged(); ValidateProjectCommand.NotifyCanExecuteChanged(); OnPropertyChanged(nameof(CanEditContext)); RefreshCodeContextCommand.NotifyCanExecuteChanged(); AskCommand.NotifyCanExecuteChanged(); ClearCommand.NotifyCanExecuteChanged(); OpenSettingsCommand.NotifyCanExecuteChanged(); OnPropertyChanged(nameof(AnswerHeading)); OnPropertyChanged(nameof(IsWaitingForAnswer)); OnPropertyChanged(nameof(HasElapsedTime)); }
    private bool CanAsk() => !IsBusy && !IsContextLoading && !string.IsNullOrWhiteSpace(Question) && Question.Length <= 2000;
    private bool CanClear() => !IsBusy;

    public async Task LoadAsync()
    {
        try
        {
            var selection = await models.GetSelectionAsync(default);
            ModelLabel = selection == null ? "Reviewed help is available. To use a local model, open Settings → Ask yAI → System & models."
                : $"Local model: {selection.Name}";
        }
        catch (Exception) { ModelLabel = "Could not read the model selection. Check Settings → Ask yAI."; }
        await RefreshExecutionAsync();
        await RefreshProposeReadinessAsync();
    }

    private async Task RefreshProposeReadinessAsync()
    {
        try
        {
            var selection = await models.GetSelectionAsync(default);
            if (selection == null)
            {
                _proposeReadinessMessage = "Reviewed replacements are available where supported. Other eligible proposals need a model. Select one in Settings → Ask yAI → System & models.";
                NotifyProposeReadiness();
                return;
            }
            if (readiness == null)
            {
                _proposeReadinessMessage = null;
                NotifyProposeReadiness();
                return;
            }
            var runtime = await readiness.CheckRuntimeAsync(default);
            _proposeReadinessMessage = !runtime.IsAvailable
                ? "Reviewed replacements are available where supported. For a model proposal, start Ollama in Settings → Ask yAI and try again."
                : runtime.Models.All(m => m.Name != selection.Name || m.Digest != selection.Digest)
                    ? "The selected model is missing or changed. Open Settings → Ask yAI, choose Use this model, then try Propose again."
                    : null;
        }
        catch
        {
            _proposeReadinessMessage = "Reviewed replacements are available where supported. For a model proposal, check Ollama in Settings → Ask yAI.";
        }
        NotifyProposeReadiness();
    }

    private void NotifyProposeReadiness()
    {
        OnPropertyChanged(nameof(ProposeReadinessHint));
        OnPropertyChanged(nameof(ShowProposeReadinessHint));
        OnPropertyChanged(nameof(RepairStepHint));
    }

    [RelayCommand(CanExecute = nameof(CanAsk), IncludeCancelCommand = true)]
    private async Task AskAsync(CancellationToken cancellationToken)
    {
        if(_appliedProposal!=null){_appliedProposal=null;_liveRescanStatus=null;_adviceScannerRecheckPassed=false;NotifyRepairWorkflow();}
        if(AiCodeSuggestionPolicy.IsExplicitlyRequested(Question,FindingContext)
            && ReviewedTaskRouter.ResolveTitle(Question)==null && ReviewedHelpIntent.FeatureHelpTitle(Question)==null
            && ProductFollowUpHelp.TryAnswer(Question,_conversation.Snapshot(),FindingContext)==null
            && ReviewedHelpParaphrase.TryAnswer(Question,new ProductKnowledgeService())==null
            && !await CheckContextFreshnessAsync())return;
        var priorReview=CodeReview;
        var priorRevisionQuestion=ProposalRevisionQuestion;
        var requestContext=FindingContext;
        if(priorReview!=null && FindingContext!=null && (Question==priorRevisionQuestion || Question==priorReview.CompletionQuestion))
            requestContext=FindingContext with {RepairAttempt=new(priorReview.ProposedCode,
                AiRepairFeedback.AttemptFeedback(priorReview.ValidationChecks,Question))};
        else if(FindingContext!=null && _lastRepairAttempt!=null && Question==priorRevisionQuestion)
            requestContext=FindingContext with {RepairAttempt=_lastRepairAttempt};
        if (!AiConversationContext.NeedsHistory(Question.Trim(), _conversation.Snapshot()))
        {
            _conversation.Clear();
            OnPropertyChanged(nameof(ConversationLabel));
        }
        CodeReview = null; ProposalRevisionQuestion = null;
        _immediateGuidance = null;
        _executionCheckedThisRequest = false;
        PerformanceSummary = "";
        ModeDecisionReason = "Choosing the response mode for this request…";
        ExecutionModeLabel = "Selecting response mode…";
        IsBusy = true;
        Answer = string.Empty;
        Sources.Clear();
        Status = "Preparing request…";
        ElapsedSeconds = 0;
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        var waitingTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        waitingTimer.Tick += (_, _) => ElapsedSeconds = (int)elapsed.Elapsed.TotalSeconds;
        waitingTimer.Start();
        var acceptProgress = true;
        var submittedQuestion = Question;
        using var findingDeadline = RequestedMode == AiResponseMode.DeepAnalysis
            && requestContext is { IsScan: false, Fields.Count: > 0 }
            && !AiCodeSuggestionPolicy.IsExplicitlyRequested(submittedQuestion, requestContext)
                ? CancellationTokenSource.CreateLinkedTokenSource(cancellationToken)
                : null;
        var requestToken = findingDeadline?.Token ?? cancellationToken;
        findingDeadline?.CancelAfter(TimeSpan.FromSeconds(120));
        string? reviewedGuidance = null;
        try
        {
            if (_snapshotRoot != null && _snapshotPath != null
                && AiCodeSuggestionPolicy.IsExplicitlyRequested(submittedQuestion, requestContext)
                && ConfigSecretValues.TryRepair(_snapshotRoot, _snapshotPath) is { } localRepair)
            {
                acceptProgress = false;
                var local = new AiAnswerUpdate(localRepair.Answer, true, Warning: "Reviewed common-pattern proposal · not applied, project-tested or verified.", Stage: "Reviewed code proposal · local model not used", CodeReview: localRepair.Review);
                ApplyUpdate(local);
                _conversation.Add(submittedQuestion, local.Answer, local.ContextQuestion, local.HelpTopicIds);
                OnPropertyChanged(nameof(ConversationLabel));
                Status = "Secret values cleared in a local proposal. They were not sent to the model.";
                ExecutionModeLabel = "Reviewed code proposal · local model not used";
            }
            else
            {
            var result = await assistant.AskAsync(submittedQuestion, new Progress<AiAnswerUpdate>(update =>
            {
                if (update.ProgressReportedTimestamp is long sent && update.DiagnosticRequestId is Guid id)
                    logger?.LogInformation("Ask yAI UI dispatch: requestId={RequestId} delayMs={DelayMs} droppedAfterCompletion={Dropped}",
                        id, System.Diagnostics.Stopwatch.GetElapsedTime(sent).TotalMilliseconds, !acceptProgress);
                if (acceptProgress)
                {
                    reviewedGuidance = update.ImmediateGuidance ?? reviewedGuidance;
                    if (!_executionCheckedThisRequest && update.Mode == AiResponseMode.DeepAnalysis
                        && update.Stage?.StartsWith("Performing Deep Analysis", StringComparison.Ordinal) == true)
                    { _executionCheckedThisRequest = true; _ = RefreshExecutionAsync(); }
                    ApplyUpdate(update);
                }
            }), requestToken, _conversation.Snapshot(), requestContext, RequestedMode, DeepOutputTokenLimit);
            requestToken.ThrowIfCancellationRequested();
            acceptProgress = false;
            if(AiProposalButtonHelp.IsHelpAnswer(result) || AiInterfaceHelp.IsHelpAnswer(result) || AiFieldHelp.IsHelpAnswer(result) || ProductFollowUpHelp.IsHelpAnswer(result))
                result=result with {CodeReview=priorReview,ProposalRevisionQuestion=priorRevisionQuestion};
            ApplyUpdate(result);
            if(result.Stage?.StartsWith("Repair context needed",StringComparison.Ordinal)==true){_repairNeedsContext=true;NotifyRepairWorkflow();}
            if(result.IsComplete && !result.IsClarification && HasGuidedRepair && submittedQuestion.StartsWith("Explain this selected finding",StringComparison.OrdinalIgnoreCase))
            { _hasFindingExplanation=true;NotifyRepairWorkflow(); }
            if (result.IsComplete)
            {
                _conversation.Add(submittedQuestion, result.Answer, result.ContextQuestion, result.HelpTopicIds);
                OnPropertyChanged(nameof(ConversationLabel));
            }
            }
        }
        catch (OperationCanceledException) when (findingDeadline?.IsCancellationRequested == true && !cancellationToken.IsCancellationRequested)
        {
            acceptProgress = false;
            Status = "Deep Analysis reached the 120-second limit.";
            ExecutionModeLabel = "Deep Analysis timed out";
            const string notice = "The local model did not finish within 120 seconds.";
            var guidanceStart = reviewedGuidance?.IndexOf("\n\n", StringComparison.Ordinal) ?? -1;
            Answer = guidanceStart >= 0 ? notice + "\n\n" + reviewedGuidance![(guidanceStart + 2)..] : notice;
        }
        catch (OperationCanceledException)
        { acceptProgress = false; Answer = ""; Status = "Cancelled or timed out. The incomplete draft was cleared."; }
        catch (System.IO.InvalidDataException ex)
        {
            acceptProgress = false; ShowRequestFailure(ex.Message);
            if(ex.Message.StartsWith("Incomplete code proposal:",StringComparison.Ordinal))
            {
                _lastRepairAttempt=AiCodeGeneration.RejectedAttempt(ex);
                ProposalRevisionQuestion=AiProposalValidation.RevisionQuestion(ex.Message);
            }
        }
        catch (Exception) { acceptProgress = false; ShowRequestFailure("The local assistant could not complete this answer. The incomplete draft was cleared. Check Ollama and your selected model, then retry."); }
        finally { waitingTimer.Stop(); elapsed.Stop(); ElapsedSeconds = (int)elapsed.Elapsed.TotalSeconds; acceptProgress = false; IsBusy = false; }
    }

    private void ShowRequestFailure(string message)
    {
        Answer = message;
        var incomplete = message.StartsWith("Analysis incomplete:", StringComparison.Ordinal);
        if(message.StartsWith("Incomplete code proposal:",StringComparison.Ordinal))
        {
            Status="Proposal incomplete · use Revise this fix";ExecutionModeLabel="Incomplete model response";
            PerformanceSummary="";Sources.Clear();return;
        }
        Status = incomplete ? "Analysis incomplete · select Fast and Ask for a manual retry" : "Request stopped · see explanation below";
        ExecutionModeLabel = incomplete ? "Analysis incomplete" : "Request stopped";
        PerformanceSummary = "";
        Sources.Clear();
    }

    private void ApplyUpdate(AiAnswerUpdate update)
    {
        if(update.IsComplete && update.CodeReview is {} candidate && _snapshotPath!=null
            && IntegrityGuard.Infrastructure.Services.Remediation.DependencyUpgradeSafety.CandidateDefect(_snapshotPath,AiCodeGeneration.ExtractCode(candidate.OriginalExcerpt).Code,candidate.ProposedCode) is {} defect)
            update=update with {CodeReview=null,Answer="Proposal withheld: "+defect,Warning=defect,ProposalRevisionQuestion=AiProposalValidation.RevisionQuestion(defect)};
        if (update.IsComplete) { CodeReview = update.CodeReview; ProposalRevisionQuestion = update.ProposalRevisionQuestion; _lastRepairAttempt=update.RevisionAttempt; }
        if (update.ImmediateGuidance != null) _immediateGuidance = update.ImmediateGuidance;
        if (update.IsComplete || update.Answer.Length > 0) _immediateGuidance = null;
        Answer = update.Answer.Length == 0 && !update.IsComplete && _immediateGuidance != null
            ? _immediateGuidance : update.Answer;
        if (update.DecisionReason != null) ModeDecisionReason = update.DecisionReason;
        if (update.IsEvidenceSummary)
        {
            ExecutionModeLabel = "Included scan facts · local model not used";
            PerformanceSummary = "";
        }
        else if (update.IsClarification)
        {
            ExecutionModeLabel = "Choose a help topic · local model not used";
            PerformanceSummary = "";
        }
        else if (update.IsDirectDocumentation)
        {
            ExecutionModeLabel = "Reviewed help · local model not used";
            PerformanceSummary = "";
            ModeDecisionReason = "Reviewed product guidance; no model inference needed.";
        }
        else if (update.Mode is { } mode)
            ExecutionModeLabel = update.Stage == "Checking model capabilities…" ? $"{(mode == AiResponseMode.DeepAnalysis ? "Deep Analysis" : mode.ToString())} · checking capabilities"
                : mode == AiResponseMode.DeepAnalysis ? "Deep Analysis · thinking enabled for this request"
                : $"{mode} · thinking off";
        else if (update.IsComplete)
            ExecutionModeLabel = "Product guidance · local model not used";
        if (update.Metrics is { } metrics)
        {
            static string Time(double? value) => value is double seconds ? $"{seconds:0.00}s" : "unknown";
            PerformanceSummary = $"{metrics.Model} · {metrics.Backend} residency · total {metrics.WallSeconds:0.00}s"
                + $" · first answer {Time(metrics.FirstAnswerSeconds)} · load {Time(metrics.LoadSeconds)}"
                + $" · context processing {Time(metrics.PromptSeconds)} · thinking stream {Time(metrics.ThinkingSeconds)}"
                + $" · input {metrics.PromptTokens?.ToString() ?? "?"} (cached {metrics.CachedPromptTokens?.ToString() ?? "?"})"
                + $" · output {metrics.OutputTokens?.ToString() ?? "?"}"
                + (metrics.TokensPerSecond is double rate ? $" · {rate:0.0} tokens/s" : " · speed unknown");
        }
        if (update.Sources != null && !Sources.Select(x => x.StableId).SequenceEqual(update.Sources.Select(x => x.StableId)))
        {
            Sources.Clear();
            foreach (var source in update.Sources) Sources.Add(source);
        }
        Status = update.IsComplete ? update.IsEvidenceSummary ? "Recorded scan facts and review guidance; no model inference or file changes."
                : update.IsClarification ? "Choose a topic or clarify your task; local model not used."
                : update.IsDirectDocumentation ? "Reviewed product help — answered directly; local model not used." : update.Warning ?? (Answer.Contains("```", StringComparison.Ordinal)
                ? "Untested code suggestion. Review and test on a copy before applying; no files were changed."
                : FindingContext is { Fields.Count: > 0 } ? "Response completed. AI guidance and code proposals are untested; review and test before any changes."
                : "Response completed. AI can make mistakes; check the supplied documentation.")
            : update.Stage ?? update.Warning ?? (Answer.Length > 0 ? "Generating locally…" : "Loading the local model and preparing an answer…");
    }

    [RelayCommand(CanExecute = nameof(CanClear))]
    private void Clear() { ResetConversation(); ElapsedSeconds = 0; ModeDecisionReason = "Automatic uses Fast with thinking disabled; Deep Analysis is manual."; PerformanceSummary = ""; ExecutionModeLabel = $"{SelectedResponseMode} · Automatic uses Fast; select Deep Analysis manually"; Question = ""; Answer = ""; Sources.Clear(); Status = "New conversation. Ask a product-help question to get started."; }

    [RelayCommand(CanExecute = nameof(CanClear))]
    private void OpenSettings()
    {
        navigation.NavigateTo("Settings");
        if (System.Windows.Application.Current.MainWindow is { } main)
        {
            main.Show();
            if (main.WindowState == System.Windows.WindowState.Minimized) main.WindowState = System.Windows.WindowState.Normal;
            main.Activate();
        }
    }

    [RelayCommand]
    private void OpenSource(AiDocumentationSource? source)
    {
        if (source == null) return;
        var dialog = new AiSourceDialog(source, source.Reference is "F1" or "S1" ? "Included snapshot — check diff provenance; this does not run a scan" : DocumentationVersion);
        if (source.Reference is "F1" or "S1") dialog.Title = "Approved snapshot";
        DialogOwnerHelper.ApplyOwner(dialog,
            System.Windows.Application.Current.Windows.OfType<AskAiWindow>().FirstOrDefault(x => x.IsActive));
        dialog.ShowDialog();
    }
}

public sealed partial class AiContextChoice(string name, string value, bool include, Action changed) : ObservableObject
{
    public string Name { get; } = name;
    public string Value { get; } = value;
    [ObservableProperty] private bool _include = include;
    partial void OnIncludeChanged(bool value) => changed();
}
