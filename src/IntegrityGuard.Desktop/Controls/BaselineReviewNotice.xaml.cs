using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using IntegrityGuard.Desktop.Services;

namespace IntegrityGuard.Desktop.Controls;

public partial class BaselineReviewNotice : UserControl
{
    public static readonly DependencyProperty ReviewCommandProperty = DependencyProperty.Register(
        nameof(ReviewCommand), typeof(ICommand), typeof(BaselineReviewNotice));
    public static readonly DependencyProperty ReviewLabelProperty = DependencyProperty.Register(
        nameof(ReviewLabel), typeof(string), typeof(BaselineReviewNotice), new PropertyMetadata("Review changes"));
    public ICommand? ReviewCommand { get => (ICommand?)GetValue(ReviewCommandProperty); set => SetValue(ReviewCommandProperty, value); }
    public string ReviewLabel { get => (string)GetValue(ReviewLabelProperty); set => SetValue(ReviewLabelProperty, value); }
    public BaselineReviewNotice() => InitializeComponent();
    private void Info_Click(object sender, RoutedEventArgs e) => AppMessageBox.Show(
        "A manual or automatic security fix may change monitored files. Verify the security result, then review an integrity scan against the existing baseline.\n\n" +
        "In Scan Results, mark legitimate changes as expected. Investigate or restore unexpected changes first. Creating a reviewed baseline requires all changes reviewed and rechecks the files before accepting them.\n\n" +
        "A new baseline trusts the whole captured folder. Marking changes as expected or verifying a fix does not replace the baseline automatically.",
        "Baseline review", MessageBoxButton.OK, MessageBoxImage.Information);
}
