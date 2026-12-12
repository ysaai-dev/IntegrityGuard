using System.Windows;
using System.Windows.Input;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Desktop.Views;

public partial class AiSourceDialog : Window
{
    public AiSourceDialog(AiDocumentationSource source, string version)
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height * 0.9;
        MaxWidth = SystemParameters.WorkArea.Width * 0.9;
        Heading.Text = source.Label;
        VersionLabel.Text = version + " · " + source.StableId;
        SourceText.Text = source.Text;
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
