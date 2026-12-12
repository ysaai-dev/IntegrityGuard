using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Desktop.ViewModels;

public sealed partial class GridPaginationViewModel : ObservableObject
{
    public IReadOnlyList<int> PageSizeOptions { get; } = PaginationDefaults.GridPageSizeOptions;

    [ObservableProperty]
    private int _pageSize = PaginationDefaults.GridPageSize;

    [ObservableProperty]
    private int _pageIndex;

    [ObservableProperty]
    private int _totalCount;

    public int TotalPages => TotalCount == 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public int PageNumberDisplay => TotalCount == 0 ? 0 : Math.Min(PageIndex + 1, TotalPages);

    public string RangeDisplay =>
        TotalCount == 0
            ? "No rows"
            : $"Showing {RangeStart:N0}–{RangeEnd:N0} of {TotalCount:N0}";

    public int RangeStart => TotalCount == 0 ? 0 : PageIndex * PageSize + 1;

    public int RangeEnd => TotalCount == 0 ? 0 : Math.Min(TotalCount, (PageIndex + 1) * PageSize);

    public bool IsPagerVisible => TotalCount > 0;

    public event Action? PageChanged;

    partial void OnPageIndexChanged(int value)
    {
        NotifyPagerDisplayProperties();
        PageChanged?.Invoke();
    }

    partial void OnPageSizeChanged(int value)
    {
        if (PageIndex != 0)
        {
            PageIndex = 0;
        }
        else
        {
            NotifyPagerDisplayProperties();
            PageChanged?.Invoke();
        }
    }

    partial void OnTotalCountChanged(int value) => NotifyPagerDisplayProperties();

    public void SetTotalCount(int totalCount)
    {
        TotalCount = totalCount;
        var maxPage = Math.Max(0, TotalPages - 1);
        if (PageIndex > maxPage)
        {
            PageIndex = maxPage;
        }
        else
        {
            NotifyPagerDisplayProperties();
        }
    }

    public void PrepareForNewFilter()
    {
        if (PageIndex != 0)
        {
            PageIndex = 0;
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void GoFirstPage() => PageIndex = 0;

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void GoPreviousPage() => PageIndex = Math.Max(0, PageIndex - 1);

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void GoNextPage() => PageIndex = Math.Min(TotalPages - 1, PageIndex + 1);

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void GoLastPage() => PageIndex = Math.Max(0, TotalPages - 1);

    private bool CanGoPrevious => PageIndex > 0;

    private bool CanGoNext => TotalCount > 0 && PageIndex < TotalPages - 1;

    private void NotifyPagerDisplayProperties()
    {
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(PageNumberDisplay));
        OnPropertyChanged(nameof(RangeDisplay));
        OnPropertyChanged(nameof(RangeStart));
        OnPropertyChanged(nameof(RangeEnd));
        OnPropertyChanged(nameof(IsPagerVisible));
        GoFirstPageCommand.NotifyCanExecuteChanged();
        GoPreviousPageCommand.NotifyCanExecuteChanged();
        GoNextPageCommand.NotifyCanExecuteChanged();
        GoLastPageCommand.NotifyCanExecuteChanged();
    }
}
