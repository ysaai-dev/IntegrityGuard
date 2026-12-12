using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class ProductLicenseValidator(string publicKeyPem)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public ProductLicenseStatus Validate(string json, DateTime utcNow)
    {
        try
        {
            json = json.Trim();
            if (json.StartsWith("IG1-", StringComparison.Ordinal))
            {
                json = Encoding.UTF8.GetString(Convert.FromBase64String(json[4..]));
            }
            var signed = JsonSerializer.Deserialize<SignedProductLicense>(json, JsonOptions);
            if (signed?.License is not { } license || signed.Algorithm != "RS256")
                return Invalid();

            using var rsa = RSA.Create();
            rsa.ImportFromPem(publicKeyPem);
            var payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(license, JsonOptions));
            if (!rsa.VerifyData(payload, Convert.FromBase64String(signed.SignatureBase64),
                    HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                return Invalid();

            if (license.Product != "IntegrityGuard" || string.IsNullOrWhiteSpace(license.LicenseId)
                || string.IsNullOrWhiteSpace(license.FullName) || string.IsNullOrWhiteSpace(license.Email)
                || license.IssuedUtc.Kind != DateTimeKind.Utc || license.ExpiresUtc.Kind != DateTimeKind.Utc
                || license.ExpiresUtc <= license.IssuedUtc)
                return Invalid();

            if (license.IssuedUtc > utcNow)
                return new("Invalid", "This license is not valid yet.");
            if (license.ExpiresUtc <= utcNow)
                return new("Expired", "This license has expired. Request a renewed license.", license);

            return new("Valid", "License signature verified. Activation works offline.", license);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or CryptographicException or ArgumentException)
        {
            return Invalid();
        }
    }

    private static ProductLicenseStatus Invalid() =>
        new("Invalid", "The file is not a valid IntegrityGuard license or its signature could not be verified.");
}
