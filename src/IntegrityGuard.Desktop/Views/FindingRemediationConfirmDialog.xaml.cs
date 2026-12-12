using System.IO;
using System.Windows;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Desktop.Views;

public partial class FindingRemediationConfirmDialog : Window
{
    public FindingRemediationConfirmDialog(FindingRemediationPlan plan)
    {
        InitializeComponent();

        if (plan.Kind == FindingRemediationKind.DependencyVersionBump)
        {
            DependencyDetailPanel.Visibility = Visibility.Visible;
            SemgrepDetailPanel.Visibility = Visibility.Collapsed;
            TargetFileText.Text = Path.GetFileName(plan.RelativePath);
            DependencyNameText.Text = string.IsNullOrWhiteSpace(plan.PackageName) ? "—" : plan.PackageName;
            CurrentVersionText.Text = string.IsNullOrWhiteSpace(plan.InstalledVersion) ? "—" : plan.InstalledVersion;
            ProposedVersionText.Text = string.IsNullOrWhiteSpace(plan.FixedVersion) ? "—" : plan.FixedVersion;
        }
        else
        {
            DependencyDetailPanel.Visibility = Visibility.Collapsed;
            SemgrepDetailPanel.Visibility = Visibility.Visible;
            SemgrepTargetFileText.Text = plan.RelativePath;
            SemgrepSummaryText.Text = plan.Summary;
        }
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
