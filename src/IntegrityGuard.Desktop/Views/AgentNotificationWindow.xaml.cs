using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using IntegrityGuard.Application.Models;
namespace IntegrityGuard.Desktop.Views;

public partial class AgentNotificationWindow : Window
{
    private readonly Action _openResults;
    private readonly DispatcherTimer _dismiss = new() { Interval = TimeSpan.FromSeconds(15) };
    public AgentNotificationWindow(AgentJob job, AgentJobState state, Action openResults)
    {
        InitializeComponent();
        _openResults = openResults;
        var completed = state.Status == "Completed";
        var failed = state.Status is "Failed" or "Interrupted";
        var color = (Color)ColorConverter.ConvertFromString(completed ? "#86D79A" : failed ? "#FDA4AF" : "#FCD34D");
        AccentBar.Background = StatusIcon.Foreground = new SolidColorBrush(color);
        StatusIcon.Text = completed ? "\uE73E" : failed ? "\uEA39" : "\uE7BA";
        HeadingText.Text = completed ? "Agent job completed" : state.Status == "Cancelled" ? "Agent job cancelled" : "Agent job needs attention";
        JobText.Text = $"{job.Name} · {job.FolderName}";
        JobText.ToolTip = JobText.Text;
        SummaryText.Text = completed ? "Workflow finished. Review the scan results for changes and security findings." :
            state.Status == "Cancelled" ? "The workflow was cancelled. Results may be incomplete." :
            state.Status == "Completed with warnings" ? "The workflow finished with warnings. Review the run details for skipped or failed steps." :
            "The workflow did not finish successfully. Review the run details for the cause.";
        ViewButton.Label = state.ScanId.HasValue ? "View scan results" : "View activity";
        _dismiss.Tick += Dismiss_Tick;
        Loaded += (_, _) => { Position(); _dismiss.Start(); };
        MouseEnter += (_, _) => _dismiss.Stop();
        MouseLeave += (_, _) => _dismiss.Start();
        IsKeyboardFocusWithinChanged += (_, _) => { if (IsKeyboardFocusWithin) _dismiss.Stop(); else _dismiss.Start(); };
        Closed += (_, _) => { _dismiss.Stop(); _dismiss.Tick -= Dismiss_Tick; };
    }
    private void Position()
    {
        UpdateLayout();
        var main = System.Windows.Application.Current.MainWindow;
        var handle = main is null ? IntPtr.Zero : new System.Windows.Interop.WindowInteropHelper(main).Handle;
        var screen = System.Windows.Forms.Screen.FromHandle(handle);
        var area = screen.WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(this);
        Left = (area.Right / dpi.DpiScaleX) - ActualWidth - 14;
        Top = (area.Bottom / dpi.DpiScaleY) - ActualHeight - 14;
    }
    private void Dismiss_Tick(object? sender, EventArgs e) => Close();
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void View_Click(object sender, RoutedEventArgs e) { Close(); _openResults(); }
}
