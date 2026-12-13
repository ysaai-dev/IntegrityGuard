using System.Windows;
using IntegrityGuard.Domain.Entities;

namespace IntegrityGuard.Desktop.Views;

public partial class FolderExclusionsDialog : Window
{
    public IReadOnlyList<string> Patterns { get; private set; } = [];

    public FolderExclusionsDialog(MonitoredTarget target)
    {
        InitializeComponent();
        FolderName.Text = target.Name;
        var active = target.ExclusionPatterns.Where(p => p.IsEnabled).OrderBy(p => p.Pattern).ToArray();
        PatternsInput.Text = string.Join(Environment.NewLine, active.Select(p => p.Pattern));
        var defaults = string.Join(", ", active.Where(p => p.IsDefault).Select(p => p.Pattern));
        DefaultPatterns.Text = defaults.Length == 0 ? "No active default patterns." : $"Active default patterns: {defaults}";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var patterns = PatternsInput.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (patterns.Any(p => p.Length > 512))
        {
            ValidationMessage.Text = "Each exclusion must be 512 characters or fewer.";
            return;
        }
        Patterns = patterns;
        DialogResult = true;
    }
}
