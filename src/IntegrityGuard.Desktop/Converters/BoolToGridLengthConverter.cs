using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace IntegrityGuard.Desktop.Converters;

public sealed class BoolToGridLengthConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var visible = value is true;
        if (!visible)
        {
            return new GridLength(0);
        }

        var width = 110.0;
        if (parameter is string text && double.TryParse(text, NumberStyles.Any, culture, out var parsed))
        {
            width = parsed;
        }

        return new GridLength(width);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
