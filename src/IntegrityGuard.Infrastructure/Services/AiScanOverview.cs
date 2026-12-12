using System.Text.Json;
using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Uses only the approved scan snapshot. No model, file reads or security verdicts.</summary>
public static class AiScanOverview
{
    public static bool IsRequested(string question)
    {
        var text = ProductQuestionBank.NormalizeQuestion(question);
        if (Regex.IsMatch(text, @"\b(why|investigate|assess|determine|malicious|compromised|safe|cause|effects?|remediate|fix)\b")) return false;
        return ReviewedHelpIntent.FeatureHelpTitle(question) == ReviewedHelpIntent.ScanResultsTitle
            || Regex.IsMatch(text,
                @"^(?:summari[sz]e (?:this|the|selected) scan\b|explain (?:this|the|selected) scan(?: results)?$|what (?:should|can) i review(?: next)?$|what should i do next$)");
    }

    public static string Build(AiFindingContext scan)
    {
        string? Value(string name) => scan.Fields.FirstOrDefault(f => f.Name == name)?.Value;
        var lines = new List<string> { "Recorded facts from the included scan snapshot [S1]" };
        foreach (var name in new[] { "Scan status", "Started at", "Completed at", "Changes", "Errors" })
            if (Value(name) is { } value) lines.Add($"{name}: {value}");
        if (lines.Count == 1) lines.Add("Run status, times and counts were not included.");
        var errors = int.TryParse(Value("Errors"), out var count) && count > 0;
        var rows = ReadRows(Value("File changes"));
        var expected = 0;
        var unreviewed = 0;
        if (Value("Change type") is { } type)
        {
            lines.Add("\nSelected file metadata:");
            lines.Add($"{Value("Relative path") ?? "Path not included"}: recorded change {type}.");
            AddReview(Value("Review status"));
            if (long.TryParse(Value("Baseline size"), out var before) && before >= 0
                && long.TryParse(Value("Recorded current size"), out var after) && after >= 0)
                lines.Add($"Recorded file sizes: {before} → {after} bytes; these are not scan totals or hashes.");
        }
        else if (rows != null)
        {
            var header = Value("File changes")!.Split('\n')[0];
            lines.Add("\n" + header);
            foreach (var row in rows)
            {
                lines.Add($"- {row.Path}: {row.Type}; recorded review: {row.Review}.");
                CountReview(row.Review);
            }
            if (rows.Count == 0) lines.Add("No individual changes were included in this list; use the recorded scan counts to establish scope.");
        }
        else lines.Add("\nIndividual file changes were not included or could not be read. I cannot explain each file from run totals alone.");
        lines.Add("\nRecommended next steps:");
        var steps = new List<string>();
        if (errors) steps.Add("Review this scan's errors before relying on coverage or treating missing changes as a clean result.");
        else if (Value("Scan status") is not { } status || !status.Equals("Completed", StringComparison.OrdinalIgnoreCase))
            steps.Add("Check the recorded scan status and completeness before relying on these results.");
        steps.Add("Use View diff and your edit/deployment history to inspect the actual changes.");
        if (unreviewed > 0) steps.Add("Review the included changes that are not marked expected. Mark as expected only after confirming they are legitimate; that records review, not proof of safety.");
        else if (expected > 0) steps.Add("The included reviewed changes are already marked expected; that decision does not prove safety or replace the baseline.");
        else steps.Add("Check each change's review status; no review decision can be inferred from totals or missing fields.");
        steps.Add("Keep unexpected changes under investigation. If restoration is appropriate, first check stored baseline copies and Restorable status, then review and confirm the intended action.");
        lines.AddRange(steps.Select((step, i) => $"{i + 1}. {step}"));
        lines.Add("\nLimits: this is a historical snapshot, not a live filesystem inspection or a vulnerability assessment. Hashes, sizes and change types cannot establish the exact edits, their cause, or whether files are safe. Security scanner findings are separate in Vulnerabilities. Ask for analysis with the relevant diff or finding included when you need an explanation or code fix. No files were changed.");
        if (Value("Diff excerpt") != null) lines.Add("A diff is included but was not interpreted by this factual overview. Ask to explain the diff to request analysis.");
        return string.Join("\n", lines);

        void AddReview(string? review)
        {
            lines.Add(review == null ? "Review status was not included." : $"Recorded review: {review}.");
            CountReview(review);
        }
        void CountReview(string? review)
        {
            if (review == "Expected") expected++;
            else if (review == "Needs review") unreviewed++;
        }
    }

    private static IReadOnlyList<AiScanChange>? ReadRows(string? value)
    {
        if (value == null) return null;
        var split = value.IndexOf('\n');
        if (split < 0) return null;
        var header = Regex.Match(value[..split], @"^Recorded file changes: ([0-9]+) of ([0-9]+) included; ([0-9]+) omitted\. Paths may be shortened\. Metadata only; no code or diff content\.$");
        if (!header.Success) return null;
        try
        {
            var rows = JsonSerializer.Deserialize<List<AiScanChange>>(value[(split + 1)..]);
            if (rows == null || rows.Count > AiScanChangeList.MaxRows
                || !int.TryParse(header.Groups[1].Value, out var included) || included != rows.Count
                || !int.TryParse(header.Groups[2].Value, out var total)
                || !int.TryParse(header.Groups[3].Value, out var omitted) || total < included || total - included != omitted
                || rows.Any(r => r == null || string.IsNullOrEmpty(r.Path) || r.Path.Length > 240
                    || string.IsNullOrEmpty(r.Type) || string.IsNullOrEmpty(r.Review))) return null;
            return rows;
        }
        catch (JsonException) { return null; }
    }
}
