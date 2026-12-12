using System.Windows;
using IntegrityGuard.Desktop.ViewModels;

namespace IntegrityGuard.Desktop.Views;

public partial class FileDiffDialog : Window
{
    public FileDiffDialog(FileDiffDialogViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(FileDiffDialogViewModel.FocusedLineIndex))
            {
                ScrollToFocusedLine(viewModel.FocusedLineIndex);
            }
        };
    }

    private void ScrollToFocusedLine(int lineIndex)
    {
        if (lineIndex < 0 || DataContext is not FileDiffDialogViewModel vm)
        {
            return;
        }

        if (lineIndex >= vm.Lines.Count)
        {
            return;
        }

        if (lineIndex < DiffLines.Items.Count)
        {
            var item = DiffLines.Items[lineIndex];
            DiffLines.ScrollIntoView(item);
            DiffLines.SelectedIndex = lineIndex;
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
