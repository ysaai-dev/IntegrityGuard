using System.Windows;
using System.Windows.Controls;

namespace IntegrityGuard.Desktop.Controls;

/// <summary>
/// Small info glyph for menus and toolbars. Pair with <see cref="ToolTip"/> on the parent item.
/// </summary>
public partial class InlineHintIcon : UserControl
{
    public static readonly DependencyProperty IsOnDarkBackgroundProperty = DependencyProperty.Register(
        nameof(IsOnDarkBackground),
        typeof(bool),
        typeof(InlineHintIcon),
        new PropertyMetadata(false));

    public bool IsOnDarkBackground
    {
        get => (bool)GetValue(IsOnDarkBackgroundProperty);
        set => SetValue(IsOnDarkBackgroundProperty, value);
    }

    public InlineHintIcon()
    {
        InitializeComponent();
    }
}
