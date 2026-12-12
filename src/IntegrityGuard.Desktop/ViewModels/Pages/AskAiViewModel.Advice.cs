using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class AskAiViewModel
{
    private bool _adviceScannerRecheckPassed;
    public string RecordedDependencyFix => AiAdvicePresentation.RecordedDependencyFix(FindingContext);
    public bool HasRecordedDependencyFix => RecordedDependencyFix.Length > 0;
    public bool HasAdviceDisclosure => FindingContext is { IsScan: false, Fields.Count: > 0 } && HasAnswer;
    private AiAdvicePresentation? Advice => HasAdviceDisclosure
        ? AiAdvicePresentation.Build(FindingContext!, CodeReview, _appliedProposal != null,
            _adviceScannerRecheckPassed, _attachedCodeNeedsRefresh, !string.IsNullOrWhiteSpace(ProposalRevisionQuestion)) : null;
    public string AdviceStatus => Advice?.Status ?? "";
    public string AdviceDetails => Advice?.Details ?? "";
    public string AnswerWithAdvice => Advice is { } advice ? advice.Export + "\n\nAnswer\n" + Answer : Answer;
    private void NotifyAdvice()
    {
        OnPropertyChanged(nameof(HasAdviceDisclosure)); OnPropertyChanged(nameof(AdviceStatus));
        OnPropertyChanged(nameof(AdviceDetails)); OnPropertyChanged(nameof(AnswerWithAdvice));
    }
}
