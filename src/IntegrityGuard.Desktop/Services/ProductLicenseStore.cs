using System.IO;
using IntegrityGuard.Application.Models;
using IntegrityGuard.Infrastructure.Licensing;
using IntegrityGuard.Infrastructure.Services;

namespace IntegrityGuard.Desktop.Services;

public sealed class ProductLicenseStore
{
    private readonly LicenseActivationReporter _reporter;
    private readonly LicenseActivationAudit _audit;
    private readonly ProductLicenseValidator _validator;
    private readonly string _path = LicenseFileLocations.UserLicensePath;

    public ProductLicenseStore(LicenseActivationReporter reporter, LicenseActivationAudit audit)
    {
        _reporter = reporter;
        _audit = audit;
        using var stream = typeof(ProductLicenseStore).Assembly.GetManifestResourceStream(
            "IntegrityGuard.Licensing.license-public.pem")
            ?? throw new InvalidOperationException("The license verification key is missing from this build.");
        using var reader = new StreamReader(stream);
        _validator = new ProductLicenseValidator(reader.ReadToEnd());
    }

    public ProductLicenseStatus Load()
    {
        if (!File.Exists(_path))
            return new("Not activated", "Paste the license key from your registration email below, then select Activate.");
        var text = ReadLicense(_path);
        SharedLicensePublisher.TryPublish(text);
        return _validator.Validate(text, DateTime.UtcNow);
    }

    public async Task<ProductLicenseStatus> ActivateAsync(string licenseText)
    {
        var json = licenseText.Trim();
        if (json.Length > 64 * 1024)
        {
            await _audit.RecordAsync(Domain.Enums.AuditEventType.LicenseActivationRejected, null, "InputTooLong");
            return new("Invalid", "The license is too long. Copy only the license key from your email.");
        }
        var result = _validator.Validate(json, DateTime.UtcNow);
        if (!result.CanImport)
        {
            await _audit.RecordAsync(Domain.Enums.AuditEventType.LicenseActivationRejected,
                result.License?.LicenseId, result.Status, result.License?.ExpiresUtc);
            return result;
        }

        var temporaryPath = _path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, _path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await _audit.RecordAsync(Domain.Enums.AuditEventType.LicenseActivationRejected,
                result.License?.LicenseId, "SaveFailed", result.License?.ExpiresUtc);
            throw;
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
        await _audit.RecordAsync(Domain.Enums.AuditEventType.LicenseActivated,
            result.License?.LicenseId, "Valid", result.License?.ExpiresUtc);
        SharedLicensePublisher.TryPublish(json);
        QueueReport(result, json);
        return result;
    }

    public void QueueSavedActivation()
    {
        if (!File.Exists(_path)) return;
        var text = ReadLicense(_path);
        SharedLicensePublisher.TryPublish(text);
        QueueReport(_validator.Validate(text, DateTime.UtcNow), text);
    }

    private void QueueReport(ProductLicenseStatus result, string text)
    {
        if (!result.CanImport || result.License == null) return;
        try { _reporter.Queue(result.License.LicenseId, text, Helpers.AppVersionInfo.DisplayVersion); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        { Serilog.Log.Warning("Activation reporting could not be queued ({ErrorType}); local activation remains valid.", ex.GetType().Name); }
    }

    private static string ReadLicense(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > 64 * 1024) throw new InvalidDataException("License files must be smaller than 64 KB.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
