using System.ComponentModel;
using System.Windows;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.Views;

public partial class AgentJobEditorDialog : Window
{
    private readonly SettingsAgentViewModel _viewModel;

    public AgentJobEditorDialog(SettingsAgentViewModel viewModel, string title)
    {
        InitializeComponent();
        Title = title;
        _viewModel = viewModel;
        DataContext = viewModel;
        MaxHeight = SystemParameters.WorkArea.Height - 24;
        MaxWidth = SystemParameters.WorkArea.Width - 24;
        viewModel.PropertyChanged += OnEditorStateChanged;
        Closed += (_, _) => viewModel.PropertyChanged -= OnEditorStateChanged;
    }

    private void OnEditorStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsAgentViewModel.IsJobEditorOpen) && !_viewModel.IsJobEditorOpen)
            Close();
    }
}
