using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace IntegrityGuard.Desktop.Controls;

public partial class IconTextButton : UserControl
{
    internal const string DefaultDangerIconSvg = "pack://application:,,,/Assets/remove_folder.svg";

    internal const string DefaultCloseIconSvg = "pack://application:,,,/Assets/close_dialog.svg";

    internal const string DefaultCancelIconSvg = "pack://application:,,,/Assets/cancel_dialog.svg";

    static IconTextButton()
    {
        ToolTipProperty.OverrideMetadata(
            typeof(IconTextButton),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.None, OnHintToolTipChanged));
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(string),
        typeof(IconTextButton),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IconSvgSourceProperty = DependencyProperty.Register(
        nameof(IconSvgSource),
        typeof(string),
        typeof(IconTextButton),
        new PropertyMetadata(null, OnAffordanceIconMetadataChanged));

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(string),
        typeof(IconTextButton),
        new PropertyMetadata(string.Empty, OnAffordanceIconMetadataChanged));

    public static readonly DependencyProperty IconSizeProperty = DependencyProperty.Register(
        nameof(IconSize),
        typeof(double),
        typeof(IconTextButton),
        new PropertyMetadata(11.0));

    public static readonly DependencyProperty LabelFontSizeProperty = DependencyProperty.Register(
        nameof(LabelFontSize),
        typeof(double),
        typeof(IconTextButton),
        new PropertyMetadata(11.0));

    public static readonly DependencyProperty IconForegroundProperty = DependencyProperty.Register(
        nameof(IconForeground),
        typeof(Brush),
        typeof(IconTextButton),
        new PropertyMetadata(Brushes.White));

    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
        nameof(Command),
        typeof(ICommand),
        typeof(IconTextButton),
        new PropertyMetadata(null));

    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
        nameof(CommandParameter),
        typeof(object),
        typeof(IconTextButton),
        new PropertyMetadata(null));

    public static readonly DependencyProperty IsDangerProperty = DependencyProperty.Register(
        nameof(IsDanger),
        typeof(bool),
        typeof(IconTextButton),
        new PropertyMetadata(false, OnAffordanceIconMetadataChanged));

    public static readonly DependencyProperty IsCancelProperty = DependencyProperty.Register(
        nameof(IsCancel),
        typeof(bool),
        typeof(IconTextButton),
        new PropertyMetadata(false, OnDialogButtonFlagChanged));

    public static readonly DependencyProperty IsDefaultProperty = DependencyProperty.Register(
        nameof(IsDefault),
        typeof(bool),
        typeof(IconTextButton),
        new PropertyMetadata(false, OnDialogButtonFlagChanged));

    public static readonly DependencyProperty IsSecondaryProperty = DependencyProperty.Register(
        nameof(IsSecondary),
        typeof(bool),
        typeof(IconTextButton),
        new PropertyMetadata(false));

    public static readonly DependencyProperty IsAccentProperty = DependencyProperty.Register(
        nameof(IsAccent),
        typeof(bool),
        typeof(IconTextButton),
        new PropertyMetadata(false));

    public static readonly DependencyProperty IsCompactProperty = DependencyProperty.Register(
        nameof(IsCompact),
        typeof(bool),
        typeof(IconTextButton),
        new PropertyMetadata(false));

    public static readonly DependencyProperty IconGlyphSizeProperty = DependencyProperty.Register(
        nameof(IconGlyphSize),
        typeof(double),
        typeof(IconTextButton),
        new PropertyMetadata(16.0));

    public static readonly DependencyProperty IsOutlinePrimaryProperty = DependencyProperty.Register(
        nameof(IsOutlinePrimary),
        typeof(bool),
        typeof(IconTextButton),
        new PropertyMetadata(false));

    public IconTextButton()
    {
        InitializeComponent();
        Padding = new Thickness(8, 4, 10, 4);
        IconSize = 12;
        LabelFontSize = 11;
        SyncAffordanceIcons();
        ApplyDialogButtonFlags();
        ActionButton.Click += OnActionButtonClick;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private Window? _hostWindow;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateIconHostVisibility();
        if (!IsCancel)
        {
            return;
        }

        _hostWindow = Window.GetWindow(this);
        if (_hostWindow is not null)
        {
            _hostWindow.PreviewKeyDown += OnHostWindowPreviewKeyDown;
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_hostWindow is not null)
        {
            _hostWindow.PreviewKeyDown -= OnHostWindowPreviewKeyDown;
            _hostWindow = null;
        }
    }

    private void OnHostWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || !IsCancel)
        {
            return;
        }

        ApplyCancelToHostWindow();
        e.Handled = true;
    }

    private void OnActionButtonClick(object sender, RoutedEventArgs e)
    {
        if (IsCancel)
        {
            ApplyCancelToHostWindow();
        }

        RaiseEvent(new RoutedEventArgs(ClickEvent, e.Source));
    }

    private void ApplyCancelToHostWindow()
    {
        if (Window.GetWindow(this) is not Window window)
        {
            return;
        }

        try
        {
            window.DialogResult = false;
        }
        catch (InvalidOperationException)
        {
            window.Close();
        }
    }

    public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(
        nameof(Click),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(IconTextButton));

    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    private static void OnAffordanceIconMetadataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is IconTextButton button)
        {
            button.SyncAffordanceIcons();
        }
    }

    private static void OnDialogButtonFlagChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is IconTextButton button)
        {
            button.ApplyDialogButtonFlags();
        }
    }

    private void ApplyDialogButtonFlags()
    {
        ActionButton.IsDefault = IsDefault;
    }

    private void SyncAffordanceIcons()
    {
        if (IsDanger)
        {
            if (string.IsNullOrEmpty(IconSvgSource))
            {
                SetCurrentValue(IconSvgSourceProperty, DefaultDangerIconSvg);
            }

            UpdateIconHostVisibility();
            return;
        }

        if (IconSvgSource == DefaultDangerIconSvg)
        {
            ClearValue(IconSvgSourceProperty);
        }

        var defaultIcon = IsCloseLabel() ? DefaultCloseIconSvg
            : IsCancelLabel() ? DefaultCancelIconSvg : null;
        if ((string.IsNullOrEmpty(IconSvgSource)
             || IconSvgSource == DefaultCloseIconSvg
             || IconSvgSource == DefaultCancelIconSvg)
            && IconSvgSource != defaultIcon)
        {
            SetCurrentValue(IconSvgSourceProperty, defaultIcon);
        }

        UpdateIconHostVisibility();
    }

    private void UpdateIconHostVisibility()
    {
        IconHost.Visibility = HasAffordanceIcon() ? Visibility.Visible : Visibility.Collapsed;
    }

    private bool HasAffordanceIcon() =>
        !string.IsNullOrWhiteSpace(IconSvgSource) || !string.IsNullOrWhiteSpace(Icon);

    private bool IsCloseLabel() =>
        string.Equals(Label, "Close", StringComparison.OrdinalIgnoreCase);

    private bool IsCancelLabel() =>
        string.Equals(Label, "No", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Label, "Cancel", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Label, "Cancel Scan", StringComparison.OrdinalIgnoreCase);

    private static void OnHintToolTipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not IconTextButton button)
        {
            return;
        }

        button.ActionButton.ToolTip = e.NewValue;
        ToolTipService.SetIsEnabled(button.ActionButton, true);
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

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public double LabelFontSize
    {
        get => (double)GetValue(LabelFontSizeProperty);
        set => SetValue(LabelFontSizeProperty, value);
    }

    public Brush IconForeground
    {
        get => (Brush)GetValue(IconForegroundProperty);
        set => SetValue(IconForegroundProperty, value);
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

    public bool IsDanger
    {
        get => (bool)GetValue(IsDangerProperty);
        set => SetValue(IsDangerProperty, value);
    }

    public bool IsSecondary
    {
        get => (bool)GetValue(IsSecondaryProperty);
        set => SetValue(IsSecondaryProperty, value);
    }

    public bool IsAccent
    {
        get => (bool)GetValue(IsAccentProperty);
        set => SetValue(IsAccentProperty, value);
    }

    public bool IsCompact
    {
        get => (bool)GetValue(IsCompactProperty);
        set => SetValue(IsCompactProperty, value);
    }

    public double IconGlyphSize
    {
        get => (double)GetValue(IconGlyphSizeProperty);
        set => SetValue(IconGlyphSizeProperty, value);
    }

    public bool IsOutlinePrimary
    {
        get => (bool)GetValue(IsOutlinePrimaryProperty);
        set => SetValue(IsOutlinePrimaryProperty, value);
    }

    public bool IsCancel
    {
        get => (bool)GetValue(IsCancelProperty);
        set => SetValue(IsCancelProperty, value);
    }

    public bool IsDefault
    {
        get => (bool)GetValue(IsDefaultProperty);
        set => SetValue(IsDefaultProperty, value);
    }
}
