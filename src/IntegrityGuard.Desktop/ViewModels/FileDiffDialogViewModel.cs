using System.Collections.ObjectModel;
using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.ViewModels;

public sealed partial class FileDiffDialogViewModel : ViewModelBase
{
    private readonly IFileDiffService _fileDiffService;
    private IReadOnlyList<int> _changeAnchors = [];
    private int _anchorPointer;

    public FileDiffDialogViewModel(IFileDiffService fileDiffService)
    {
        _fileDiffService = fileDiffService;
    }

    public ObservableCollection<FileDiffLineViewModel> Lines { get; } = [];

    [ObservableProperty]
    private string _title = "File diff";

    [ObservableProperty]
    private string _subtitle = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _hasTextDiff;

    [ObservableProperty]
    private bool _showInfoBanner;

    [ObservableProperty]
    private bool _canNavigateChanges;

    [ObservableProperty]
    private string _changeNavigationLabel = string.Empty;

    [ObservableProperty]
    private int _focusedLineIndex = -1;

    public async Task LoadAsync(Guid fileChangeId)
    {
        await LoadInternalAsync(() => _fileDiffService.GetDiffAsync(fileChangeId));
    }

    public Task LoadComparisonAsync(Guid monitoredTargetId, Guid baselineId, IntegrityComparisonEntry entry)
        => LoadInternalAsync(() => _fileDiffService.GetComparisonDiffAsync(monitoredTargetId, baselineId, entry));

    private async Task LoadInternalAsync(Func<Task<FileDiffResult>> loadResult)
    {
        Lines.Clear();
        HasTextDiff = false;
        ShowInfoBanner = false;
        CanNavigateChanges = false;
        ChangeNavigationLabel = string.Empty;
        FocusedLineIndex = -1;

        try
        {
            var result = await loadResult();
            Title = $"File Changes — {result.RelativePath}";
            Subtitle = $"{result.TargetName} · {DashboardViewModel.GetChangeTypeDisplay(result.ChangeType)}";
            if (result.ChangeType == Domain.Enums.FileChangeType.Renamed && !string.IsNullOrEmpty(result.PreviousRelativePath))
            {
                Subtitle += $" · {result.PreviousRelativePath} → {result.RelativePath}";
            }

            if (result.ContentKind != FileDiffContentKind.Text)
            {
                StatusMessage = result.Message ?? "Diff is not available for this file.";
                AppendHashFooter(result);
                return;
            }

            HasTextDiff = true;
            if (!string.IsNullOrWhiteSpace(result.Message))
            {
                ShowInfoBanner = true;
                StatusMessage = result.Message;
            }
            foreach (var line in result.Lines)
            {
                Lines.Add(new FileDiffLineViewModel(line));
            }

            _changeAnchors = result.ChangeAnchorIndices;
            _anchorPointer = 0;
            CanNavigateChanges = _changeAnchors.Count > 0;
            UpdateChangeNavigationLabel();

            if (CanNavigateChanges)
            {
                FocusedLineIndex = _changeAnchors[0];
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    [RelayCommand(CanExecute = nameof(CanNavigateChanges))]
    private void NextChange()
    {
        if (_changeAnchors.Count == 0)
        {
            return;
        }

        _anchorPointer = (_anchorPointer + 1) % _changeAnchors.Count;
        FocusedLineIndex = _changeAnchors[_anchorPointer];
        UpdateChangeNavigationLabel();
    }

    [RelayCommand(CanExecute = nameof(CanNavigateChanges))]
    private void PreviousChange()
    {
        if (_changeAnchors.Count == 0)
        {
            return;
        }

        _anchorPointer = (_anchorPointer - 1 + _changeAnchors.Count) % _changeAnchors.Count;
        FocusedLineIndex = _changeAnchors[_anchorPointer];
        UpdateChangeNavigationLabel();
    }

    partial void OnCanNavigateChangesChanged(bool value)
    {
        NextChangeCommand.NotifyCanExecuteChanged();
        PreviousChangeCommand.NotifyCanExecuteChanged();
    }

    private void UpdateChangeNavigationLabel()
    {
        ChangeNavigationLabel = _changeAnchors.Count == 0
            ? string.Empty
            : $"Change {_anchorPointer + 1} of {_changeAnchors.Count}";
    }

    private void AppendHashFooter(FileDiffResult result)
    {
        if (!string.IsNullOrEmpty(result.BaselineHash) || !string.IsNullOrEmpty(result.CurrentHash))
        {
            StatusMessage += Environment.NewLine + Environment.NewLine
                + $"Baseline hash: {result.BaselineHash ?? "—"}{Environment.NewLine}"
                + $"Current hash: {result.CurrentHash ?? "—"}";
        }
    }
}

public sealed class FileDiffLineViewModel
{
    public FileDiffLineViewModel(FileDiffLine line)
    {
        OldLineNumber = line.OldLineNumber;
        NewLineNumber = line.NewLineNumber;
        LineType = line.LineType;
        Text = line.Text;
    }

    public int? OldLineNumber { get; }
    public int? NewLineNumber { get; }
    public FileDiffLineType LineType { get; }
    public string Text { get; }

    public string OldLineDisplay => OldLineNumber?.ToString() ?? string.Empty;
    public string NewLineDisplay => NewLineNumber?.ToString() ?? string.Empty;
}
