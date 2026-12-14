using System.IO;
using System.Windows;
using System.Windows.Controls;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Services;
using IntegrityGuard.Desktop.Services;

namespace IntegrityGuard.Desktop.Views;

public partial class FtpDownloadDialog : Window
{
    private readonly IFtpSyncService _ftpSyncService;
    private readonly IFolderPickerService _folderPickerService;
    private readonly ISourceProfileService? _sourceProfileService;
    private readonly FtpSyncToMonitoredTargetOptions? _syncTarget;

    private FtpConnectionSettings? _connection;
    private string _currentRemotePath = "/";
    private string? _selectedRemoteRoot;
    private List<ProfilePickItem> _profileItems = [];
    private bool _isBusy;
    private bool _applyingProfile;
    private bool _initializingProfiles;
    private bool _profileIsUnchanged;
    private string? _automaticName;

    public FtpDownloadDialog(
        IFtpSyncService ftpSyncService,
        IFolderPickerService folderPickerService,
        ISourceProfileService? sourceProfileService = null,
        FtpSyncToMonitoredTargetOptions? syncTarget = null)
    {
        InitializeComponent();
        _ftpSyncService = ftpSyncService;
        _folderPickerService = folderPickerService;
        _sourceProfileService = sourceProfileService;
        _syncTarget = syncTarget;
        if (_syncTarget is null)
            DownloadExclusionsTextBox.Text = FtpDownloadDefaults.ImageExclusions;
        DownloadExclusionsExpander.IsExpanded = _syncTarget is null;

        if (_sourceProfileService is null)
        {
            ProfilePanel.Visibility = Visibility.Collapsed;
        }

        if (_syncTarget is not null)
        {
            Title = $"Sync from FTP — {_syncTarget.TargetDisplayName}";
            HeaderText.Text = $"Sync from FTP into “{_syncTarget.TargetDisplayName}”";
            SyncHintText.Visibility = Visibility.Visible;
            LocalPathTextBox.Text = Path.GetFullPath(_syncTarget.LocalRootPath);
            BrowseLocalButton.Visibility = Visibility.Collapsed;
            AfterDownloadPanel.Visibility = Visibility.Collapsed;
            PrimaryActionButton.Label = "Download to monitored folder";
        }

        Loaded += async (_, _) =>
        {
            MaxHeight = SystemParameters.WorkArea.Height - 24;
            MaxWidth = SystemParameters.WorkArea.Width - 24;
            await InitializeProfilesAsync();
        };
    }

    public AddMonitoredTargetRequest? Result { get; private set; }

    public FtpDownloadResult? SyncResult { get; private set; }

    public Guid? SelectedFtpProfileId => _profileIsUnchanged ? (ProfileComboBox.SelectedItem as ProfilePickItem)?.Id : null;

    public string? LastRemoteRoot => _selectedRemoteRoot;

    private async Task InitializeProfilesAsync()
    {
        UpdateActions();
        if (_sourceProfileService is null) return;
        SetBusy(true);
        try
        {
            _initializingProfiles = true;
            var profiles = await _sourceProfileService.GetFtpProfilesAsync();
            _profileItems = [new ProfilePickItem(null, "Enter connection manually"), .. profiles.Select(p => new ProfilePickItem(p.Id, p.Name))];
            ProfileComboBox.ItemsSource = _profileItems;
            var resolved = _syncTarget is null ? null : await _sourceProfileService.ResolveFtpForTargetAsync(_syncTarget.MonitoredTargetId);
            ProfileComboBox.SelectedItem = _profileItems.FirstOrDefault(p => resolved?.ProfileId is Guid id && p.Id == id) ?? _profileItems[0];
            _initializingProfiles = false;
            await ApplySelectedProfileAsync();
            if (!string.IsNullOrWhiteSpace(resolved?.RemoteRootPath))
                _currentRemotePath = FtpPathHelper.NormalizeRemotePath(resolved.RemoteRootPath);
        }
        catch (Exception ex) { StatusText.Text = $"Could not load profiles: {ex.Message}"; }
        finally { _initializingProfiles = false; SetBusy(false); }
    }

