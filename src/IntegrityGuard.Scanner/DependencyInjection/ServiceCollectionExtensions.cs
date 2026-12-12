using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Scanner.Abstractions;
using IntegrityGuard.Scanner.Process;
using IntegrityGuard.Scanner.Semgrep;
using IntegrityGuard.Scanner.Services;
using IntegrityGuard.Scanner.DependencyCheck;
using IntegrityGuard.Scanner.Heuristics;
using IntegrityGuard.Scanner.Trivy;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrityGuard.Scanner.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddScanner(this IServiceCollection services)
    {
        services.AddSingleton<IScannerProcessRunner, ScannerProcessRunner>();
        services.AddSingleton<SemgrepExecutableResolver>();
        services.AddSingleton<SemgrepJsonOutputParser>();
        services.AddSingleton<TrivyExecutableResolver>();
        services.AddSingleton<TrivyCliCapabilityResolver>();
        services.AddSingleton<TrivyJsonOutputParser>();
        services.AddSingleton<DependencyCheckExecutableResolver>();
        services.AddSingleton<DependencyCheckJsonOutputParser>();
        services.AddSingleton<ISecurityScannerDiscoveryService, SecurityScannerDiscoveryService>();
        services.AddSingleton<ITrivyDatabaseUpdateService, TrivyDatabaseUpdateService>();
        services.AddSingleton<IDependencyCheckNvdApiKeyProvider, DependencyCheckNvdApiKeyProvider>();
        services.AddSingleton<IDependencyCheckDatabaseUpdateService, DependencyCheckDatabaseUpdateService>();
        services.AddSingleton<ISecurityScanner, SemgrepSecurityScanner>();
        services.AddSingleton<ISecurityScanner, TrivySecurityScanner>();
        services.AddSingleton<ISecurityScanner, DependencyCheckSecurityScanner>();
        services.AddSingleton<ISecurityScanner, MaliciousContentScanner>();
        return services;
    }
}
