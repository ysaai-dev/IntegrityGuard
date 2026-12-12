using System.Collections.ObjectModel;
using IntegrityGuard.Desktop.ViewModels;

namespace IntegrityGuard.Desktop.Helpers;

public static class GridPaginationApplier
{
    public static void Apply<T>(
        ObservableCollection<T> target,
        IReadOnlyList<T> source,
        GridPaginationViewModel pager)
    {
        pager.SetTotalCount(source.Count);
        target.Clear();

        if (source.Count == 0)
        {
            return;
        }

        var skip = pager.PageIndex * pager.PageSize;
        if (skip >= source.Count)
        {
            return;
        }

        foreach (var item in source.Skip(skip).Take(pager.PageSize))
        {
            target.Add(item);
        }
    }
}
