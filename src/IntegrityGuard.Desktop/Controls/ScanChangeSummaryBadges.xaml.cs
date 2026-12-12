using System.Windows;
using System.Windows.Controls;

namespace IntegrityGuard.Desktop.Controls;

public partial class ScanChangeSummaryBadges : UserControl
{
    public static readonly DependencyProperty IncludeUnchangedWithChangesProperty = DependencyProperty.Register(
        nameof(IncludeUnchangedWithChanges), typeof(bool), typeof(ScanChangeSummaryBadges));

    public bool IncludeUnchangedWithChanges
    {
        get => (bool)GetValue(IncludeUnchangedWithChangesProperty);
        set => SetValue(IncludeUnchangedWithChangesProperty, value);
    }

    public ScanChangeSummaryBadges()
    {
        InitializeComponent();
    }
}
