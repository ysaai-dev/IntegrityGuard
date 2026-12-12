namespace IntegrityGuard.Application.Interfaces;

public interface ISecurityCorrelationService
{
    /// <summary>
    /// Links vulnerability findings for a scan to <see cref="Domain.Entities.FileChange"/> rows on the same scan by relative path.
    /// </summary>
    /// <returns>Number of findings that were linked or updated.</returns>
    Task<int> CorrelateFindingsForScanAsync(Guid scanId, CancellationToken cancellationToken = default);
}
