using System.IO;
using System.Windows;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Desktop.Controls;
using IntegrityGuard.Desktop.Services;
using IntegrityGuard.Desktop.ViewModels;
using IntegrityGuard.Desktop.Views;
using IntegrityGuard.Desktop.ViewModels.Pages;
using IntegrityGuard.Domain.Enums;
using IntegrityGuard.Infrastructure.DependencyInjection;
using IntegrityGuard.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Serilog;

namespace IntegrityGuard.Desktop;

public partial class App : System.Windows.Application
{
    private IHost? _host;
    private SingleInstanceGuard? _singleInstance;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.FirstOrDefault() == "--agent-control")
        {
            try { AgentSettingsControl.Handle(e.Args); Shutdown(0); }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "IntegrityGuard — Agent settings", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(1);
            }
            return;
        }

        // Lightweight mode for the Start-menu "User Guide" shortcut: render + open the
        // guide in the browser and exit without launching the full application.
        if (e.Args.Any(a => string.Equals(a, "--open-user-guide", StringComparison.OrdinalIgnoreCase)))
        {
            if (!Help.UserGuideLauncher.TryOpen(out var guideError))
            {
                MessageBox.Show(guideError, "IntegrityGuard — User guide", MessageBoxButton.OK, MessageBoxImage.Information);
            }

            Shutdown();
            return;
        }

        ToolTipPlacementBehavior.Register();
        GridCellToolTipBehavior.Register();

        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error(args.Exception, "Unhandled UI thread exception.");
            AppMessageBox.Show(
                UserFacingErrors.Format(args.Exception),
                "IntegrityGuard — unexpected error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        _singleInstance = new SingleInstanceGuard();
        if (!_singleInstance.IsFirstInstance)
        {
            MessageBox.Show(
                "IntegrityGuard is already running. Check the taskbar or double-click its system tray icon to open the window.",
                "IntegrityGuard",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
            return;
        }

        try
        {
            await StartApplicationAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application startup failed.");
            AppMessageBox.Show(
                UserFacingErrors.Format(ex),
                "IntegrityGuard — startup failed",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private async Task StartApplicationAsync()
    {
        var splash = new StartupSplashWindow();
        splash.Show();

        try
        {
            await StartApplicationCoreAsync();
        }
        finally
        {
            splash.Close();
        }
    }

    private async Task StartApplicationCoreAsync()
    {
        var configuredDataDirectory = Environment.GetEnvironmentVariable("INTEGRITYGUARD_DATA_DIRECTORY");
        var dataDirectory = string.IsNullOrWhiteSpace(configuredDataDirectory)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "IntegrityGuard")
            : Path.GetFullPath(configuredDataDirectory);

        Directory.CreateDirectory(Path.Combine(dataDirectory, "Logs"));

        var contentRoot = AppContext.BaseDirectory;

        _host = Host.CreateDefaultBuilder()
            .UseContentRoot(contentRoot)
            .ConfigureAppConfiguration((_, config) =>
            {
                config.AddJsonFile(Path.Combine(contentRoot, "appsettings.json"), optional: true, reloadOnChange: true);
                config.AddJsonFile(Path.Combine(contentRoot, "appsettings.Development.json"), optional: true, reloadOnChange: true);
            })
            .UseSerilog((_, _, loggerConfiguration) =>
            {
                loggerConfiguration
                    .MinimumLevel.Information()
                    .WriteTo.File(
                        Path.Combine(dataDirectory, "Logs", "integrityguard-.log"),
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 14);
            })
            .ConfigureServices((context, services) =>
            {
                services.AddInfrastructure(options =>
                {
                    context.Configuration.GetSection(IntegrityGuardOptions.SectionName).Bind(options);
                    options.DataDirectory = dataDirectory;
                    options.EnforceLicenseWorkGate = true;
                });

                services.PostConfigure<UpdateCheckOptions>(options => { if (DevelopmentAgent.IsDevelopment) options.Enabled = false; });
                services.Configure<UpdateCheckOptions>(
                    context.Configuration.GetSection(UpdateCheckOptions.SectionName));

                services.AddSingleton<UpdateAvailabilityNotice>();
                services.AddSingleton<INavigationService, NavigationService>();
                services.AddSingleton<ScanNavigationState>();
                services.AddSingleton<VulnerabilitiesNavigationState>();
                services.AddSingleton<RestoreNavigationState>();
                services.AddSingleton<IFolderPickerService, FolderPickerService>();
                services.AddSingleton<IFolderExplorerService, FolderExplorerService>();
                services.AddSingleton<IReportLauncherService, ReportLauncherService>();
                services.AddSingleton<IExternalUriLauncherService, ExternalUriLauncherService>();
                services.AddSingleton<ISecurityScannerInstallLinkService, SecurityScannerInstallLinkService>();
                services.AddSingleton<IVulnerabilityFindingsGridPreferencesStore, VulnerabilityFindingsGridPreferencesStore>();
                services.AddSingleton<MainViewModel>();
                services.AddTransient<DashboardViewModel>();
                services.AddTransient<MonitoredFoldersViewModel>();
                services.AddTransient<BaselinesViewModel>();
                services.AddTransient<ScansViewModel>();
                services.AddTransient<VulnerabilitiesViewModel>();
                services.AddTransient<RestoreViewModel>();
                services.AddTransient<ReportsViewModel>();
                services.AddTransient<AuditLogViewModel>();
                services.AddTransient<SettingsSourcesViewModel>();
                services.AddTransient<SettingsSecurityViewModel>();
                services.AddTransient<SettingsEmailViewModel>();
                services.AddTransient<SettingsAgentViewModel>();
                services.AddSingleton<ProductLicenseStore>();
                services.AddSingleton<LicenseActivationAudit>();
                services.AddSingleton(sp => new LicenseActivationReporter(
                    new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(15) },
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IntegrityGuard", "License", "activation-outbox.json"),
                    new Uri(context.Configuration["ActivationReporting:Endpoint"] ?? "https://integrityguard.ysaai.com/api/licenses/activations"),
                    (licenseId, eventId, ct) => sp.GetRequiredService<LicenseActivationAudit>().RecordAsync(
                        AuditEventType.LicenseActivationReported, licenseId, "AcceptedByPortal", reportEventId: eventId, ct: ct),
                    (licenseId, reason, ct) => sp.GetRequiredService<LicenseActivationAudit>().RecordAsync(
                        AuditEventType.LicenseActivationReportDeferred, licenseId, reason, ct: ct)));
                services.AddHostedService<ActivationReportingWorker>();
                services.AddTransient<SettingsLicenseViewModel>();
                services.AddSingleton<ILocalAiReadinessService>(_ => new LocalAiReadinessService(
                    new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler
                    { AllowAutoRedirect = false, UseProxy = false }) { Timeout = TimeSpan.FromSeconds(6) }));
                services.AddTransient<SettingsAiAssistantViewModel>();
                services.AddSingleton<ILocalAiSetupService>(_ => new LocalAiSetupService(
                    new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { AllowAutoRedirect = false })
                    { Timeout = System.Threading.Timeout.InfiniteTimeSpan },
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IntegrityGuard", "AI", "Setup")));
                services.AddSingleton<ILocalAiRuntimeLauncher, LocalAiRuntimeLauncher>();
                services.AddSingleton<ILocalAiModelService>(_ => new LocalAiModelService(
                    new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
                    { Timeout = System.Threading.Timeout.InfiniteTimeSpan },
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IntegrityGuard", "AI", "selected-model.json")));
                services.AddTransient<SettingsViewModel>();
                services.AddTransient<HelpSearchViewModel>();
                services.AddTransient<HelpAboutViewModel>();
                services.AddSingleton<IProductKnowledgeService, ProductKnowledgeService>();
                services.AddSingleton<ILocalAiAssistantService>(sp => new LocalAiAssistantService(
                    new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
                    { Timeout = System.Threading.Timeout.InfiniteTimeSpan },
                    sp.GetRequiredService<ILocalAiModelService>(), sp.GetRequiredService<ILocalAiReadinessService>(),
                    sp.GetRequiredService<IProductKnowledgeService>(), productVersion: IntegrityGuard.Desktop.Helpers.AppVersionInfo.DisplayVersion,
                    logger: sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<LocalAiAssistantService>>(), useReviewedFindingWorkflow: true,
                    desktopDirectory: Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory), appDataDirectory: dataDirectory));
                services.AddTransient<AskAiViewModel>();
                services.AddSingleton<AskAiWindowService>();
                services.AddTransient<HelpViewModel>();
                services.AddTransient<MainWindow>();
            })
            .Build();

        await _host.StartAsync();

        var initializer = _host.Services.GetRequiredService<DataDirectoryInitializer>();
        initializer.EnsureDirectoriesExist();

        var migrationService = _host.Services.GetRequiredService<DatabaseMigrationService>();
        await migrationService.MigrateAsync();

        var auditService = _host.Services.GetRequiredService<IAuditService>();
        await auditService.RecordAsync(
            AuditEventType.ApplicationStarted,
            nameof(App),
            null,
            "IntegrityGuard desktop application started.");

        await DevelopmentAgent.StartAsync(_host.Services.GetRequiredService<IOptions<IntegrityGuardOptions>>().Value);
        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;
        mainWindow.Show();
        _ = CheckForUpdatesOnStartupAsync();
    }

    private async Task CheckForUpdatesOnStartupAsync()
    {
        try
        {
            var options = _host!.Services.GetRequiredService<IOptions<UpdateCheckOptions>>().Value;
            if (!options.Enabled || !options.CheckOnStartup)
            {
                return;
            }

            using var scope = _host.Services.CreateScope();
            var updateCheck = scope.ServiceProvider.GetRequiredService<IUpdateCheckService>();
            var result = await updateCheck.CheckForUpdatesAsync();
            _host.Services.GetRequiredService<UpdateAvailabilityNotice>().Apply(result);
        }
        catch (Exception ex)
        {
            Log.Information(ex, "Startup update check did not complete.");
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        await DevelopmentAgent.StopAsync();
        _singleInstance?.Dispose();
        _singleInstance = null;

        if (_host is not null)
        {
            try
            {
                var auditService = _host.Services.GetRequiredService<IAuditService>();
                await auditService.RecordAsync(
                    AuditEventType.ApplicationShutdown,
                    nameof(App),
                    null,
                    "IntegrityGuard desktop application shutdown.");
            }
            catch
            {
                // Best effort during shutdown.
            }

            await _host.StopAsync();
            _host.Dispose();
        }

        base.OnExit(e);
        Log.CloseAndFlush();
    }
}


