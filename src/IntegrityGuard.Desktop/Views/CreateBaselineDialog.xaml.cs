using System.Windows;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.ViewModels;

namespace IntegrityGuard.Desktop.Views;

public partial class CreateBaselineDialog : Window
{
    public bool KeepFileCopies => KeepCopiesCheckBox.IsChecked == true;
    public CreateBaselineDialog(MonitoredTargetItemViewModel target, BaselineSecurityReviewSummary? securityReview = null)
    {
        InitializeComponent();
        SecurityReviewSection.Visibility = securityReview is null ? Visibility.Collapsed : Visibility.Visible;
        SecurityReviewCounts.Text = securityReview?.Display;
        SecurityReviewSource.Text = securityReview?.SourceDisplay;
        SecurityReviewSource.Visibility = securityReview?.ScanId is null ? Visibility.Collapsed : Visibility.Visible;
        SecurityReviewGuidance.Text = securityReview?.Guidance;
        TargetNameText.Text = target.Name;
        TargetPathText.Text = target.RootPath;
        KeepCopiesCheckBox.IsChecked = target.StoreBaselineCopies;
        ReviewedChangesCheckBox.Visibility = target.BaselineReviewRecommended ? Visibility.Visible : Visibility.Collapsed;
        ReviewedChangesCheckBox.IsChecked = !target.BaselineReviewRecommended;
        DescriptionText.Text = target.HasActiveBaseline
            ? "Record the current files as the new trusted reference. This replaces the active baseline for future scans; existing baseline history is retained."
            : "Record a trusted snapshot of the current files. Future integrity scans compare files against this baseline to detect changes.";
    }
    private void Create_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
