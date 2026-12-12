using System.Windows;
using System.Windows.Controls;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Services;

namespace IntegrityGuard.Desktop.Views;

public partial class TargetSourceLinksDialog : Window
{
    private readonly ISourceProfileService _sourceProfileService;
    private readonly Guid _targetId;
    private readonly string _targetName;

    public TargetSourceLinksDialog(ISourceProfileService sourceProfileService, Guid targetId, string targetName)
    {
        InitializeComponent();
        _sourceProfileService = sourceProfileService;
        _targetId = targetId;
        _targetName = targetName;
        SiteTitleText.Text = $"Site: {targetName}";
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var ftpProfiles = await _sourceProfileService.GetFtpProfilesAsync();
        var gitHubProfiles = await _sourceProfileService.GetGitHubProfilesAsync();

        FtpProfileCombo.ItemsSource = PrependNone(ftpProfiles.Select(p => new ProfilePickItem(p.Id, p.Name)).ToList());
        GitHubProfileCombo.ItemsSource = PrependNone(gitHubProfiles.Select(p => new ProfilePickItem(p.Id, p.Name)).ToList());

        var links = await _sourceProfileService.GetTargetSourceLinksAsync(_targetId);
        if (links is null)
        {
            return;
        }

        FtpRemotePathTextBox.Text = links.FtpRemoteRootPath ?? string.Empty;
        SelectProfile(FtpProfileCombo, links.FtpProfileId);
        SelectProfile(GitHubProfileCombo, links.GitHubProfileId);
    }

    private static List<ProfilePickItem> PrependNone(List<ProfilePickItem> items)
    {
        items.Insert(0, new ProfilePickItem(null, "(None)"));
        return items;
    }

    private static void SelectProfile(ComboBox combo, Guid? id)
    {
        if (!id.HasValue)
        {
            combo.SelectedIndex = 0;
            return;
        }

        combo.SelectedItem = combo.Items.Cast<ProfilePickItem>().FirstOrDefault(i => i.Id == id) ?? combo.Items[0];
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var ftpId = (FtpProfileCombo.SelectedItem as ProfilePickItem)?.Id;
            var gitHubId = (GitHubProfileCombo.SelectedItem as ProfilePickItem)?.Id;

            await _sourceProfileService.UpdateTargetSourceLinksAsync(new UpdateMonitoredTargetSourceLinksRequest
            {
                MonitoredTargetId = _targetId,
                FtpProfileId = ftpId,
                FtpRemoteRootPath = FtpRemotePathTextBox.Text,
                GitHubProfileId = gitHubId
            });

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Link source profiles", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private sealed record ProfilePickItem(Guid? Id, string Name);
}
