using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace IntegrityGuard.Desktop.Helpers;

/// <summary>
/// Viewport-aware navigation layout: fill the main pane when content fits, outer scroll when it does not,
/// and scale toolbar / split-pane caps from the current scroll viewport (responds to window size and DPI).
/// </summary>
public static class NavigationViewportLayout
{
    private const double FillTolerance = 0.5;
    private const double MinUsableViewportHeight = 48;
    private const double DefaultToolbarBandFraction = 0.24;
    private const double DefaultSplitPaneFraction = 0.36;

    public static readonly DependencyProperty FillHostProperty =
        DependencyProperty.RegisterAttached(
            "FillHost",
            typeof(bool),
            typeof(NavigationViewportLayout),
            new PropertyMetadata(false, OnFillHostChanged));

    public static readonly DependencyProperty PageViewportHeightProperty =
        DependencyProperty.RegisterAttached(
            "PageViewportHeight",
            typeof(double),
            typeof(NavigationViewportLayout),
            new FrameworkPropertyMetadata(0.0));

    public static readonly DependencyProperty ToolbarBandProperty =
        DependencyProperty.RegisterAttached(
            "ToolbarBand",
            typeof(bool),
            typeof(NavigationViewportLayout),
            new PropertyMetadata(false, OnAdaptiveLayoutChanged));

    public static readonly DependencyProperty ToolbarBandFractionProperty =
        DependencyProperty.RegisterAttached(
            "ToolbarBandFraction",
            typeof(double),
            typeof(NavigationViewportLayout),
            new PropertyMetadata(DefaultToolbarBandFraction, OnAdaptiveLayoutChanged));

    public static readonly DependencyProperty SplitPaneCapProperty =
        DependencyProperty.RegisterAttached(
            "SplitPaneCap",
            typeof(bool),
            typeof(NavigationViewportLayout),
            new PropertyMetadata(false, OnAdaptiveLayoutChanged));

    public static readonly DependencyProperty SplitPaneFractionProperty =
        DependencyProperty.RegisterAttached(
            "SplitPaneFraction",
            typeof(double),
            typeof(NavigationViewportLayout),
            new PropertyMetadata(DefaultSplitPaneFraction, OnAdaptiveLayoutChanged));

    private static readonly DependencyProperty HostScrollViewerProperty =
        DependencyProperty.RegisterAttached(
            "HostScrollViewer",
            typeof(ScrollViewer),
            typeof(NavigationViewportLayout));

    public static bool GetFillHost(DependencyObject element) => (bool)element.GetValue(FillHostProperty);

    public static void SetFillHost(DependencyObject element, bool value) => element.SetValue(FillHostProperty, value);

    public static double GetPageViewportHeight(DependencyObject element) =>
        (double)element.GetValue(PageViewportHeightProperty);

    public static void SetPageViewportHeight(DependencyObject element, double value) =>
        element.SetValue(PageViewportHeightProperty, value);

    public static bool GetToolbarBand(DependencyObject element) => (bool)element.GetValue(ToolbarBandProperty);

    public static void SetToolbarBand(DependencyObject element, bool value) => element.SetValue(ToolbarBandProperty, value);

    public static double GetToolbarBandFraction(DependencyObject element) =>
        (double)element.GetValue(ToolbarBandFractionProperty);

    public static void SetToolbarBandFraction(DependencyObject element, double value) =>
        element.SetValue(ToolbarBandFractionProperty, value);

    public static bool GetSplitPaneCap(DependencyObject element) => (bool)element.GetValue(SplitPaneCapProperty);

    public static void SetSplitPaneCap(DependencyObject element, bool value) => element.SetValue(SplitPaneCapProperty, value);

    public static double GetSplitPaneFraction(DependencyObject element) =>
        (double)element.GetValue(SplitPaneFractionProperty);

    public static void SetSplitPaneFraction(DependencyObject element, double value) =>
        element.SetValue(SplitPaneFractionProperty, value);

    /// <summary>Re-measure navigation layout after the window or page is ready (call from MainWindow).</summary>
    public static void RequestRefresh(ScrollViewer scrollViewer, bool resetScroll = false)
    {
        if (!scrollViewer.Dispatcher.CheckAccess())
        {
            scrollViewer.Dispatcher.BeginInvoke(() => RequestRefresh(scrollViewer, resetScroll));
            return;
        }

        RefreshHostLayout(scrollViewer);
        QueueDeferredRefresh(scrollViewer, resetScroll);
    }

