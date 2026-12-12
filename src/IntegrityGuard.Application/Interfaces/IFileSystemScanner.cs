using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface IFileSystemScanner
{
    IAsyncEnumerable<FileScanResult> ScanDirectoryAsync(
        string rootPath,
        IReadOnlyList<string> exclusionPatterns,
        IProgress<FileScanProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
