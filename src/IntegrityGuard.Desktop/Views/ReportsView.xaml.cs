using System.Windows.Input;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.Views;

public partial class ReportsView
{
    public ReportsView()
    {
        InitializeComponent();
    }

    private void ScansGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!IntegrityGuard.Desktop.Helpers.GridRowInteraction.IsDataRow(sender, e.OriginalSource)) return;
        if (DataContext is ReportsViewModel viewModel
            && viewModel.GenerateReportCommand.CanExecute(null))
        {
            viewModel.GenerateReportCommand.Execute(null);
        }
    }

    private void SavedReportsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!IntegrityGuard.Desktop.Helpers.GridRowInteraction.IsDataRow(sender, e.OriginalSource)) return;
        if (DataContext is ReportsViewModel viewModel
            && viewModel.SelectedSavedReport is { } report
            && viewModel.OpenSavedReportCommand.CanExecute(report))
        {
            viewModel.OpenSavedReportCommand.Execute(report);
        }
    }
}
