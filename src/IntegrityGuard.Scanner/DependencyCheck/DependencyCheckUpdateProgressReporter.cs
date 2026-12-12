using IntegrityGuard.Application.Models;
using IntegrityGuard.Application.Options;
using IntegrityGuard.Scanner.Abstractions;

namespace IntegrityGuard.Scanner.DependencyCheck;

internal sealed class DependencyCheckUpdateProgressReporter(
    IntegrityGuardOptions options,
    IProgress<DependencyCheckUpdateProgress>? progress,
    DateTime startedUtc)
{
    private double? _bestPercent;
    private string? _latestActivity;
    private long _baselineBytes;
    private long _lastReportedBytes;
    private DateTime _lastPollUtc = DateTime.UtcNow;

    public void CaptureBaselineBytes() =>
        _baselineBytes = DependencyCheckDataDirectoryProbe.MeasureLargestCandidateBytes(options);

    public void HandleOutputLine(ProcessStreamLine line)
    {
        var (percent, activity) = DependencyCheckUpdateOutputParser.ParseLine(line.Text);
        if (percent is not null)
        {
            _bestPercent = _bestPercent is null ? percent : Math.Max(_bestPercent.Value, percent.Value);
        }

        if (!string.IsNullOrWhiteSpace(activity))
        {
            _latestActivity = activity;
        }

        ReportProgress();
    }

    public void PollDataDirectory()
    {
        var now = DateTime.UtcNow;
        if (now - _lastPollUtc < TimeSpan.FromSeconds(4))
        {
            return;
        }

        _lastPollUtc = now;
        var bytes = DependencyCheckDataDirectoryProbe.MeasureLargestCandidateBytes(options);
        if (bytes > _lastReportedBytes)
        {
            _lastReportedBytes = bytes;
            var growth = Math.Max(0, bytes - _baselineBytes);
            var sizePercent = DependencyCheckDataDirectoryProbe.EstimatePercentFromBytes(growth);
            if (sizePercent is not null)
            {
                _bestPercent = _bestPercent is null ? sizePercent : Math.Max(_bestPercent.Value, sizePercent.Value);
            }
        }

        ReportProgress();
    }

    public void ReportCompleted()
    {
        _bestPercent = 100;
        ReportProgress();
    }

    public void ReportProgress()
    {
        if (progress is null)
        {
            return;
        }

        var elapsed = DateTime.UtcNow - startedUtc;
        var bytes = Math.Max(_lastReportedBytes, DependencyCheckDataDirectoryProbe.MeasureLargestCandidateBytes(options));
        var growth = Math.Max(0, bytes - _baselineBytes);

        var status = BuildStatusLine(elapsed, _bestPercent);
        var detail = BuildDetailLine(growth, _latestActivity);

        progress.Report(new DependencyCheckUpdateProgress
        {
            Elapsed = elapsed,
            PercentComplete = _bestPercent,
            DataDirectoryBytes = growth,
            StatusLine = status,
            DetailLine = detail
        });
    }

    private static string BuildStatusLine(TimeSpan elapsed, double? percent)
    {
        var elapsedText = elapsed.TotalHours >= 1
            ? $"{elapsed.TotalHours:F1} hr"
            : elapsed.TotalMinutes >= 1
                ? $"{elapsed.TotalMinutes:F0} min"
                : $"{elapsed.TotalSeconds:F0} sec";

        if (percent is null)
        {
            return $"Updating NVD data… {elapsedText} elapsed";
        }

        return $"Updating NVD data… {percent.Value:F0}% (estimated) · {elapsedText} elapsed";
    }

    private static string BuildDetailLine(long growthBytes, string? activity)
    {
        var parts = new List<string>();
        if (growthBytes > 0)
        {
            parts.Add($"Cache data on disk: ~{FormatBytes(growthBytes)}");
        }

        if (!string.IsNullOrWhiteSpace(activity))
        {
            parts.Add(activity);
        }
        else
        {
            parts.Add("Watch java.exe in Task Manager — first run can take up to an hour.");
        }

        return string.Join(" · ", parts);
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes >= 1_000_000_000)
        {
            return $"{bytes / 1_000_000_000.0:F1} GB";
        }

        if (bytes >= 1_000_000)
        {
            return $"{bytes / 1_000_000.0:F0} MB";
        }

        if (bytes >= 1_000)
        {
            return $"{bytes / 1_000.0:F0} KB";
        }

        return $"{bytes} B";
    }
}
