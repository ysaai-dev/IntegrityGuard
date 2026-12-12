using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace IntegrityGuard.Desktop.Controls;

public partial class PageHelpButton : UserControl
{
    public const string DefaultIconSvg = "pack://application:,,,/Assets/information.svg";

    public static readonly DependencyProperty IconSvgSourceProperty = DependencyProperty.Register(
        nameof(IconSvgSource),
        typeof(string),
        typeof(PageHelpButton),
        new PropertyMetadata(DefaultIconSvg));

    public static readonly DependencyProperty HelpToolTipProperty = DependencyProperty.Register(
        nameof(HelpToolTip),
        typeof(string),
        typeof(PageHelpButton),
        new PropertyMetadata("Open help for this page"));

    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
        nameof(Command),
        typeof(ICommand),
        typeof(PageHelpButton),
        new PropertyMetadata(null));

    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
        nameof(CommandParameter),
        typeof(object),
        typeof(PageHelpButton),
        new PropertyMetadata(null));

    public PageHelpButton()
    {
        InitializeComponent();
    }

    public string IconSvgSource
    {
        get => (string)GetValue(IconSvgSourceProperty);
        set => SetValue(IconSvgSourceProperty, value);
    }

    public string HelpToolTip
    {
        get => (string)GetValue(HelpToolTipProperty);
        set => SetValue(HelpToolTipProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }
}