    private async void ProfileComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializingProfiles) return;
        try { await ApplySelectedProfileAsync(); }
        catch (Exception ex) { ConnectionStatusText.Text = ex.Message; }
    }

    private async Task ApplySelectedProfileAsync()
    {
        InvalidateConnection();
        ConnectionExpander.IsExpanded = true;
        if (_sourceProfileService is null || ProfileComboBox.SelectedItem is not ProfilePickItem { Id: Guid id })
        {
            if (_syncTarget is null)
                DownloadExclusionsTextBox.Text = FtpDownloadDefaults.ImageExclusions;
            return;
        }
        SetBusy(true);
        try
        {
            var settings = await _sourceProfileService.GetFtpConnectionSettingsAsync(id);
            var details = await _sourceProfileService.GetFtpProfileAsync(id);
            if (details is null) return;
            _applyingProfile = true;
            HostTextBox.Text = settings.Host; PortTextBox.Text = settings.Port.ToString();
            UsernameTextBox.Text = settings.Username; PasswordBox.Password = settings.Password;
            PassiveModeCheckBox.IsChecked = settings.UsePassive; FtpsCheckBox.IsChecked = settings.UseFtps;
            DownloadExclusionsTextBox.Text = string.Join(Environment.NewLine, details.DownloadExclusions);
            ConnectionExpander.IsExpanded = false;
            ConnectionStatusText.Text = $"Profile: {details.Name} · {settings.Host}. Select Connect to browse.";
            _profileIsUnchanged = true;
        }
        finally { _applyingProfile = false; SetBusy(false); }
    }

    private void ConnectionEdited(object sender, RoutedEventArgs e)
    {
        // XAML can raise field events before the other named controls exist.
        if (_applyingProfile || PrimaryActionButton is null) return;
        InvalidateConnection();
        ConnectionStatusText.Text = "Connection details changed. Select Connect to verify.";
    }

    private void InvalidateConnection()
    {
        _profileIsUnchanged = false;
        _connection = null;
        _selectedRemoteRoot = null;
        _currentRemotePath = "/";
        RemotePathText.Text = "/";
        RemoteEntriesList.ItemsSource = null;
        RemoteSourceHintText.Text = "Download source: connect to choose a remote folder.";
        UpdateActions();
    }

    private void SetBusy(bool busy)
    {
        _isBusy = busy;
        FormPanel.IsEnabled = !busy;
        UpdateActions();
    }

    private void UpdateActions()
    {
        PrimaryActionButton.IsEnabled = !_isBusy && _connection is not null && !string.IsNullOrWhiteSpace(_selectedRemoteRoot);
        RemoteUpButton.IsEnabled = !_isBusy && _connection is not null && _currentRemotePath != "/";
        RemoteRefreshButton.IsEnabled = !_isBusy && _connection is not null;
    }

    private async void Connect_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy) return;
        SetBusy(true);
        try
        {
            StatusText.Text = "";
            var settings = BuildConnectionSettings();
            _connection = null;
            _selectedRemoteRoot = null;
            ConnectionStatusText.Text = "Connecting…";
            await _ftpSyncService.TestConnectionAsync(settings);
            _connection = settings;
            ConnectionStatusText.Text = $"Connected to {settings.Host}. Open the folder to download.";
            await LoadRemoteListingAsync();
        }
        catch (Exception ex)
        {
            _connection = null; _selectedRemoteRoot = null;
            ConnectionStatusText.Text = ex.Message;
            AppMessageBox.Show(ex.Message, "FTP connection", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { SetBusy(false); }
    }

    private async Task BrowseRemoteAsync(string path)
    {
        if (_isBusy || _connection is null) return;
        SetBusy(true);
        try { await LoadRemoteListingAsync(path); }
        finally { SetBusy(false); }
    }

    private async void RefreshRemote_Click(object sender, RoutedEventArgs e) => await BrowseRemoteAsync(_currentRemotePath);
    private async void RemoteUp_Click(object sender, RoutedEventArgs e) => await BrowseRemoteAsync(FtpPathHelper.GetParentPath(_currentRemotePath));

    private async void RemoteEntriesList_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (RemoteEntriesList.SelectedItem is FtpRemoteEntry { IsDirectory: true } entry)
            await BrowseRemoteAsync(entry.FullPath);
    }
    private void BrowseLocal_Click(object sender, RoutedEventArgs e)
    {
        if (_syncTarget is not null)
        {
            return;
        }

        var selected = _folderPickerService.PickFolder(LocalPathTextBox.Text);
        if (!string.IsNullOrWhiteSpace(selected))
        {
            LocalPathTextBox.Text = selected;
        }
    }

    private async void PrimaryAction_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy) return;
        if (_connection is null)
        {
            AppMessageBox.Show("Connect to the FTP server first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(_selectedRemoteRoot))
        {
            AppMessageBox.Show("Connect and open the remote folder you want to download.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(LocalPathTextBox.Text))
        {
            AppMessageBox.Show("Choose a local folder to download into.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var localRoot = Path.GetFullPath(LocalPathTextBox.Text.Trim());

        if (_syncTarget is not null)
        {
            var expectedRoot = Path.GetFullPath(_syncTarget.LocalRootPath);
            if (!string.Equals(localRoot, expectedRoot, StringComparison.OrdinalIgnoreCase))
            {
                AppMessageBox.Show(
                    $"Local path must stay the monitored folder:\n{expectedRoot}",
                    "Sync from FTP",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }
        }
        else if (string.IsNullOrWhiteSpace(MonitorNameTextBox.Text))
        {
            AppMessageBox.Show("Enter a display name for the monitored folder.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var downloadExclusions = ParseLines(DownloadExclusionsTextBox.Text);
        var monitorExclusions = ParseLines(MonitorExclusionsTextBox.Text);
        var profileId = SelectedFtpProfileId;
        var remoteRoot = _selectedRemoteRoot;

        SetBusy(true);
        using var modalScope = new OwnerModalScope(this);
        var progressWindow = new FtpOperationProgressWindow { Owner = this };
        progressWindow.Show();

        try
        {
            StatusText.Text = "Downloading...";
            var downloadResult = await _ftpSyncService.DownloadAsync(
                new FtpDownloadRequest
                {
                    Connection = _connection,
                    RemoteRootPath = remoteRoot,
                    LocalRootPath = localRoot,
                    DownloadExclusions = downloadExclusions
                },
                progressWindow.Progress,
                progressWindow.CancellationToken);

            if (_syncTarget is not null)
            {
                SyncResult = downloadResult;
            }
            else
            {
                Result = new AddMonitoredTargetRequest
                {
                    Name = MonitorNameTextBox.Text.Trim(),
                    RootPath = downloadResult.LocalRootPath,
                    StoreBaselineCopies = true,
                    UseDefaultExclusions = true,
                    AdditionalExclusions = monitorExclusions,
                    FtpProfileId = profileId,
                    FtpRemoteRootPath = profileId.HasValue ? remoteRoot : null
                };
            }

            DialogResult = true;
            Close();
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "Download cancelled.";
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
            AppMessageBox.Show(ex.Message, "FTP Download", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            progressWindow.Close();
            SetBusy(false);
        }
    }

    private async Task LoadRemoteListingAsync(string? path = null)
    {
        if (_connection is null)
        {
            return;
        }

        try
        {
            var candidate = FtpPathHelper.NormalizeRemotePath(path ?? _currentRemotePath);
            var entries = await _ftpSyncService.ListDirectoryAsync(_connection, candidate);
            // Commit navigation and source only after listing succeeds.
            _currentRemotePath = candidate;
            _selectedRemoteRoot = candidate;
            RemotePathText.Text = candidate;
            RemoteSourceHintText.Text = $"Download source: {candidate} (including subfolders)";
            RemoteEntriesList.ItemsSource = entries.OrderByDescending(e => e.IsDirectory).ThenBy(e => e.Name).ToList();
            StatusText.Text = "Ready. No separate source confirmation is needed.";
            if (_syncTarget is null && (string.IsNullOrWhiteSpace(MonitorNameTextBox.Text) || MonitorNameTextBox.Text == _automaticName))
            {
                _automaticName = candidate.TrimEnd('/').Split('/').LastOrDefault(p => p.Length > 0) ?? "FTP Site";
                MonitorNameTextBox.Text = _automaticName;
            }
            UpdateActions();
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
            AppMessageBox.Show(ex.Message, "FTP Browse", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private FtpConnectionSettings BuildConnectionSettings()
    {
        if (string.IsNullOrWhiteSpace(HostTextBox.Text))
        {
            throw new InvalidOperationException("Enter the FTP host.");
        }

        if (string.IsNullOrWhiteSpace(UsernameTextBox.Text))
        {
            throw new InvalidOperationException("Enter the FTP username.");
        }

        if (!int.TryParse(PortTextBox.Text, out var port) || port is < 1 or > 65535)
        {
            throw new InvalidOperationException("Enter a valid port (1–65535).");
        }

        return new FtpConnectionSettings
        {
            Host = HostTextBox.Text.Trim(),
            Port = port,
            Username = UsernameTextBox.Text.Trim(),
            Password = PasswordBox.Password,
            UsePassive = PassiveModeCheckBox.IsChecked == true,
            UseFtps = FtpsCheckBox.IsChecked == true
        };
    }

    private static List<string> ParseLines(string text) =>
        text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private sealed record ProfilePickItem(Guid? Id, string Name);
}


