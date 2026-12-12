using System.Windows;
using System.Windows.Controls;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Services;
using IntegrityGuard.Desktop.Services;

namespace IntegrityGuard.Desktop.Views;

public partial class GitHubImportDialog : Window
{
    private readonly IGitHubImportService _gitHubImportService;
    private readonly IFolderPickerService _folderPickerService;
    private readonly ISourceProfileService? _sourceProfileService;

    public GitHubImportDialog(
        IGitHubImportService gitHubImportService,
        IFolderPickerService folderPickerService,
        ISourceProfileService? sourceProfileService = null)
    {
        InitializeComponent();
        _gitHubImportService = gitHubImportService;
        _folderPickerService = folderPickerService;
        _sourceProfileService = sourceProfileService;
        Loaded += async (_, _) => await LoadProfilesAsync();
        Closed += (_, _) => TokenBox.Clear();
    }

    public AddMonitoredTargetRequest? Result { get; private set; }

    private GitHubProfileDetails? _loadedProfile;
    public Guid? SelectedGitHubProfileId => _loadedProfile is not null
        && RepositoryUrlTextBox.Text.Trim().Equals(_loadedProfile.RepositoryUrl.Trim(), StringComparison.OrdinalIgnoreCase)
        && (AccessModeComboBox.SelectedIndex == 1) == _loadedProfile.IsPrivate
        ? _loadedProfile.Id : null;

    private async Task LoadProfilesAsync()
    {
        if (_sourceProfileService is null)
        {
            GitHubProfileComboBox.Visibility = Visibility.Collapsed;
            return;
        }

        var profiles = await _sourceProfileService.GetGitHubProfilesAsync();
        var items = new List<ProfilePickItem>
        {
            new(null, "(Enter repository manually)")
        };
        items.AddRange(profiles.Select(p => new ProfilePickItem(p.Id, p.Name)));
        GitHubProfileComboBox.ItemsSource = items;
        GitHubProfileComboBox.SelectedIndex = 0;
    }

