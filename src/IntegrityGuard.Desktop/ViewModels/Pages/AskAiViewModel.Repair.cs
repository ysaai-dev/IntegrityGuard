using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Infrastructure.Services;
namespace IntegrityGuard.Desktop.ViewModels.Pages;
public sealed partial class AskAiViewModel
{
    private bool _hasFindingExplanation,_repairNeedsContext;
    [ObservableProperty] private bool _useAdvancedValidation;
    partial void OnUseAdvancedValidationChanged(bool value)=>NotifyRepairWorkflow();
    private AiProposalApplyResult? _appliedProposal;
    private string? _liveRescanStatus;
    private Guid? _repairFindingId;
    private Func<Task>? _refreshFindingList;
    public string RepairFlowTitle=>UseAdvancedValidation?"Advanced validation: Explain → Propose → Review → Choose checks → Test → Results":"Review and fix: Propose → Review → Check → Apply → Rescan";
    public string AppliedRepairSummary=>_appliedProposal==null?"":"Applied with a backup: "+_appliedProposal.BackupPath+"\n"+(_liveRescanStatus??"Rescan pending. The proposed fix has not been verified.")+(_appliedProposal.AuditWarning==null?"":"\n"+_appliedProposal.AuditWarning);
    public bool HasAppliedRepair=>_appliedProposal!=null;
    private string? _reviewedCode,_reviewedOriginal;
    private AiCodeProposalReview? _reviewedResults;
    private AiRepairAttempt? _lastRepairAttempt;
    public bool HasGuidedRepair=>FindingContext is {IsScan:false,Fields.Count:>0};
    private AiRepairNext RepairNext=>AiRepairWorkflow.Next(
        FindingContext?.Fields.Any(f=>f.Name=="Code excerpt" && !string.IsNullOrWhiteSpace(f.Value))==true,
        _attachedCodeNeedsRefresh,_hasFindingExplanation,CodeReview,!string.IsNullOrWhiteSpace(ProposalRevisionQuestion),
        CodeReview!=null && _reviewedCode==CodeReview.ProposedCode && _reviewedOriginal==CodeReview.OriginalExcerpt,
        _detectedValidationProfile!=null || _guidedValidationProfilePath!=null && System.IO.File.Exists(_guidedValidationProfilePath),
        CodeReview!=null && ReferenceEquals(_diagnosticReview,CodeReview),CodeReview!=null && ReferenceEquals(_reviewedResults,CodeReview),_repairNeedsContext,UseAdvancedValidation,_appliedProposal!=null,_liveRescanStatus!=null);
    public string RepairReviewSummary=>UseAdvancedValidation?CodeReviewSummary:CodeReview==null?(!string.IsNullOrWhiteSpace(ProposalRevisionQuestion)?"Proposal withheld — next: Revise this fix, or Add repair context if Behavior to preserve / related code is missing. Manual edit + Verify fix remains available in Vulnerabilities.":"")
        :CodeReview.NeedsCompletion?"Proposal incomplete — next: Revise this fix. No file was changed."
        :CodeReview.ValidationChecks.Any(c=>c.Status==AiCodeCheckStatus.Failed)?"A check failed — next: review the reason, then Revise this fix, or Add repair context if details are missing. Do not Apply until checks pass or you accept the risk separately."
        :CodeReview.ValidationState==AiCodeValidationState.ValidatedForFinding?"Optional checks passed within their tested scope. Review the change before applying."
        :"Review the proposal and its check status before applying. Unrun checks remain unverified; Choose checks configures available tools.";
    public string RepairActionLabel=>RepairNext.Label;
    public string RepairStepHint=>IsBusy?"A request is running. Cancel it or wait before continuing.":IsContextLoading?"Preparing the attached context; wait before continuing.":RepairNext.Step==AiRepairStep.Apply && (proposalApplier==null || _snapshotRoot==null || _snapshotPath==null || _snapshotFingerprint==null)?"Open Ask yAI from a local finding and review its attached code before applying. You can still copy the proposal for manual review.":RepairNext.Step==AiRepairStep.Rescan && (_repairFindingId==null || findingVerification==null)?"This session has no linked finding. Use Verify fix from the finding in Vulnerabilities.":RepairNext.Step is AiRepairStep.Propose && ShowProposeReadinessHint?ProposeReadinessHint+" "+RepairNext.Help:RepairNext.Help;
    private bool CanContinueRepair()=>HasGuidedRepair && CanEditContext && (RepairNext.Step!=AiRepairStep.AttachCode || HasRefreshableContext)
        && (RepairNext.Step!=AiRepairStep.Apply || proposalApplier!=null && _snapshotRoot!=null && _snapshotPath!=null && _snapshotFingerprint!=null)
        && (RepairNext.Step!=AiRepairStep.Rescan || _repairFindingId!=null && findingVerification!=null);
    private void NotifyRepairWorkflow()
    {
        NotifyAdvice();
        OnPropertyChanged(nameof(RepairReviewSummary));OnPropertyChanged(nameof(RepairFlowTitle));OnPropertyChanged(nameof(HasAppliedRepair));OnPropertyChanged(nameof(AppliedRepairSummary));OnPropertyChanged(nameof(HasGuidedRepair));OnPropertyChanged(nameof(RepairActionLabel));OnPropertyChanged(nameof(RepairStepHint));OnPropertyChanged(nameof(ShowProposeReadinessHint));OnPropertyChanged(nameof(ProposeReadinessHint));OnPropertyChanged(nameof(ResponseModeHint));OnPropertyChanged(nameof(ContextModelLabel));ContinueRepairCommand.NotifyCanExecuteChanged();
    }
    private void ResetRepairGuide()
    {
        _hasFindingExplanation=false;_repairNeedsContext=false;_reviewedCode=null;_reviewedOriginal=null;_reviewedResults=null;_lastRepairAttempt=null;_attachedCodeNeedsRefresh=false;_appliedProposal=null;_liveRescanStatus=null;_adviceScannerRecheckPassed=false;NotifyRepairWorkflow();
    }
    [RelayCommand(CanExecute=nameof(CanContinueRepair))]
    private async Task ContinueRepairAsync()
    {
        switch(RepairNext.Step)
        {
            case AiRepairStep.AttachCode:case AiRepairStep.RefreshCode:await RefreshCodeContextCommand.ExecuteAsync(null);break;
            case AiRepairStep.RepairContext:AddRepairContext();break;
            case AiRepairStep.Explain:
                Question="Explain this selected finding in plain English, identify the affected code and recorded recommendation, and list verification steps. Do not generate replacement code yet.";
                await AskCommand.ExecuteAsync(null);break;
            case AiRepairStep.Propose:
                Question="Propose replacement code for this selected finding using the attached current code and recorded recommendation. Change only the unsafe lines, preserve legitimate behavior, and explain the change.";
                await AskCommand.ExecuteAsync(null);break;
            case AiRepairStep.Revise:await CompleteCodeFixCommand.ExecuteAsync(null);break;
            case AiRepairStep.Review:await ReviewCodeFixCommand.ExecuteAsync(null);break;
            case AiRepairStep.ChooseChecks:SetupValidation();break;
            case AiRepairStep.Test:await ValidateProjectCommand.ExecuteAsync(null);break;
            case AiRepairStep.Results:ReviewValidationResults();break;
            case AiRepairStep.Apply:await ApplyReviewedProposalAsync();break;
            case AiRepairStep.Rescan:await RescanAppliedFindingAsync();break;
            case AiRepairStep.Findings:navigation.NavigateTo("Vulnerabilities");System.Windows.Application.Current.MainWindow?.Activate();break;
        }
    }
}
