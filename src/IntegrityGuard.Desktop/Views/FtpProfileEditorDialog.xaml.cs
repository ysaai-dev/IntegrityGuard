using System.Windows;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Services;

namespace IntegrityGuard.Desktop.Views;

public partial class FtpProfileEditorDialog : Window
{
    private readonly ISourceProfileService _sourceProfileService;
    private Guid? _profileId;

    public FtpProfileEditorDialog(ISourceProfileService sourceProfileService, Guid? profileId)
    {
        InitializeComponent();
        _sourceProfileService = sourceProfileService;
        _profileId = profileId;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!_profileId.HasValue)
        {
            Title = "New FTP profile";
            ExclusionsTextBox.Text = FtpDownloadDefaults.ImageExclusions;
            return;
        }

        Title = "Edit FTP profile";
        var details = await _sourceProfileService.GetFtpProfileAsync(_profileId.Value);
        if (details is null)
        {
            return;
        }

        NameTextBox.Text = details.Name;
        HostTextBox.Text = details.Host;
        PortTextBox.Text = details.Port.ToString();
        UsernameTextBox.Text = details.Username;
        PassiveCheckBox.IsChecked = details.UsePassive;
        FtpsCheckBox.IsChecked = details.UseFtps;
        ExclusionsTextBox.Text = string.Join(Environment.NewLine, details.DownloadExclusions);
        PasswordLabel.Text = details.HasStoredPassword
            ? "Password (leave blank to keep stored password)"
            : "Password";
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        SaveButton.IsEnabled = false;
        try
        {
            if (!int.TryParse(PortTextBox.Text, out var port))
            {
                throw new InvalidOperationException("Enter a valid port.");
            }

            var exclusions = ExclusionsTextBox.Text
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var password = PasswordBox.Password;
            var saveForAgent = SaveForAgentCheckBox.IsChecked == true;
            if (saveForAgent && string.IsNullOrEmpty(password))
                throw new InvalidOperationException("Re-enter the FTP password to save it for the Windows Agent.");

            var profile = await _sourceProfileService.SaveFtpProfileAsync(new SaveFtpProfileRequest
            {
                Id = _profileId,
                Name = NameTextBox.Text,
                Host = HostTextBox.Text,
                Port = port,
                Username = UsernameTextBox.Text,
                Password = string.IsNullOrEmpty(password) ? null : password,
                UsePassive = PassiveCheckBox.IsChecked == true,
                UseFtps = FtpsCheckBox.IsChecked == true,
                DownloadExclusions = exclusions
            });
            _profileId = profile.Id;
            if (saveForAgent)
            {
                try { await AgentSettingsControl.SaveAgentFtpPasswordAsync(profile.Id, profile.AgentCredentialBinding, password); }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or System.Security.Cryptography.CryptographicException)
                {
                    AppMessageBox.Show("The FTP profile was saved for Desktop. Windows Agent access was not saved. Approve the administrator prompt and try again.",
                        "FTP profile", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "FTP profile", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { SaveButton.IsEnabled = true; }
    }
}
