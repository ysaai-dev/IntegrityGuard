using System.Windows;
using System.Windows.Controls;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.ViewModels.Pages;
namespace IntegrityGuard.Desktop.Views;
public partial class FindingReviewDialog : Window
{
    public FindingReviewStatus ReviewStatus => (FindingReviewStatus)Math.Max(0, StatusCombo.SelectedIndex);
    public string Reason => ReasonText.Text.Trim();
    public DateOnly? ReviewDate => ReviewStatus == FindingReviewStatus.AcceptedRisk && ReviewDatePicker.SelectedDate is { } date ? DateOnly.FromDateTime(date) : null;
    private FindingReviewDialog() => InitializeComponent();

    public FindingReviewDialog(int selectedCount) : this()
    {
        IssueText.Text = $"Mark {selectedCount} selected findings as false positives using the same reason.";
        StatusCombo.SelectedIndex = (int)FindingReviewStatus.FalsePositive;
        StatusCombo.IsEnabled = false;
        PreviousReviewText.Text = "Saving replaces any previous review decisions for the selected findings.";
    }

    public FindingReviewDialog(VulnerabilityFindingRowViewModel finding) : this()
    {
        IssueText.Text = $"{finding.TargetName} | {finding.Scanner}\n{finding.RuleId}\n{finding.RelativePath}";
        var previous = finding.Review.Decision;
        StatusCombo.SelectedIndex = (int)(previous?.Status ?? FindingReviewStatus.Open);
        ReasonText.Text = previous?.Reason ?? "";
        ReviewDatePicker.SelectedDate = previous?.ReviewDate?.ToDateTime(TimeOnly.MinValue);
        PreviousReviewText.Text = previous is null ? "Your Windows account and review time are recorded when saved." : $"Previous decision: {finding.Review.DisplayStatus}\n{previous.ReviewedBy} | {previous.ReviewedUtc.ToLocalTime():g}";
    }
    private void Status_Changed(object sender, SelectionChangedEventArgs e)
    { if (RiskDateSection is not null) RiskDateSection.Visibility = StatusCombo.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed; }
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (Reason.Length == 0) { ErrorText.Text = "Enter a reason for this decision."; return; }
        if (ReviewDate is { } date && date <= DateOnly.FromDateTime(DateTime.Today)) { ErrorText.Text = "Choose a future review date."; return; }
        DialogResult = true;
    }
}
