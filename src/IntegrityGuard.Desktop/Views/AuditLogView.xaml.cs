using System.Windows.Controls;
using System.Windows.Input;

namespace IntegrityGuard.Desktop.Views;

public partial class AuditLogView : UserControl
{
    public AuditLogView()
    {
        InitializeComponent();
    }

    private void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is ViewModels.Pages.AuditLogViewModel vm)
        {
            vm.RefreshCommand.Execute(null);
        }
    }

    private void EntriesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (!IntegrityGuard.Desktop.Helpers.GridRowInteraction.IsDataRow(sender, e.OriginalSource)) return;
        if (DataContext is ViewModels.Pages.AuditLogViewModel vm
            && vm.ShowDetailsCommand.CanExecute(null))
        {
            vm.ShowDetailsCommand.Execute(null);
        }
    }
}
