using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using IntegrityGuard.Desktop.ViewModels;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.Views;

public partial class HelpSearchView
{
    public HelpSearchView()
    {
        InitializeComponent();
    }

    private void TopicItem_Click(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not HelpSearchViewModel viewModel)
        {
            return;
        }

        if (sender is ListBoxItem { DataContext: HelpTopicRowViewModel topic })
        {
            viewModel.OpenTopicCommand.Execute(topic);
        }
    }
}
