namespace IntegrityGuard.Application.Models;

// Keep property order and JSON formatting compatible with Portal LicenseIssuer.
public sealed class ProductLicense
{
    public string LicenseId { get; init; } = string.Empty;
    public string Product { get; init; } = "IntegrityGuard";
    public string Edition { get; init; } = "Standard";
    public string FullName { get; init; } = string.Empty;
    public string CompanyName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public DateTime IssuedUtc { get; init; }
    public DateTime ExpiresUtc { get; init; }
}

public sealed class SignedProductLicense
{
    public ProductLicense? License { get; init; }
    public string SignatureBase64 { get; init; } = string.Empty;
    public string Algorithm { get; init; } = string.Empty;
}

public sealed record ProductLicenseStatus(string Status, string Message, ProductLicense? License = null)
{
    public bool CanImport => Status == "Valid";
}
