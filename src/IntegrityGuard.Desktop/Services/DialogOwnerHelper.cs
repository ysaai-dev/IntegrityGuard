using System.Windows;
using IntegrityGuard.Desktop.Views;

namespace IntegrityGuard.Desktop.Services;

public static class DialogOwnerHelper
{
    public static Window? GetDefaultOwner() => ResolveOwner(exclude: null);

    /// <summary>
    /// Same as <see cref="GetDefaultOwner"/>, but falls back to <see cref="System.Windows.Application.MainWindow"/>
    /// when no visible owner is resolved (e.g. during startup). Use when a non-null owner is required.
    /// </summary>
    public static Window GetDialogOwner()
    {
        var owner = GetDefaultOwner() ?? System.Windows.Application.Current?.MainWindow;
        if (owner is null)
        {
            throw new InvalidOperationException("No window is available to own a dialog.");
        }

        return owner;
    }

    public static void ApplyOwner(Window dialog, Window? preferredOwner = null)
    {
        var owner = preferredOwner ?? ResolveOwner(exclude: dialog);
        if (owner is null || ReferenceEquals(owner, dialog))
        {
            return;
        }

        if (!CanBeDialogOwner(owner))
        {
            return;
        }

        dialog.Owner = owner;
    }

    private static Window? ResolveOwner(Window? exclude)
    {
        var app = System.Windows.Application.Current;
        if (app is null)
        {
            return null;
        }

        var shell = app.Windows.OfType<MainWindow>().FirstOrDefault(CanBeDialogOwner);
        if (shell is not null && !ReferenceEquals(shell, exclude))
        {
            return shell;
        }

        foreach (Window window in app.Windows)
        {
            if (ReferenceEquals(window, exclude))
            {
                continue;
            }

            if (window is ModernMessageDialog or StartupSplashWindow)
            {
                continue;
            }

            if (CanBeDialogOwner(window))
            {
                return window;
            }
        }

        return null;
    }

    private static bool CanBeDialogOwner(Window window) =>
        window is { IsLoaded: true, IsVisible: true };
}
