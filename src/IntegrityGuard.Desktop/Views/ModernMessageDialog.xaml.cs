using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace IntegrityGuard.Desktop.Views;

public partial class ModernMessageDialog : Window
{
    private readonly MessageBoxButton _buttons;

    public ModernMessageDialog(string title, string message, MessageBoxButton button, MessageBoxImage icon)
    {
        InitializeComponent();
        _buttons = button;
        Title = title;
        TitleText.Text = title;
        MessageText.Text = message;
        ApplyIcon(icon);
        ApplyButtons(button);

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                CloseButton_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && OkButton.Visibility == Visibility.Visible)
            {
                OkButton_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
        };
    }

    public MessageBoxResult Result { get; private set; } = MessageBoxResult.None;

    private void ApplyIcon(MessageBoxImage icon)
    {
        if (icon == MessageBoxImage.None)
        {
            IconBadge.Visibility = Visibility.Collapsed;
            return;
        }

        (Brush background, Brush foreground, string glyph) = icon switch
        {
            MessageBoxImage.Error => (BrushFrom("#FEE2E2"), BrushFrom("#DC2626"), "!"),
            MessageBoxImage.Warning => (BrushFrom("#FEF3C7"), BrushFrom("#D97706"), "!"),
            MessageBoxImage.Information => (BrushFrom("#DBEAFE"), BrushFrom("#2563EB"), "i"),
            MessageBoxImage.Question => (BrushFrom("#DBEAFE"), BrushFrom("#2563EB"), "?"),
            _ => (BrushFrom("#F1F5F9"), BrushFrom("#64748B"), "i")
        };

        IconBadge.Background = background;
        IconGlyph.Foreground = foreground;
        IconGlyph.Text = glyph;
        if (glyph == "i")
        {
            IconBadge.Background = Brushes.Transparent;
            IconGlyph.Visibility = Visibility.Collapsed;
            InformationIcon.Visibility = Visibility.Visible;
        }
    }

    private static SolidColorBrush BrushFrom(string hex) =>
        new((Color)ColorConverter.ConvertFromString(hex));

    private void ApplyButtons(MessageBoxButton button)
    {
        switch (button)
        {
            case MessageBoxButton.YesNo:
            case MessageBoxButton.YesNoCancel:
                OkButton.Visibility = Visibility.Collapsed;
                YesButton.Visibility = Visibility.Visible;
                NoButton.Visibility = Visibility.Visible;
                YesButton.Label = "Yes";
                NoButton.Label = "No";
                break;
            case MessageBoxButton.OKCancel:
                OkButton.Visibility = Visibility.Collapsed;
                YesButton.Visibility = Visibility.Visible;
                NoButton.Visibility = Visibility.Visible;
                YesButton.Label = "OK";
                NoButton.Label = "Cancel";
                break;
            default:
                YesButton.Visibility = Visibility.Collapsed;
                NoButton.Visibility = Visibility.Collapsed;
                OkButton.Visibility = Visibility.Visible;
                break;
        }
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        Result = MessageBoxResult.OK;
        Close();
    }

    private void YesButton_Click(object sender, RoutedEventArgs e)
    {
        Result = _buttons == MessageBoxButton.OKCancel ? MessageBoxResult.OK : MessageBoxResult.Yes;
        Close();
    }

    private void NoButton_Click(object sender, RoutedEventArgs e)
    {
        Result = _buttons == MessageBoxButton.OKCancel ? MessageBoxResult.Cancel : MessageBoxResult.No;
        Close();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Result = _buttons == MessageBoxButton.YesNo ? MessageBoxResult.No : MessageBoxResult.Cancel;
        Close();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }
}
