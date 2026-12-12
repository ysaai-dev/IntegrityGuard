using System.Globalization;
using System.Windows.Data;
using IntegrityGuard.Desktop.ViewModels.Pages;

namespace IntegrityGuard.Desktop.Converters;

public sealed class RestoreResultsFilterConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is RestoreResultsFilter filter ? GetDisplay(filter) : value ?? string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    public static string GetDisplay(RestoreResultsFilter filter) => filter switch
    {
        RestoreResultsFilter.ChangesOnly => "Changes only",
        RestoreResultsFilter.Added => "Added",
        RestoreResultsFilter.Modified => "Modified",
        RestoreResultsFilter.Deleted => "Deleted",
        RestoreResultsFilter.Renamed => "Renamed",
        RestoreResultsFilter.Permissions => "Permissions",
        _ => "All files"
    };
}
