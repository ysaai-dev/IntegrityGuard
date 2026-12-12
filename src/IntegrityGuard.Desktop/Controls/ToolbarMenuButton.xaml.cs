using System.Windows;
using System.Windows.Controls;

namespace IntegrityGuard.Desktop.Controls;

public partial class ToolbarMenuButton : UserControl
{
    static ToolbarMenuButton()
    {
        ToolTipProperty.OverrideMetadata(
            typeof(ToolbarMenuButton),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.None, OnToolTipChanged));
    }

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(ToolbarMenuButton), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon), typeof(string), typeof(ToolbarMenuButton), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconSvgSourceProperty = DependencyProperty.Register(
        nameof(IconSvgSource), typeof(string), typeof(ToolbarMenuButton), new PropertyMetadata(null));

    public static readonly DependencyProperty IsPrimaryProperty = DependencyProperty.Register(
        nameof(IsPrimary), typeof(bool), typeof(ToolbarMenuButton), new PropertyMetadata(false));

    public static readonly DependencyProperty IsOutlinePrimaryProperty = DependencyProperty.Register(
        nameof(IsOutlinePrimary), typeof(bool), typeof(ToolbarMenuButton), new PropertyMetadata(false));

    public static readonly DependencyProperty IsSecondaryProperty = DependencyProperty.Register(
        nameof(IsSecondary), typeof(bool), typeof(ToolbarMenuButton), new PropertyMetadata(false));

    public static readonly DependencyProperty ShowChevronProperty = DependencyProperty.Register(
        nameof(ShowChevron), typeof(bool), typeof(ToolbarMenuButton), new PropertyMetadata(true));

    public static readonly DependencyProperty DropdownMinWidthProperty = DependencyProperty.Register(
        nameof(DropdownMinWidth), typeof(double), typeof(ToolbarMenuButton), new PropertyMetadata(280.0));

    public static readonly DependencyProperty DropdownContentProperty = DependencyProperty.Register(
        nameof(DropdownContent), typeof(object), typeof(ToolbarMenuButton), new PropertyMetadata(null));

    public ToolbarMenuButton()
    {
        InitializeComponent();
        ApplyToolTipToToggle();
    }

    private static void OnToolTipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToolbarMenuButton button)
        {
            button.ApplyToolTipToToggle();
        }
    }

    private void ApplyToolTipToToggle()
    {
        if (MenuToggle is null)
        {
            return;
        }

        MenuToggle.ToolTip = ToolTip;
        ToolTipService.SetIsEnabled(MenuToggle, ToolTip is not null);
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string Icon
    {
        get => (string)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public string? IconSvgSource
    {
        get => (string?)GetValue(IconSvgSourceProperty);
        set => SetValue(IconSvgSourceProperty, value);
    }

    public bool IsPrimary
    {
        get => (bool)GetValue(IsPrimaryProperty);
        set => SetValue(IsPrimaryProperty, value);
    }

    public bool IsOutlinePrimary
    {
        get => (bool)GetValue(IsOutlinePrimaryProperty);
        set => SetValue(IsOutlinePrimaryProperty, value);
    }

    public bool IsSecondary
    {
        get => (bool)GetValue(IsSecondaryProperty);
        set => SetValue(IsSecondaryProperty, value);
    }

    public bool ShowChevron
    {
        get => (bool)GetValue(ShowChevronProperty);
        set => SetValue(ShowChevronProperty, value);
    }

    public double DropdownMinWidth
    {
        get => (double)GetValue(DropdownMinWidthProperty);
        set => SetValue(DropdownMinWidthProperty, value);
    }

    public object? DropdownContent
    {
        get => GetValue(DropdownContentProperty);
        set => SetValue(DropdownContentProperty, value);
    }

    public void CloseMenu() => MenuToggle.IsChecked = false;
}
