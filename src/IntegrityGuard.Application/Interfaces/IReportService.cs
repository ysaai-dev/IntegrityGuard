using IntegrityGuard.Application.Models;

namespace IntegrityGuard.Application.Interfaces;

public interface IReportService
{
    Task<GeneratedReportResult> GenerateHtmlReportForScanAsync(
        Guid scanId,
        CancellationToken cancellationToken = default);

    Task<GeneratedReportResult> GeneratePdfReportForScanAsync(
        Guid scanId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SavedReportListItem>> GetSavedReportsAsync(
        CancellationToken cancellationToken = default);

    Task DeleteSavedReportAsync(string filePath, CancellationToken cancellationToken = default);
}
