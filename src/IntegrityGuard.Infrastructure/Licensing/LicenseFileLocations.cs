namespace IntegrityGuard.Infrastructure.Licensing;

public static class LicenseFileLocations
{
    public static string UserLicensePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "IntegrityGuard", "License", "IntegrityGuard.iglicense");

    public static string SharedLicenseDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "IntegrityGuard", "License");

    public static string SharedLicensePath => Path.Combine(SharedLicenseDirectory, "IntegrityGuard.iglicense");
}
