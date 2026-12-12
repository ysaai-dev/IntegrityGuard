using System.Windows;
using System.Windows.Controls;

namespace IntegrityGuard.Desktop.Helpers;

public static class GridRowInteraction
{
    public static bool IsDataRow(object sender, object source) => sender is DataGrid grid
        && source is DependencyObject element
        && ItemsControl.ContainerFromElement(grid, element) is DataGridRow;
}
