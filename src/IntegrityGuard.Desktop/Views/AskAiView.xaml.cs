using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.Views;

public partial class AskAiView : UserControl
{
    private ScrollViewer? _pageScroll;
    private void ResponseModeInformation_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (sender is Button { ToolTip: ToolTip tip } button)
        {
            tip.PlacementTarget = button;
            tip.IsOpen = !tip.IsOpen;
        }
    }

    private void UpdateViewportHeight()
    {
        // Help's title and bottom margin occupy 61 DIPs above/below its content.
        // Bound the page inside the outer scroll host, including during infinite measure.
        if (_pageScroll?.ViewportHeight is > 0 and < double.PositiveInfinity)
            Height = Math.Max(320, _pageScroll.ViewportHeight - 64);
    }

    private void PageScroll_Changed(object sender, ScrollChangedEventArgs e)
    {
        if (e.ViewportHeightChange != 0) UpdateViewportHeight();
    }

    private AskAiAnswerWindow? _fullAnswer;

    private void GitHubIssues_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
    {
        e.Handled = true;
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception)
        {
            MessageBox.Show("Open https://github.com/ysaai-dev/IntegrityGuard/issues in your browser.", "GitHub Issues", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void OpenFullAnswer_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is not AskAiViewModel vm || string.IsNullOrWhiteSpace(vm.Answer)) return;
        if (_fullAnswer is { IsLoaded: true })
        {
            if (_fullAnswer.WindowState == WindowState.Minimized) _fullAnswer.WindowState = WindowState.Normal;
            _fullAnswer.Activate();
            return;
        }
        _fullAnswer = new AskAiAnswerWindow { DataContext = vm, Owner = Window.GetWindow(this) };
        _fullAnswer.Closed += (_, _) => _fullAnswer = null;
        _fullAnswer.Show();
    }

    private void Information_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is not AskAiViewModel vm) return;
        Services.AppMessageBox.Show(
            "Reviewed product-help matches can be answered directly without calling the local model. For findings, reviewed guidance runs first. Propose uses a reviewed pattern when one matches; otherwise one Fast local-model request (thinking off), even if Deep Analysis is selected for explanation. Deep Analysis is manually selected for extended reasoning and does not replace Propose. Modes use the selected model; Fast is never silently promoted to Deep. Thinking controls are verified before sending context; incompatible models require a deliberate choice in Settings. Ollama manages acceleration. Performance values describe the completed request, not security quality. Generated-token counts can include private reasoning, not just the displayed answer. Included finding/scan fields and bounded file excerpts are visible under Review included details; uncheck sensitive fields before Ask. Opening prepares context but sends no question. New conversation, Remove context or closing clears the session. Chats are not saved to disk. The model may remain loaded for 10 minutes after a request and consume RAM.\n\n" +
            vm.DocumentationVersion + ".\n\nSource buttons below the answer open the documentation supplied for that question. AI can make mistakes; check those sources.\n\n" +
            "Current status: " + vm.Status,
            "About Ask yAI", icon: System.Windows.MessageBoxImage.Information,
            owner: System.Windows.Window.GetWindow(this));
    }

    public AskAiView()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            for (System.Windows.DependencyObject? parent = this; parent != null;
                 parent = System.Windows.Media.VisualTreeHelper.GetParent(parent))
            {
                if (parent is not ScrollViewer { Name: "MainPageScroll" } scroll) continue;
                _pageScroll = scroll;
                scroll.ScrollChanged += PageScroll_Changed;
                UpdateViewportHeight();
                break;
            }
            if (DataContext is AskAiViewModel vm) await vm.LoadAsync();
        };
        Unloaded += (_, _) =>
        {
            if (_pageScroll != null) _pageScroll.ScrollChanged -= PageScroll_Changed;
            _pageScroll = null;
            if (DataContext is AskAiViewModel vm) vm.AskCommand.Cancel();
        };
    }

    private void ResizeQuestion(double delta)
    {
        // Keep space for the answer and actions, including in smaller windows.
        var maximum = Math.Max(54, Math.Min(360, ActualHeight * 0.45));
        QuestionInput.Height = Math.Clamp(QuestionInput.ActualHeight + delta, 54, maximum);
    }

    private void QuestionResize_DragDelta(object sender, System.Windows.Controls.Primitives.DragDeltaEventArgs e)
        => ResizeQuestion(e.VerticalChange);

    private void QuestionResize_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Up or Key.Down)) return;
        ResizeQuestion(e.Key == Key.Down ? 16 : -16);
        e.Handled = true;
    }

    private async void Question_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.Control || DataContext is not AskAiViewModel vm) return;
        e.Handled = true;
        if (vm.AskCommand.CanExecute(null)) await vm.AskCommand.ExecuteAsync(null);
    }
}