    private async void GitHubProfileComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_sourceProfileService is null || GitHubProfileComboBox.SelectedItem is not ProfilePickItem pick || pick.Id is null)
        {
            _loadedProfile = null;
            UpdateTokenPresentation();
            TokenHintText.Text = "For this import only. To remember a token securely, create a private GitHub profile under Settings > Sources. Grant Contents: Read access to this repository.";
            TokenBox.Clear();
            AccessModeComboBox.SelectedIndex = 0;
            return;
        }

        var details = await _sourceProfileService.GetGitHubProfileAsync(pick.Id.Value);
        if (details is null)
        {
            return;
        }

        if ((GitHubProfileComboBox.SelectedItem as ProfilePickItem)?.Id != pick.Id) return;
        _loadedProfile = details;
        TokenBox.Clear();
        AccessModeComboBox.SelectedIndex = details.IsPrivate ? 1 : 0;
        TokenHintText.Text = details.HasAccessToken ? "Token saved in this profile. Leave blank to use it, or enter a token for this import only." : "Enter a token with Contents: Read access. It is used only for this import.";
        RepositoryUrlTextBox.Text = details.RepositoryUrl;
        BranchTextBox.Text = details.Branch;
        DownloadExclusionsTextBox.Text = string.Join(Environment.NewLine, details.DownloadExclusions);
        UpdateTokenPresentation();
        if (string.IsNullOrWhiteSpace(MonitorNameTextBox.Text))
        {
            TrySuggestNameFromUrl();
        }
    }

    private sealed record ProfilePickItem(Guid? Id, string Name);

    private void TokenHelp_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
    {
        e.Handled = true;
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            AppMessageBox.Show("In GitHub, open Settings > Developer settings > Personal access tokens > Fine-grained tokens. Select your repository and Contents: Read-only.", "GitHub token help", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void BrowseLocal_Click(object sender, RoutedEventArgs e)
    {
        var selected = _folderPickerService.PickFolder(LocalPathTextBox.Text);
        if (!string.IsNullOrWhiteSpace(selected))
        {
            LocalPathTextBox.Text = selected;
            TrySuggestNameFromUrl();
        }
    }

    private async void ImportAndAdd_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(LocalPathTextBox.Text))
        {
            AppMessageBox.Show("Choose a local folder.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(MonitorNameTextBox.Text))
        {
            TrySuggestNameFromUrl();
        }

        if (string.IsNullOrWhiteSpace(MonitorNameTextBox.Text))
        {
            AppMessageBox.Show("Enter a monitored folder name.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var exclusions = DownloadExclusionsTextBox.Text
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        try
        {
            StatusText.Text = "Importing from GitHub...";
            IsEnabled = false;

            var importResult = await _gitHubImportService.ImportAsync(
                new GitHubImportRequest
                {
                    IsPrivate = AccessModeComboBox.SelectedIndex == 1,
                    AccessToken = TokenBox.Password,
                    CredentialProfileId = _loadedProfile?.Id,
                    RepositoryUrl = RepositoryUrlTextBox.Text.Trim(),
                    Branch = BranchTextBox.Text.Trim(),
                    LocalRootPath = LocalPathTextBox.Text.Trim(),
                    DownloadExclusions = exclusions
                },
                new Progress<GitHubImportProgress>(p =>
                {
                    StatusText.Text = p.FilesCopied > 0
                        ? $"{p.Status} ({p.FilesCopied} files)"
                        : p.Status ?? "Working...";
                }));

            Result = new AddMonitoredTargetRequest
            {
                Name = MonitorNameTextBox.Text.Trim(),
                RootPath = importResult.LocalRootPath,
                UseDefaultExclusions = true,
                AdditionalExclusions = []
            };

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
            AppMessageBox.Show(ex.Message, "GitHub Import", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsEnabled = true;
        }
    }

    private void AccessMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TokenPanel is null) return;
        TokenPanel.Visibility = AccessModeComboBox.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
        if (AccessModeComboBox.SelectedIndex == 0) TokenBox.Clear();
        UpdateTokenPresentation();
        if (ConnectionStatusText is not null) ConnectionStatusText.Text = "";
    }
    private void UpdateTokenPresentation()
    {
        if (SavedTokenNotice is null || TokenEntryExpander is null || ProfileConnectionNote is null) return;
        var fromProfile = _loadedProfile is not null;
        RepositoryUrlTextBox.IsReadOnly = fromProfile;
        BranchTextBox.IsReadOnly = false;
        AccessModeComboBox.IsEnabled = !fromProfile;
        ProfileConnectionNote.Visibility = fromProfile ? Visibility.Visible : Visibility.Collapsed;
        TokenEntryExpander.Visibility = fromProfile && _loadedProfile!.HasAccessToken ? Visibility.Collapsed : Visibility.Visible;
        var saved = _loadedProfile?.HasAccessToken == true && _loadedProfile.IsPrivate;
        SavedTokenNotice.Visibility = saved ? Visibility.Visible : Visibility.Collapsed;
        TokenEntryExpander.Header = saved ? "Use a different token for this import (optional)" : "GitHub access token";
        TokenEntryExpander.IsExpanded = !saved;
        if (saved) TokenHintText.Text = "Leave empty to use the saved profile token. Any token entered here is used only for this import; it does not replace the profile token.";
    }

    private void ConnectionChanged(object sender, TextChangedEventArgs e)
    { if (ConnectionStatusText is not null) ConnectionStatusText.Text = ""; }
    private void TokenChanged(object sender, RoutedEventArgs e)
    { if (ConnectionStatusText is not null) ConnectionStatusText.Text = ""; }
    private async void Test_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            IsEnabled = false; ConnectionStatusText.Text = "Checking GitHub access...";
            ConnectionStatusText.Text = await _gitHubImportService.TestConnectionAsync(new GitHubImportRequest
            {
                RepositoryUrl = RepositoryUrlTextBox.Text.Trim(), Branch = BranchTextBox.Text.Trim(), LocalRootPath = "",
                IsPrivate = AccessModeComboBox.SelectedIndex == 1, AccessToken = TokenBox.Password, CredentialProfileId = _loadedProfile?.Id
            });
        }
        catch (Exception ex) { ConnectionStatusText.Text = ex.Message; }
        finally { IsEnabled = true; }
    }

    private void TrySuggestNameFromUrl()
    {
        if (!string.IsNullOrWhiteSpace(MonitorNameTextBox.Text))
        {
            return;
        }

        try
        {
            var (_, repo) = GitHubUrlParser.ParseRepositoryUrl(RepositoryUrlTextBox.Text);
            MonitorNameTextBox.Text = repo;
        }
        catch
        {
            // Ignore until URL is valid.
        }
    }
}
