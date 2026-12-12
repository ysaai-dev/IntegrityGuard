using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Desktop.Converters;

public sealed class FileDiffLineBackgroundConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not FileDiffLineType lineType)
        {
            return Brushes.Transparent;
        }

        return lineType switch
        {
            FileDiffLineType.Inserted => new SolidColorBrush(Color.FromRgb(220, 252, 231)),
            FileDiffLineType.Deleted => new SolidColorBrush(Color.FromRgb(254, 226, 226)),
            FileDiffLineType.Modified => new SolidColorBrush(Color.FromRgb(254, 243, 199)),
            _ => Brushes.Transparent
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
