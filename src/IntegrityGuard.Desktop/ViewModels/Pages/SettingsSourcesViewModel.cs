using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.Views;

namespace IntegrityGuard.Desktop.ViewModels.Pages;

public sealed partial class SettingsSourcesViewModel : ViewModelBase
{
    private readonly ISourceProfileService _sourceProfileService;
    private readonly IGitHubImportService _gitHubImportService;

    public SettingsSourcesViewModel(ISourceProfileService sourceProfileService, IGitHubImportService gitHubImportService)
    {
        _sourceProfileService = sourceProfileService;
        _gitHubImportService = gitHubImportService;
    }

    public ObservableCollection<FtpProfileRowViewModel> FtpProfiles { get; } = [];
    public ObservableCollection<GitHubProfileRowViewModel> GitHubProfiles { get; } = [];

    [ObservableProperty]
    private FtpProfileRowViewModel? _selectedFtpProfile;

    [ObservableProperty]
    private GitHubProfileRowViewModel? _selectedGitHubProfile;

    [ObservableProperty]
    private bool _isBusy;

    public string FtpAddProfileIconSource => AddProfileIconSource;

    public string GitHubAddProfileIconSource => AddProfileIconSource;

    private string AddProfileIconSource =>
        !IsBusy
            ? "pack://application:,,,/Assets/add_white.svg"
            : "pack://application:,,,/Assets/add.svg";

    public bool IsFtpEditSecondary => SelectedFtpProfile is null || IsBusy;

    public bool IsGitHubEditSecondary => SelectedGitHubProfile is null || IsBusy;

    public string FtpEditProfileIconSource =>
        CanEditSelectedFtp()
            ? "pack://application:,,,/Assets/edit_white.svg"
            : "pack://application:,,,/Assets/edit.svg";

    public string GitHubEditProfileIconSource =>
        CanEditSelectedGitHub()
            ? "pack://application:,,,/Assets/edit_white.svg"
            : "pack://application:,,,/Assets/edit.svg";

    public async Task RefreshAsync()
    {
        FtpProfiles.Clear();
        GitHubProfiles.Clear();

        var ftpTask = _sourceProfileService.GetFtpProfilesAsync();
        var githubTask = _sourceProfileService.GetGitHubProfilesAsync();
        await Task.WhenAll(ftpTask, githubTask);

        foreach (var item in await ftpTask)
        {
            FtpProfiles.Add(new FtpProfileRowViewModel(item));
        }

        foreach (var item in await githubTask)
        {
            GitHubProfiles.Add(new GitHubProfileRowViewModel(item));
        }
    }

    [RelayCommand]
    private async Task AddFtpProfileAsync() => await EditFtpProfileAsync(null);

    [RelayCommand(CanExecute = nameof(CanEditSelectedFtp))]
    private async Task EditFtpProfileAsync() => await EditFtpProfileAsync(SelectedFtpProfile?.Id);

    private bool CanEditSelectedFtp() => SelectedFtpProfile is not null && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanDeleteFtp))]
    private async Task DeleteFtpProfileAsync()
    {
        if (SelectedFtpProfile is null)
        {
            return;
        }

        var confirm = AppMessageBox.Show(
            $"Delete FTP profile '{SelectedFtpProfile.Name}'?\n\nLinked sites will keep monitoring but lose this profile assignment.",
            "Delete FTP profile",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (confirm != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _sourceProfileService.DeleteFtpProfileAsync(SelectedFtpProfile.Id);
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Delete FTP profile", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task AddGitHubProfileAsync() => await EditGitHubProfileAsync(null);

    [RelayCommand(CanExecute = nameof(CanEditSelectedGitHub))]
    private async Task EditGitHubProfileAsync() => await EditGitHubProfileAsync(SelectedGitHubProfile?.Id);

    private bool CanEditSelectedGitHub() => SelectedGitHubProfile is not null && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanDeleteGitHub))]
    private async Task DeleteGitHubProfileAsync()
    {
        if (SelectedGitHubProfile is null)
        {
            return;
        }

        var confirm = AppMessageBox.Show(
            $"Delete GitHub profile '{SelectedGitHubProfile.Name}'?",
            "Delete GitHub profile",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (confirm != System.Windows.MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _sourceProfileService.DeleteGitHubProfileAsync(SelectedGitHubProfile.Id);
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Delete GitHub profile", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanDeleteFtp() => SelectedFtpProfile is not null && !IsBusy;
    private bool CanDeleteGitHub() => SelectedGitHubProfile is not null && !IsBusy;

    partial void OnSelectedFtpProfileChanged(FtpProfileRowViewModel? value)
    {
        DeleteFtpProfileCommand.NotifyCanExecuteChanged();
        EditFtpProfileCommand.NotifyCanExecuteChanged();
        NotifyEditChromeChanged(ftp: true, gitHub: false);
    }

    partial void OnSelectedGitHubProfileChanged(GitHubProfileRowViewModel? value)
    {
        DeleteGitHubProfileCommand.NotifyCanExecuteChanged();
        EditGitHubProfileCommand.NotifyCanExecuteChanged();
        NotifyEditChromeChanged(ftp: false, gitHub: true);
    }

    partial void OnIsBusyChanged(bool value)
    {
        DeleteFtpProfileCommand.NotifyCanExecuteChanged();
        DeleteGitHubProfileCommand.NotifyCanExecuteChanged();
        EditFtpProfileCommand.NotifyCanExecuteChanged();
        EditGitHubProfileCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(FtpAddProfileIconSource));
        OnPropertyChanged(nameof(GitHubAddProfileIconSource));
        NotifyEditChromeChanged(ftp: true, gitHub: true);
    }

    private void NotifyEditChromeChanged(bool ftp, bool gitHub)
    {
        if (ftp)
        {
            OnPropertyChanged(nameof(IsFtpEditSecondary));
            OnPropertyChanged(nameof(FtpEditProfileIconSource));
        }

        if (gitHub)
        {
            OnPropertyChanged(nameof(IsGitHubEditSecondary));
            OnPropertyChanged(nameof(GitHubEditProfileIconSource));
        }
    }

    private async Task EditFtpProfileAsync(Guid? id)
    {
        var dialog = new FtpProfileEditorDialog(_sourceProfileService, id)
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };

        if (dialog.ShowDialog() == true)
        {
            await RefreshAsync();
        }
    }

    private async Task EditGitHubProfileAsync(Guid? id)
    {
        var dialog = new GitHubProfileEditorDialog(_sourceProfileService, id, _gitHubImportService)
        {
            Owner = DialogOwnerHelper.GetDefaultOwner()
        };

        if (dialog.ShowDialog() == true)
        {
            await RefreshAsync();
        }
    }
}

public sealed class FtpProfileRowViewModel(FtpProfileListItem item)
{
    public Guid Id { get; } = item.Id;
    public string Name { get; } = item.Name;
    public string Host { get; } = item.Host;
    public string Username { get; } = item.Username;
    public int LinkedSiteCount { get; } = item.LinkedSiteCount;
    public string Summary => $"{Host} \u00B7 {Username} \u00B7 {LinkedSiteCount} site(s)";
}

public sealed class GitHubProfileRowViewModel(GitHubProfileListItem item)
{
    public Guid Id { get; } = item.Id;
    public string Name { get; } = item.Name;
    public string RepositoryUrl { get; } = item.RepositoryUrl;
    public string Branch { get; } = item.Branch;
    public int LinkedSiteCount { get; } = item.LinkedSiteCount;
    public string Summary => $"{RepositoryUrl} ({Branch}) \u00B7 {LinkedSiteCount} site(s)";
}
