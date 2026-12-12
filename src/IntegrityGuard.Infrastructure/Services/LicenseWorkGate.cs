using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Licensing;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Infrastructure.Licensing;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class LicenseWorkGate(IOptions<IntegrityGuardOptions> options) : ILicenseWorkGate
{
    private ProductLicenseValidator? _validator;

    public void ThrowIfNewWorkBlocked()
    {
        if (!options.Value.EnforceLicenseWorkGate) return;
        var now = DateTime.UtcNow;
        var decision = LicenseWorkPolicy.Decide(LicenseWorkPolicy.Select(Read(now)), now);
        if (!decision.AllowNewWork)
            throw new InvalidOperationException(decision.BlockMessage);
    }

    private IEnumerable<ProductLicenseStatus> Read(DateTime utcNow)
    {
        var info = new FileInfo(LicensePath());
        if (!info.Exists) yield break;
        ProductLicenseStatus? status;
        try
        {
            status = info.Length > 0 && info.Length <= 64 * 1024
                ? Validator.Validate(File.ReadAllText(info.FullName), utcNow)
                : new ProductLicenseStatus("Invalid", "The saved license could not be read.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            status = new ProductLicenseStatus("Unreadable", "The saved license could not be read.");
        }
        if (status is not null) yield return status;
    }

    private string LicensePath()
    {
        var configured = options.Value;
        if (configured.LicenseWorkReadSharedCopy)
            return string.IsNullOrWhiteSpace(configured.LicenseWorkSharedPath)
                ? LicenseFileLocations.SharedLicensePath
                : configured.LicenseWorkSharedPath;
        return string.IsNullOrWhiteSpace(configured.LicenseWorkUserPath)
            ? LicenseFileLocations.UserLicensePath
            : configured.LicenseWorkUserPath;
    }

    private ProductLicenseValidator Validator => _validator ??= CreateValidator();

    private static ProductLicenseValidator CreateValidator()
    {
        using var stream = typeof(LicenseWorkGate).Assembly.GetManifestResourceStream(
            "IntegrityGuard.Licensing.license-public.pem")
            ?? throw new InvalidOperationException("The license verification key is missing from this build.");
        using var reader = new StreamReader(stream);
        return new ProductLicenseValidator(reader.ReadToEnd());
    }
}
