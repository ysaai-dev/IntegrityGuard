using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace IntegrityGuard.Desktop.Converters;

public sealed class NavSidebarWidthConverter : IValueConverter
{
    public double ExpandedWidth { get; set; } = 240;

    public double CollapsedWidth { get; set; } = 72;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var expanded = value is true;
        return new GridLength(expanded ? ExpandedWidth : CollapsedWidth);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
