using IntegrityGuard.Application.DependencyInjection;
using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Infrastructure.Data;
using IntegrityGuard.Infrastructure.Security;
using IntegrityGuard.Infrastructure.Services;
using IntegrityGuard.Scanner.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        Action<IntegrityGuardOptions>? configureOptions = null)
    {
        services.AddApplication();
        services.AddSingleton<AiConfiguredRescanService>();
        services.AddScoped<AiProposalApplyService>();

        services.AddOptions<IntegrityGuardOptions>()
            .Configure(options =>
            {
                configureOptions?.Invoke(options);
            });

        services.AddDbContext<IntegrityGuardDbContext>((provider, dbOptions) =>
        {
            var options = provider.GetRequiredService<IOptions<IntegrityGuardOptions>>().Value;
            dbOptions.UseSqlite($"Data Source={options.DatabasePath}");
        });

        services.AddSingleton<EmailSettingsStore>();
        services.AddSingleton<IEmailSettingsStore>(sp => sp.GetRequiredService<EmailSettingsStore>());
        services.AddSingleton<IEmailNotificationSender, SmtpEmailNotificationSender>();
        services.AddScoped<IJobEmailNotificationService, JobEmailNotificationService>();
        services.AddSingleton<ISecurityUserSettingsStore, SecurityUserSettingsStore>();
        services.AddSingleton<DataDirectoryInitializer>();
        services.AddScoped<DatabaseMigrationService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAuditLogQueryService, AuditLogQueryService>();
        services.AddScoped<IMonitoredTargetService, MonitoredTargetService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IOperationService, OperationService>();
        services.AddSingleton<IPathSafetyService, PathSafetyService>();
        services.AddSingleton<IExclusionService, ExclusionService>();
        services.AddSingleton<IFileHashService, FileHashService>();

        if (OperatingSystem.IsWindows())
        {
            services.AddSingleton<ISecretProtector, SecretProtector>();
            services.AddSingleton<IFileMetadataService, FileMetadataService>();
            services.AddSingleton<IFileSystemScanner, FileSystemScanner>();
        }
        else
        {
            throw new PlatformNotSupportedException(
                "IntegrityGuard file scanning requires Windows (IFileMetadataService).");
        }

        services.AddSingleton<ILicenseWorkGate, LicenseWorkGate>();
        services.AddSingleton<IBaselineManifestBuilder, BaselineManifestBuilder>();
        services.AddScoped<IBaselineService, BaselineService>();
        services.AddScoped<IIntegrityScanService, IntegrityScanService>();
        services.AddScoped<IFileDiffService, FileDiffService>();
        services.AddScoped<IRestoreService, RestoreService>();
        services.AddScoped<IFtpSyncService, FtpSyncService>();
        services.AddSingleton(_ =>
        {
            var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("IntegrityGuard/1.0 (+https://github.com)");
            return client;
        });
        services.AddScoped<IGitHubImportService>(sp => new GitHubImportService(
            sp.GetRequiredService<IExclusionService>(), sp.GetRequiredService<IPathSafetyService>(),
            sp.GetRequiredService<IOptions<IntegrityGuardOptions>>(),
            new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(60) },
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<GitHubImportService>>(),
            sp.GetRequiredService<ISourceProfileService>()));
        services.AddScoped<ISourceProfileService, SourceProfileService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScanner();
        services.AddScoped<ISecurityCorrelationService, SecurityCorrelationService>();
        services.AddScoped<IRemediationRecommendationService, RemediationRecommendationService>();
        services.AddScoped<ISecurityScanOrchestrator, SecurityScanOrchestrator>();
        services.AddScoped<IVulnerabilityFindingService, VulnerabilityFindingService>();
        services.AddScoped<IFindingRemediationService, FindingRemediationService>();
        services.AddScoped<IRemediationHistoryService, RemediationHistoryService>();
        services.AddScoped<IFindingVerificationService, FindingVerificationService>();
        services.AddScoped<IFindingReviewService, FindingReviewService>();
        services.AddScoped<IUpdateCheckService, UpdateCheckService>();
        services.AddScoped<IScheduledScanBatchService, ScheduledScanBatchService>();
        services.AddScoped<AgentJobRunner>();
        services.AddScoped<ITargetScannerSettingsStore, TargetScannerSettingsStore>();
        services.AddScoped<IScanBatchCompletedHandler, ScanBatchCompletedAuditHandler>();
        services.AddScoped<IScanBatchCompletedHandler, ScanBatchCompletedLoggingHandler>();

        return services;
    }
}
