using System.Diagnostics;
using System.IO;
using IntegrityGuard.Application.Options;
using Microsoft.Extensions.Options;

namespace IntegrityGuard.Desktop.Services;

public sealed class ReportLauncherService(IOptions<IntegrityGuardOptions> options) : IReportLauncherService
{
    public void OpenReport(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Report path is required.", nameof(filePath));
        }

        var fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("Report file not found.", fullPath);
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = fullPath,
            UseShellExecute = true
        });
    }

    public void OpenReportsFolder()
    {
        var reportsDirectory = options.Value.ReportsDirectory;
        Directory.CreateDirectory(reportsDirectory);

        Process.Start(new ProcessStartInfo
        {
            FileName = reportsDirectory,
            UseShellExecute = true
        });
    }
}
