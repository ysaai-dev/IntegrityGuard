using System.Globalization;
using System.Windows.Data;

namespace IntegrityGuard.Desktop.Converters;

public sealed class NavigationKeyEqualsConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Length < 2)
        {
            return false;
        }

        var key = values[0]?.ToString();
        var selected = values[1]?.ToString();
        return string.Equals(key, selected, StringComparison.Ordinal);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
