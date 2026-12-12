using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Infrastructure.Services;
using System.Security.Principal;
using System.Text.Json;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class SettingsEmailViewModel(IEmailSettingsStore store, IJobEmailNotificationService notifications,
    Microsoft.Extensions.Options.IOptions<IntegrityGuard.Application.Options.IntegrityGuardOptions> appOptions) : ViewModelBase
{
    [ObservableProperty] private EmailNotificationSettings _settings = new();
    [ObservableProperty] private string _statusMessage = "Email notifications are off until configured and saved.";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _portText = "587";
    public bool IsEditable => !IsBusy;
    public string PendingPassword { private get; set; } = "";
    public event Action? ClearPassword;
    public string PasswordStatus => Settings.HasPassword ? "Password saved. Leave blank to keep it." : "No password saved.";
    public async Task LoadAsync(bool force = false)
    {
        if (IsBusy && !force) return;
        try
        {
            Settings = await Task.Run(store.Load);
            PortText = Settings.Port.ToString();
            OnPropertyChanged(nameof(PasswordStatus));
        }
        catch (NotSupportedException)
        {
            Settings = new(); PortText = "587"; OnPropertyChanged(nameof(PasswordStatus));
            StatusMessage = "The saved email provider is no longer supported. Configure SMTP and save before sending. Existing provider authorization is not revoked by this change.";
        }
        catch { StatusMessage = "Email settings could not be loaded for this Windows account. Ask the administrator who configured email to review access."; }
    }
    partial void OnIsBusyChanged(bool value)
    { SaveCommand.NotifyCanExecuteChanged(); SendTestCommand.NotifyCanExecuteChanged(); OnPropertyChanged(nameof(IsEditable)); }
    private bool CanEdit() => !IsBusy;
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task SaveAsync()
    {
        IsBusy = true;
        try
        {
            var candidate = JsonSerializer.Deserialize<EmailNotificationSettings>(JsonSerializer.Serialize(Settings))!;
            if (!int.TryParse(PortText, out var port)) throw new ArgumentException("Enter a numeric SMTP port, usually 587.");
            candidate.Port = port; candidate.Host = candidate.Host.Trim(); candidate.Username = candidate.Username.Trim();
            candidate.Sender = candidate.Sender.Trim(); candidate.Recipients = candidate.Recipients.Trim();
            if (!string.IsNullOrEmpty(PendingPassword)) candidate.ProtectedPassword = EmailSettingsStore.ProtectPassword(PendingPassword);
            if (string.IsNullOrWhiteSpace(candidate.Username)) candidate.ProtectedPassword = null;
            candidate.ReaderSid = WindowsIdentity.GetCurrent().User!.Value;
            EmailSettingsStore.Validate(candidate);
            await AgentSettingsControl.SaveEmailAsync(candidate, appOptions.Value.DataDirectory);
            PendingPassword = ""; ClearPassword?.Invoke();
            await LoadAsync(force: true);
            StatusMessage = "SMTP settings saved. Use Send test email to verify delivery. Agent uses saved settings on its next job.";
        }
        catch (Exception ex) { StatusMessage = "Could not save email settings: " + ex.Message; }
        finally { IsBusy = false; }
    }
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task SendTestAsync()
    {
        IsBusy = true;
        StatusMessage = "Sending a test using saved SMTP settings (up to 30 seconds)...";
        try
        {
            await notifications.SendTestAsync();
            StatusMessage = "Test email accepted by the SMTP server. Check the recipient inbox and spam folder.";
        }
        catch (NotSupportedException) { StatusMessage = "Configure and save SMTP settings first. The previously saved email provider is no longer supported."; }
        catch (System.Net.Mail.SmtpException ex) { StatusMessage = $"SMTP test failed ({ex.StatusCode}). Check server, STARTTLS port, sender permissions, and password/app password. Port 465 is not supported."; }
        catch { StatusMessage = "Test email failed. Save valid SMTP settings first; check network access, server, STARTTLS port, credentials, and recipient addresses."; }
        finally { IsBusy = false; }
    }
}
