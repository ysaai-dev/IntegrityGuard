namespace IntegrityGuard.Application.Interfaces;

public sealed record LocalAiSetupPackage(string Version, Uri DownloadUri, long SizeBytes, string Sha256)
{
    public string SizeLabel => $"{SizeBytes / 1_000_000_000d:0.00} GB";
}
public sealed record LocalAiSetupProgress(long BytesReceived, long TotalBytes, string Message)
{
    public double Percent => TotalBytes <= 0 ? 0 : Math.Min(100, BytesReceived * 100d / TotalBytes);
}

public interface ILocalAiSetupService
{
    Task<LocalAiSetupPackage> GetPackageAsync(CancellationToken cancellationToken);
    Task<string> DownloadAsync(LocalAiSetupPackage package, IProgress<LocalAiSetupProgress> progress, CancellationToken cancellationToken);
}
