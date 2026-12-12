using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace IntegrityGuard.Desktop.Converters;

public sealed class AllTrueToVisibilityConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length == 0)
        {
            return Visibility.Collapsed;
        }

        foreach (var value in values)
        {
            if (value is not true)
            {
                return Visibility.Collapsed;
            }
        }

        return Visibility.Visible;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