    private static void OnFillHostChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement page)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            page.Loaded += OnPageLoaded;
            page.Unloaded += OnPageUnloaded;
            if (page.IsLoaded)
            {
                TryHook(page);
            }
        }
        else
        {
            page.Loaded -= OnPageLoaded;
            page.Unloaded -= OnPageUnloaded;
            Unhook(page);
        }
    }

    private static void OnAdaptiveLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            return;
        }

        element.Loaded += OnAdaptiveElementLoaded;
        if (element.IsLoaded && FindAncestorScrollViewer(element) is ScrollViewer scrollViewer)
        {
            RequestRefresh(scrollViewer);
        }
    }

    private static void OnAdaptiveElementLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement element)
        {
            return;
        }

        element.Loaded -= OnAdaptiveElementLoaded;
        if (FindAncestorScrollViewer(element) is ScrollViewer scrollViewer)
        {
            RequestRefresh(scrollViewer);
        }
    }

    private static void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement page)
        {
            return;
        }

        TryHook(page);
        var scrollViewer = page.GetValue(HostScrollViewerProperty) as ScrollViewer
                           ?? FindAncestorScrollViewer(page);
        if (scrollViewer is not null)
        {
            RequestRefresh(scrollViewer, resetScroll: true);
        }
    }

    private static void OnPageUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement page)
        {
            Unhook(page);
        }
    }

    private static void TryHook(FrameworkElement page)
    {
        if (page.GetValue(HostScrollViewerProperty) is ScrollViewer)
        {
            return;
        }

        var scrollViewer = FindAncestorScrollViewer(page);
        if (scrollViewer is null)
        {
            return;
        }

        page.SetValue(HostScrollViewerProperty, scrollViewer);
        scrollViewer.SizeChanged += OnHostSizeChanged;
    }

    private static void Unhook(FrameworkElement page)
    {
        if (page.GetValue(HostScrollViewerProperty) is ScrollViewer scrollViewer)
        {
            scrollViewer.SizeChanged -= OnHostSizeChanged;
            page.ClearValue(HostScrollViewerProperty);
        }

        page.ClearValue(FrameworkElement.HeightProperty);
        page.ClearValue(FrameworkElement.MinHeightProperty);
    }

    private static void OnHostSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (sender is ScrollViewer scrollViewer)
        {
            RefreshHostLayout(scrollViewer);
        }
    }

    private static void QueueDeferredRefresh(ScrollViewer scrollViewer, bool resetScroll)
    {
        scrollViewer.Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            () => RefreshHostLayout(scrollViewer));

        scrollViewer.Dispatcher.BeginInvoke(
            DispatcherPriority.Input,
            () => RefreshHostLayout(scrollViewer));

        scrollViewer.Dispatcher.BeginInvoke(
            DispatcherPriority.Render,
            () =>
            {
                RefreshHostLayout(scrollViewer);
                if (resetScroll)
                {
                    ResetNavigationScroll(scrollViewer);
                }
            });
    }

    private static void ResetNavigationScroll(ScrollViewer mainScrollViewer)
    {
        mainScrollViewer.ScrollToVerticalOffset(0);
        mainScrollViewer.ScrollToHorizontalOffset(0);
        ResetToolbarBandScrollOffsets(mainScrollViewer);
    }

    private static void ResetToolbarBandScrollOffsets(DependencyObject root)
    {
        if (root is ScrollViewer scrollViewer && GetToolbarBand(scrollViewer))
        {
            scrollViewer.ScrollToVerticalOffset(0);
            scrollViewer.ScrollToHorizontalOffset(0);
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            ResetToolbarBandScrollOffsets(VisualTreeHelper.GetChild(root, i));
        }
    }

    private static void RefreshHostLayout(ScrollViewer scrollViewer)
    {
        var viewport = scrollViewer.ViewportHeight;
        if (viewport < MinUsableViewportHeight || double.IsNaN(viewport))
        {
            scrollViewer.UpdateLayout();
            viewport = scrollViewer.ViewportHeight;
        }

        if (viewport < MinUsableViewportHeight || double.IsNaN(viewport))
        {
            return;
        }

        SetPageViewportHeight(scrollViewer, viewport);
        ApplyAdaptiveCaps(scrollViewer, viewport);

        if (FindDescendantWithFillHost(scrollViewer) is FrameworkElement page)
        {
            ApplyFill(page, scrollViewer, viewport);
        }
    }

    private static void ApplyFill(FrameworkElement page, ScrollViewer scrollViewer, double viewport)
    {
        var width = scrollViewer.ViewportWidth > 0 ? scrollViewer.ViewportWidth : page.ActualWidth;
        if (width <= 0 || double.IsNaN(width))
        {
            width = page.ActualWidth;
        }

        var measureWidth = width > 0 ? width : double.PositiveInfinity;
        page.Measure(new Size(measureWidth, double.PositiveInfinity));
        var naturalHeight = page.DesiredSize.Height;

        if (naturalHeight > viewport + FillTolerance)
        {
            page.ClearValue(FrameworkElement.HeightProperty);
            page.ClearValue(FrameworkElement.MinHeightProperty);
            return;
        }

        // Fill the pane without locking Height (fixed Height clips pager/toolbars when measure is early or wrong).
        page.MinHeight = viewport;
        page.ClearValue(FrameworkElement.HeightProperty);

        page.UpdateLayout();
        if (page.ActualHeight > viewport + FillTolerance)
        {
            page.ClearValue(FrameworkElement.MinHeightProperty);
            page.ClearValue(FrameworkElement.HeightProperty);
        }
    }

    private static void ApplyAdaptiveCaps(DependencyObject root, double viewportHeight)
    {
        ApplyAdaptiveCapsRecursive(root, viewportHeight);
    }

    private static void ApplyAdaptiveCapsRecursive(DependencyObject node, double viewportHeight)
    {
        if (node is FrameworkElement element)
        {
            if (GetToolbarBand(element))
            {
                element.MaxHeight = viewportHeight * ClampFraction(GetToolbarBandFraction(element));
            }

            if (GetSplitPaneCap(element))
            {
                element.MaxHeight = viewportHeight * ClampFraction(GetSplitPaneFraction(element));
            }
        }

        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            ApplyAdaptiveCapsRecursive(VisualTreeHelper.GetChild(node, i), viewportHeight);
        }
    }

    private static double ClampFraction(double fraction) =>
        fraction switch
        {
            < 0.08 => 0.08,
            > 0.85 => 0.85,
            _ => fraction
        };

    private static ScrollViewer? FindAncestorScrollViewer(DependencyObject start)
    {
        for (var node = start; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is ScrollViewer scrollViewer)
            {
                return scrollViewer;
            }
        }

        return null;
    }

    private static FrameworkElement? FindDescendantWithFillHost(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement fe && GetFillHost(fe))
            {
                return fe;
            }

            if (FindDescendantWithFillHost(child) is FrameworkElement nested)
            {
                return nested;
            }
        }

        return null;
    }
}
