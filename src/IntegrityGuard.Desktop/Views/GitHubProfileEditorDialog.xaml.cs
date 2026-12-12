using System.Windows;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Services;

namespace IntegrityGuard.Desktop.Views;

public partial class GitHubProfileEditorDialog : Window
{
    private readonly ISourceProfileService _sourceProfileService;
    private readonly Guid? _profileId;
    private bool _hasSavedToken;
    private readonly IGitHubImportService _gitHubImportService;

    public GitHubProfileEditorDialog(ISourceProfileService sourceProfileService, Guid? profileId, IGitHubImportService gitHubImportService)
    {
        InitializeComponent();
        _sourceProfileService = sourceProfileService;
        _profileId = profileId;
        _gitHubImportService = gitHubImportService;
        Closed += (_, _) => TokenBox.Clear();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!_profileId.HasValue)
        {
            Title = "New GitHub profile";
            return;
        }

        Title = "Edit GitHub profile";
        var details = await _sourceProfileService.GetGitHubProfileAsync(_profileId.Value);
        if (details is null)
        {
            return;
        }

        NameTextBox.Text = details.Name;
        RepositoryUrlTextBox.Text = details.RepositoryUrl;
        BranchTextBox.Text = details.Branch;
        AccessModeComboBox.SelectedIndex = details.IsPrivate ? 1 : 0;
        _hasSavedToken = details.HasAccessToken;
        UpdateTokenStatus();
        ExclusionsTextBox.Text = string.Join(Environment.NewLine, details.DownloadExclusions);
    }

    private void AccessMode_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (TokenPanel is null) return;
        TokenPanel.Visibility = AccessModeComboBox.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
        if (AccessModeComboBox.SelectedIndex == 0) TokenBox.Clear();
        UpdateTokenStatus();
        if (ConnectionStatusText is not null) ConnectionStatusText.Text = "";
    }
    private void ConnectionChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    { if (ConnectionStatusText is not null) ConnectionStatusText.Text = ""; }
    private void TokenChanged(object sender, RoutedEventArgs e)
    {
        if (ConnectionStatusText is not null) ConnectionStatusText.Text = "";
        UpdateTokenStatus();
    }

    private void UpdateTokenStatus()
    {
        if (TokenStatusText is null || TokenBox is null || TokenHintText is null) return;
        var pending = !string.IsNullOrWhiteSpace(TokenBox.Password);
        TokenStatusText.Text = pending
            ? (_hasSavedToken ? "Replacement — not saved" : "New token — not saved")
            : (_hasSavedToken ? "Token saved" : "No token saved");
        var saved = _hasSavedToken && !pending;
        TokenStatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(
            saved ? (byte)22 : (byte)154, saved ? (byte)101 : (byte)52, saved ? (byte)52 : (byte)18));
        TokenStatusBadge.Background = new System.Windows.Media.SolidColorBrush(saved
            ? System.Windows.Media.Color.FromRgb(240, 253, 244)
            : System.Windows.Media.Color.FromRgb(255, 247, 237));
        TokenHintText.Text = pending
            ? "Select Save to store this token securely. Requires repository access and Contents: Read permission."
            : _hasSavedToken
                ? "Your encrypted token is saved for this Windows account. The field stays empty for privacy. Leave blank to keep it, or enter a replacement. Saved status does not verify GitHub access; use Test connection."
                : "Enter a fine-grained token for this repository with Contents: Read permission. It will be encrypted for your Windows account when you save.";
    }
    private async void Test_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            IsEnabled = false;
            ConnectionStatusText.Text = "Checking GitHub access...";
            ConnectionStatusText.Text = await _gitHubImportService.TestConnectionAsync(new GitHubImportRequest
            {
                RepositoryUrl = RepositoryUrlTextBox.Text.Trim(), Branch = BranchTextBox.Text.Trim(), LocalRootPath = "",
                IsPrivate = AccessModeComboBox.SelectedIndex == 1, AccessToken = TokenBox.Password, CredentialProfileId = _profileId
            });
        }
        catch (Exception ex) { ConnectionStatusText.Text = ex.Message; }
        finally { IsEnabled = true; }
    }

    private void TokenHelp_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
    {
        e.Handled = true;
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            AppMessageBox.Show("Unable to open your browser. In GitHub, open Settings > Developer settings > Personal access tokens > Fine-grained tokens. Select your repository and Contents: Read-only.", "GitHub token help", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var exclusions = ExclusionsTextBox.Text
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            await _sourceProfileService.SaveGitHubProfileAsync(new SaveGitHubProfileRequest
            {
                Id = _profileId,
                IsPrivate = AccessModeComboBox.SelectedIndex == 1,
                AccessToken = TokenBox.Password,
                Name = NameTextBox.Text,
                RepositoryUrl = RepositoryUrlTextBox.Text,
                Branch = BranchTextBox.Text,
                DownloadExclusions = exclusions
            });

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "GitHub profile", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
