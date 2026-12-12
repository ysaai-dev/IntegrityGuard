using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace IntegrityGuard.Desktop.Controls;

/// <summary>Full text for clipped cells, including grids with custom cell styles.</summary>
public static class GridCellToolTipBehavior
{
    private static readonly DependencyProperty GeneratedTipProperty = DependencyProperty.RegisterAttached("GeneratedTip", typeof(ToolTip), typeof(GridCellToolTipBehavior));
    private static bool _registered;
    public static void Register()
    {
        if (_registered) return;
        _registered = true;
        foreach (var type in new[] { typeof(DataGridCell), typeof(DataGridColumnHeader) })
        {
            EventManager.RegisterClassHandler(type, Mouse.MouseEnterEvent, new MouseEventHandler(OnEnter), true);
            EventManager.RegisterClassHandler(type, ToolTipService.ToolTipOpeningEvent, new ToolTipEventHandler(OnOpening), true);
        }
    }
    private static void OnEnter(object sender, MouseEventArgs e) => Update((FrameworkElement)sender);
    private static void OnOpening(object sender, ToolTipEventArgs e)
    {
        var owner = (FrameworkElement)sender;
        if (!ReferenceEquals(e.OriginalSource, owner)) return;
        if (owner.GetValue(GeneratedTipProperty) is ToolTip && !Update(owner)) e.Handled = true;
    }
    private static bool Update(FrameworkElement owner)
    {
        var generated = owner.GetValue(GeneratedTipProperty) as ToolTip;
        // Explicit cell tooltips and interactive controls retain their own help.
        if (owner.ToolTip is not null && !ReferenceEquals(owner.ToolTip, generated)) return false;
        var children = Descendants(owner).ToList();
        var texts = children.OfType<TextBlock>().Where(t => t.IsVisible && !string.IsNullOrWhiteSpace(t.Text)
            && !t.FontFamily.Source.Contains("MDL2", StringComparison.OrdinalIgnoreCase)).ToList();
        if (children.Any(c => c is ButtonBase or ComboBox or PasswordBox) || !texts.Any(t => IsClipped(t, owner)))
        {
            if (generated is not null && ReferenceEquals(owner.ToolTip, generated)) owner.ClearValue(FrameworkElement.ToolTipProperty);
            owner.ClearValue(GeneratedTipProperty);
            return false;
        }
        var text = string.Join(Environment.NewLine, texts.Select(t => t.Text).Distinct());
        var tip = generated ?? new ToolTip { MaxWidth = 560, MaxHeight = 400 };
        tip.Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            MaxHeight = 360,
            Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 520 }
        };
        owner.SetValue(GeneratedTipProperty, tip);
        owner.ToolTip = tip;
        // Respect an explicitly configured hover duration.
        if (owner.ReadLocalValue(ToolTipService.ShowDurationProperty) == DependencyProperty.UnsetValue)
            ToolTipService.SetShowDuration(owner, 60000);
        return true;
    }
    private static bool IsClipped(TextBlock text, FrameworkElement owner)
    {
        if (text.ActualWidth <= 0 || text.ActualHeight <= 0) return false;
        var formatted = new FormattedText(text.Text, CultureInfo.CurrentUICulture, text.FlowDirection,
            new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch), text.FontSize,
            text.Foreground ?? Brushes.Black, VisualTreeHelper.GetDpi(text).PixelsPerDip);
        var width = Math.Max(1, Math.Min(text.ActualWidth, owner.ActualWidth) - text.Padding.Left - text.Padding.Right);
        if (text.TextWrapping != TextWrapping.NoWrap) formatted.MaxTextWidth = width;
        if (formatted.WidthIncludingTrailingWhitespace > width + 1 || formatted.Height > text.ActualHeight + 1) return true;
        try
        {
            var bounds = text.TransformToAncestor(owner).TransformBounds(new Rect(0, 0, text.ActualWidth, text.ActualHeight));
            return bounds.Right > owner.ActualWidth + 1 || bounds.Bottom > owner.ActualHeight + 1;
        }
        catch (InvalidOperationException) { return false; }
    }
    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (var nested in Descendants(child)) yield return nested;
        }
    }
}
