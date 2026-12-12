using System.Windows;
using System.Windows.Controls;
using IntegrityGuard.Desktop.Help;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.Views;

namespace IntegrityGuard.Desktop.Controls;

public partial class HelpHintButton : UserControl
{
    public static readonly DependencyProperty HelpTopicKeyProperty =
        DependencyProperty.Register(
            nameof(HelpTopicKey),
            typeof(string),
            typeof(HelpHintButton),
            new PropertyMetadata(string.Empty));

    public string HelpTopicKey
    {
        get => (string)GetValue(HelpTopicKeyProperty);
        set => SetValue(HelpTopicKeyProperty, value);
    }

    public HelpHintButton()
    {
        InitializeComponent();
    }

    private void HelpButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(HelpTopicKey))
        {
            return;
        }

        var description = FieldHelpProvider.GetDescription(HelpTopicKey);
        var dialog = new HelpTopicDialog(HelpTopicKey, description);
        DialogOwnerHelper.ApplyOwner(dialog, Window.GetWindow(this));
        dialog.ShowDialog();
    }
}
