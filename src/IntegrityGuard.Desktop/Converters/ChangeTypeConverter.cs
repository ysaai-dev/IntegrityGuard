using System.Globalization;
using System.Windows.Data;
using IntegrityGuard.Desktop.ViewModels.Pages;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Desktop.Converters;

public sealed class ChangeTypeConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is FileChangeType changeType)
        {
            return DashboardViewModel.GetChangeTypeDisplay(changeType);
        }

        return string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
