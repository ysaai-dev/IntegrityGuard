using System.Windows;

namespace IntegrityGuard.Desktop.Views;

public partial class IndeterminateProgressWindow : Window
{
    public IndeterminateProgressWindow(string title, string? detail = null, string? status = null)
    {
        InitializeComponent();
        Title = title;
        TitleText.Text = title;
        DetailText.Text = detail ?? string.Empty;
        DetailText.Visibility = string.IsNullOrWhiteSpace(detail) ? Visibility.Collapsed : Visibility.Visible;
        SetStatus(status ?? "Please wait…");
    }

    public void SetTitle(string title)
    {
        Dispatcher.Invoke(() =>
        {
            Title = title;
            TitleText.Text = title;
        });
    }

    public void SetDetail(string detail)
    {
        Dispatcher.Invoke(() =>
        {
            DetailText.Text = detail;
            DetailText.Visibility = string.IsNullOrWhiteSpace(detail) ? Visibility.Collapsed : Visibility.Visible;
        });
    }

    public void SetStatus(string status)
    {
        Dispatcher.Invoke(() => StatusText.Text = status);
    }
}
