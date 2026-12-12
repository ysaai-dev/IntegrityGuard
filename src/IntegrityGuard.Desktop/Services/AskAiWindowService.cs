using System.Windows;
using IntegrityGuard.Desktop.ViewModels.Pages;
using IntegrityGuard.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrityGuard.Desktop.Services;

/// <summary>One modeless assistant window; opening it leaves the current desktop page intact.</summary>
public sealed class AskAiWindowService(IServiceProvider services)
{
    public void ShowFinding(IntegrityGuard.Application.Interfaces.AiFindingContext context, string? root = null, string? path = null, int? line = null, Func<Task<string>>? scanDiff = null,Guid? findingId=null,Func<Task>? refreshFindings=null, string? initialQuestion = null, bool showReviewedExplanation = false)
    {
        if (_window?.DataContext is AskAiViewModel { IsBusy: true })
        {
            AppMessageBox.Show("Cancel the current Ask yAI answer before attaching a different snapshot.", "Ask yAI");
            return;
        }
        // Replace both the session and bound input state before activating an existing
        // window. Earlier product chat must never become the finding question.
        if (_window?.DataContext is AskAiViewModel previous) previous.ResetConversation();
        var vm = services.GetRequiredService<AskAiViewModel>();
        var preparation = vm.PrepareContextAsync(context, root, path, line, scanDiff,findingId,refreshFindings);
        if (initialQuestion != null) vm.Question = initialQuestion;
        if (showReviewedExplanation) vm.DeepOutputTokenLimit = 1024;
        if (_window != null) _window.DataContext = vm;
        ShowCore(vm);
        if (showReviewedExplanation && vm.AskCommand.CanExecute(null))
            _ = vm.AskCommand.ExecuteAsync(null);
        _ = vm.LoadAsync();
        _ = preparation;
    }
    private AskAiWindow? _window;

    public void Show() => ShowCore();

    private void ShowCore(AskAiViewModel? initialContext = null)
    {
        if (_window is { } existing)
        {
            if (existing.WindowState == WindowState.Minimized) existing.WindowState = WindowState.Normal;
            existing.Show();
            existing.Activate();
            return;
        }

        var window = new AskAiWindow { DataContext = initialContext ?? services.GetRequiredService<AskAiViewModel>() };
        _window = window;
        var main = System.Windows.Application.Current.MainWindow;
        // No Owner: users can minimize or arrange either window independently.
        void MainClosed(object? sender, EventArgs args) => window.Close();
        if (main != null) main.Closed += MainClosed;
        window.Closed += (_, _) =>
        {
            if (window.DataContext is AskAiViewModel vm) { vm.AskCommand.Cancel(); vm.ResetConversation(); }
            if (main != null) main.Closed -= MainClosed;
            _window = null;
        };
        window.Show();
    }
}
