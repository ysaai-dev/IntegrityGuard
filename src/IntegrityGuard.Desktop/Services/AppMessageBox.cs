using System.Windows;
using IntegrityGuard.Desktop.Views;

namespace IntegrityGuard.Desktop.Services;

public static class AppMessageBox
{
    public static MessageBoxResult Show(
        string message,
        string title,
        MessageBoxButton button = MessageBoxButton.OK,
        MessageBoxImage icon = MessageBoxImage.None,
        Window? owner = null)
    {
        var dialog = new ModernMessageDialog(title, message, button, icon);
        DialogOwnerHelper.ApplyOwner(dialog, owner);

        dialog.ShowDialog();
        return dialog.Result;
    }

    /// <summary>Two named actions; closing the dialog returns Cancel so dismissing never selects an action.</summary>
    public static MessageBoxResult Choose(
        string message,
        string title,
        string yesLabel,
        string noLabel,
        MessageBoxImage icon = MessageBoxImage.Warning,
        Window? owner = null)
    {
        var dialog = new ModernMessageDialog(title, message, MessageBoxButton.YesNoCancel, icon);
        dialog.YesButton.Label = yesLabel;
        dialog.NoButton.Label = noLabel;
        DialogOwnerHelper.ApplyOwner(dialog, owner);

        dialog.ShowDialog();
        return dialog.Result;
    }
}
