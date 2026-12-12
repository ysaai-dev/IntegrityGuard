using System.Windows;
using IntegrityGuard.Desktop.Help;

namespace IntegrityGuard.Desktop.Views;

public partial class HelpTopicDialog : Window
{
    public HelpTopicDialog(string topicKey, string description, string? title = null)
    {
        InitializeComponent();
        TitleText.Text = title ?? HelpTopicFormatting.FormatTitle(topicKey);
        DescriptionText.Text = description;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
