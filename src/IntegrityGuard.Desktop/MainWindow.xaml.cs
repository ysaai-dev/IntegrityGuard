using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using IntegrityGuard.Desktop.Helpers;
using IntegrityGuard.Desktop.ViewModels;

namespace IntegrityGuard.Desktop;

public partial class MainWindow
{
    private readonly MainViewModel _viewModel;
    private Services.DesktopTray? _tray;
    private readonly IntegrityGuard.Application.Interfaces.INavigationService _navigation;
    private readonly Services.ScanNavigationState _scanNavigation;

    public MainWindow(MainViewModel viewModel, IntegrityGuard.Application.Interfaces.INavigationService navigation, Services.ScanNavigationState scanNavigation)
    {
        _viewModel = viewModel;
        _navigation = navigation;
        _scanNavigation = scanNavigation;
        InitializeComponent();
        DataContext = viewModel;
        Title = viewModel.WindowTitle;

        Loaded += OnMainWindowLoaded;
        ContentRendered += OnMainWindowContentRendered;
        SizeChanged += OnMainWindowSizeChanged;

        if (viewModel is INotifyPropertyChanged notify)
        {
            notify.PropertyChanged += OnViewModelPropertyChanged;
        }

        NavigationHost.TargetUpdated += OnNavigationHostTargetUpdated;
    }

    private void OnMainWindowLoaded(object sender, RoutedEventArgs e)
    {
        _tray ??= new Services.DesktopTray(this, _navigation, _scanNavigation);
        NavigationViewportLayout.RequestRefresh(MainPageScroll, resetScroll: true);
    }

    private void OnMainWindowContentRendered(object? sender, EventArgs e)
    {
        NavigationViewportLayout.RequestRefresh(MainPageScroll, resetScroll: true);
    }

    private void OnMainWindowSizeChanged(object sender, SizeChangedEventArgs e)
    {
        NavigationViewportLayout.RequestRefresh(MainPageScroll);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.CurrentPage))
        {
            ScheduleNavigationLayoutRefresh(resetScroll: true);
        }
    }

    private void OnNavigationHostTargetUpdated(object? sender, System.Windows.Data.DataTransferEventArgs e)
    {
        if (e.Property == ContentControl.ContentProperty)
        {
            ScheduleNavigationLayoutRefresh(resetScroll: true);
        }
    }

    private void ScheduleNavigationLayoutRefresh(bool resetScroll)
    {
        Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            () => NavigationViewportLayout.RequestRefresh(MainPageScroll, resetScroll));

        Dispatcher.BeginInvoke(
            DispatcherPriority.Render,
            () => NavigationViewportLayout.RequestRefresh(MainPageScroll, resetScroll));
    }
}
