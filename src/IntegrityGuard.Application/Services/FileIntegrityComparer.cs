using IntegrityGuard.Application.Models;
using IntegrityGuard.Domain.Entities;
using IntegrityGuard.Domain.Enums;

namespace IntegrityGuard.Application.Services;

public static class FileIntegrityComparer
{
    public static IntegrityComparisonSummary Compare(
        IReadOnlyDictionary<string, BaselineFile> baselineByPath,
        IReadOnlyDictionary<string, FileMetadataSnapshot> currentByPath)
    {
        var entries = new List<IntegrityComparisonEntry>();
        var pendingDeleted = new List<BaselineFile>();
        var pendingAdded = new List<FileMetadataSnapshot>();

        foreach (var (path, baseline) in baselineByPath)
        {
            if (currentByPath.TryGetValue(path, out var current))
            {
                entries.Add(ClassifyCommonPath(path, baseline, current));
            }
            else
            {
                pendingDeleted.Add(baseline);
            }
        }

        foreach (var (path, current) in currentByPath)
        {
            if (!baselineByPath.ContainsKey(path))
            {
                pendingAdded.Add(current);
            }
        }

        MatchRenames(pendingDeleted, pendingAdded, entries);

        foreach (var baseline in pendingDeleted)
        {
            entries.Add(CreateEntry(
                FileChangeType.Deleted,
                baseline.RelativePath,
                baseline: baseline));
        }

        foreach (var current in pendingAdded)
        {
            entries.Add(CreateEntry(
                FileChangeType.Added,
                current.RelativePath,
                current: current));
        }

        return new IntegrityComparisonSummary
        {
            AddedCount = entries.Count(e => e.ChangeType == FileChangeType.Added),
            ModifiedCount = entries.Count(e => e.ChangeType == FileChangeType.Modified),
            DeletedCount = entries.Count(e => e.ChangeType == FileChangeType.Deleted),
            RenamedCount = entries.Count(e => e.ChangeType == FileChangeType.Renamed),
            PermissionChangedCount = entries.Count(e => e.ChangeType == FileChangeType.PermissionChanged),
            UnchangedCount = entries.Count(e => e.ChangeType == FileChangeType.Unchanged),
            Entries = entries
        };
    }

    private static IntegrityComparisonEntry ClassifyCommonPath(
        string path,
        BaselineFile baseline,
        FileMetadataSnapshot current)
    {
        var hashMatches = string.Equals(baseline.Sha256Hash, current.Sha256Hash, StringComparison.OrdinalIgnoreCase);
        var metadataMatches = string.Equals(
            FileMetadataFingerprint.FromBaselineFile(baseline),
            FileMetadataFingerprint.FromSnapshot(current),
            StringComparison.OrdinalIgnoreCase);

        if (hashMatches && metadataMatches)
        {
            return CreateEntry(FileChangeType.Unchanged, path, baseline, current);
        }

        if (hashMatches)
        {
            return CreateEntry(FileChangeType.PermissionChanged, path, baseline, current);
        }

        return CreateEntry(FileChangeType.Modified, path, baseline, current);
    }

    private static void MatchRenames(
        List<BaselineFile> pendingDeleted,
        List<FileMetadataSnapshot> pendingAdded,
        List<IntegrityComparisonEntry> entries)
    {
        var deletedByHash = pendingDeleted
            .GroupBy(f => f.Sha256Hash, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        var addedByHash = pendingAdded
            .GroupBy(f => f.Sha256Hash, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        foreach (var (hash, deletedFiles) in deletedByHash)
        {
            if (!addedByHash.TryGetValue(hash, out var addedFiles))
            {
                continue;
            }

            while (deletedFiles.Count > 0 && addedFiles.Count > 0)
            {
                var baseline = deletedFiles[0];
                var current = addedFiles[0];
                deletedFiles.RemoveAt(0);
                addedFiles.RemoveAt(0);
                pendingDeleted.Remove(baseline);
                pendingAdded.Remove(current);

                entries.Add(new IntegrityComparisonEntry
                {
                    ChangeType = FileChangeType.Renamed,
                    RelativePath = current.RelativePath,
                    PreviousRelativePath = baseline.RelativePath,
                    BaselineHash = baseline.Sha256Hash,
                    CurrentHash = current.Sha256Hash,
                    BaselineSize = baseline.FileSize,
                    CurrentSize = current.FileSize,
                    BaselineModifiedUtc = baseline.ModifiedUtc,
                    CurrentModifiedUtc = current.ModifiedUtc
                });
            }
        }
    }

    private static IntegrityComparisonEntry CreateEntry(
        FileChangeType changeType,
        string relativePath,
        BaselineFile? baseline = null,
        FileMetadataSnapshot? current = null)
    {
        return new IntegrityComparisonEntry
        {
            ChangeType = changeType,
            RelativePath = relativePath,
            PreviousRelativePath = null,
            BaselineHash = baseline?.Sha256Hash ?? current?.Sha256Hash,
            CurrentHash = current?.Sha256Hash ?? baseline?.Sha256Hash,
            BaselineSize = baseline?.FileSize ?? current?.FileSize,
            CurrentSize = current?.FileSize ?? baseline?.FileSize,
            BaselineModifiedUtc = baseline?.ModifiedUtc ?? current?.ModifiedUtc,
            CurrentModifiedUtc = current?.ModifiedUtc ?? baseline?.ModifiedUtc
        };
    }
}
