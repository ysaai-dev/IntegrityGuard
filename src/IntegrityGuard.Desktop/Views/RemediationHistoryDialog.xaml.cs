using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.ViewModels;
using IntegrityGuard.Infrastructure.Services.Remediation;
using IntegrityGuard.Reporting;
using Microsoft.Win32;

namespace IntegrityGuard.Desktop.Views;

public partial class RemediationHistoryDialog : Window
{
    private readonly IReadOnlyList<RemediationHistoryListItem> _items;
    private readonly ObservableCollection<RemediationHistoryListItem> _pagedItems = [];
    private readonly GridPaginationViewModel _historyPager = new();
    private readonly IFolderExplorerService _folderExplorerService;
    private readonly IPathSafetyService _pathSafetyService;
    private readonly IReportLauncherService _reportLauncherService;

    public RemediationHistoryDialog(
        IReadOnlyList<RemediationHistoryListItem> items,
        IFolderExplorerService folderExplorerService,
        IPathSafetyService pathSafetyService,
        IReportLauncherService reportLauncherService)
    {
        _items = items;
        _folderExplorerService = folderExplorerService;
        _pathSafetyService = pathSafetyService;
        _reportLauncherService = reportLauncherService;
        InitializeComponent();
        _historyPager.PageChanged += ApplyHistoryPage;
        HistoryPager.DataContext = _historyPager;
        HistoryGrid.ItemsSource = _pagedItems;
        ApplyHistoryPage();
        HistoryGrid.SelectionChanged += HistoryGrid_SelectionChanged;
        var hasItems = items.Count > 0;
        ExportPdfButton.IsEnabled = hasItems;
        ExportExcelButton.IsEnabled = hasItems;
        if (hasItems)
        {
            HistoryGrid.SelectedIndex = 0;
        }
        else
        {
            SetDetailContent("No fix attempts recorded yet.", string.Empty);
            RevealButton.IsEnabled = false;
        }
    }

    private void HistoryGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ChangePreviewText.Text = string.Empty;
        ChangePreviewText.Visibility = Visibility.Collapsed;
        ViewChangesButton.IsEnabled = SelectedItem?.CanViewChange == true;
        var recheck = SelectedItem?.RecheckDisplay;
        RecheckText.Text = recheck is null ? string.Empty : $"Recheck: {recheck}";
        RecheckText.Visibility = recheck is null ? Visibility.Collapsed : Visibility.Visible;
        if (HistoryGrid.SelectedItem is not RemediationHistoryListItem item)
        {
            SetDetailContent(string.Empty, string.Empty);
            RevealButton.IsEnabled = false;
            return;
        }

        var backup = string.IsNullOrWhiteSpace(item.BackupDirectory)
            ? "Backup: (none)"
            : $"Backup: {item.BackupDirectory}";
        SetDetailContent(item.Message, $"{backup} · By {item.AppliedBy}");

        RevealButton.IsEnabled = TryResolveFullPath(item, out _)
            || (!string.IsNullOrWhiteSpace(item.BackupDirectory) && Directory.Exists(item.BackupDirectory));
    }

    private bool TryResolveFullPath(RemediationHistoryListItem item, out string fullPath)
    {
        fullPath = string.Empty;
        if (!item.CanOpenFile)
        {
            return false;
        }

        try
        {
            fullPath = _pathSafetyService.GetSafeFullPath(item.TargetRootPath!, item.RelativePath);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private RemediationHistoryListItem? SelectedItem =>
        HistoryGrid.SelectedItem as RemediationHistoryListItem;

    private async void ViewChanges_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedItem is not { CanViewChange: true } item) return;
        ViewChangesButton.IsEnabled = false;
        SelectedFixDetails.IsExpanded = true;
        ChangePreviewText.Text = "Loading change preview…";
        ChangePreviewText.Visibility = Visibility.Visible;

        var preview = await Task.Run(() => RemediationChangePreview.Read(item, _pathSafetyService));
        if (SelectedItem != item) return;
        ChangePreviewText.Text = preview;
        ViewChangesButton.IsEnabled = true;
    }

    private void SetDetailContent(string message, string meta)
    {
        DetailMessageText.Text = message;
        DetailMetaText.Text = meta;
        DetailMetaText.Visibility = string.IsNullOrWhiteSpace(meta)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void Reveal_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedItem is null)
        {
            return;
        }

        if (TryResolveFullPath(SelectedItem, out var fullPath))
        {
            try
            {
                _folderExplorerService.RevealFile(fullPath);
                return;
            }
            catch (Exception ex)
            {
                AppMessageBox.Show(ex.Message, "Reveal in Explorer", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        if (!string.IsNullOrWhiteSpace(SelectedItem.BackupDirectory) && Directory.Exists(SelectedItem.BackupDirectory))
        {
            try
            {
                _folderExplorerService.OpenFolder(SelectedItem.BackupDirectory);
                return;
            }
            catch (Exception ex)
            {
                AppMessageBox.Show(ex.Message, "Reveal in Explorer", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        AppMessageBox.Show("File path is not available for this history entry.", "Reveal in Explorer",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ExportPdf_Click(object sender, RoutedEventArgs e)
    {
        if (_items.Count == 0)
        {
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export applied fix history (PDF)",
            Filter = "PDF (*.pdf)|*.pdf",
            FileName = $"applied_fix_history_{DateTime.Now:yyyyMMdd_HHmmss}.pdf",
            AddExtension = true,
            DefaultExt = ".pdf"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var pdf = RemediationHistoryExportBuilder.BuildPdf(_items, DateTime.UtcNow);
            File.WriteAllBytes(dialog.FileName, pdf);
            _reportLauncherService.OpenReport(dialog.FileName);
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Export PDF", MessageBoxButton.OK, MessageBoxImage.Warning, owner: this);
        }
    }

    private void ExportExcel_Click(object sender, RoutedEventArgs e)
    {
        if (_items.Count == 0)
        {
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export applied fix history (Excel)",
            Filter = "CSV for Excel (*.csv)|*.csv|All files (*.*)|*.*",
            FileName = $"applied_fix_history_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
            AddExtension = true,
            DefaultExt = ".csv"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var csv = RemediationHistoryExportBuilder.BuildCsv(_items);
            File.WriteAllText(dialog.FileName, csv, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            _reportLauncherService.OpenReport(dialog.FileName);
        }
        catch (Exception ex)
        {
            AppMessageBox.Show(ex.Message, "Export Excel", MessageBoxButton.OK, MessageBoxImage.Warning, owner: this);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void ApplyHistoryPage() =>
        GridPaginationApplier.Apply(_pagedItems, _items.ToList(), _historyPager);
}
