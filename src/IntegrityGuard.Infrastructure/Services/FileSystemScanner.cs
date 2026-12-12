using IntegrityGuard.Application.Interfaces;
using IntegrityGuard.Application.Models;
using Microsoft.Extensions.Logging;

namespace IntegrityGuard.Infrastructure.Services;

public sealed class FileSystemScanner(
    IFileMetadataService metadataService,
    IPathSafetyService pathSafetyService,
    IExclusionService exclusionService,
    ILogger<FileSystemScanner> logger) : IFileSystemScanner
{
    public async IAsyncEnumerable<FileScanResult> ScanDirectoryAsync(
        string rootPath,
        IReadOnlyList<string> exclusionPatterns,
        IProgress<FileScanProgress>? progress = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(rootPath))
        {
            yield return CreateError(string.Empty, FileScanErrorCodes.DirectoryNotFound, $"Directory not found: {rootPath}");
            yield break;
        }

        var canonicalRoot = Path.GetFullPath(rootPath);
        var discovered = 0;
        var processed = 0;

        foreach (var relativePath in EnumerateRelativeFilePaths(canonicalRoot, exclusionPatterns, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            discovered++;

            var scanResult = await ProcessFileAsync(
                canonicalRoot,
                relativePath,
                cancellationToken);

            processed++;
            ReportProgress(progress, discovered, processed, relativePath);
            yield return scanResult;
        }
    }

    private async Task<FileScanResult> ProcessFileAsync(
        string canonicalRoot,
        string relativePath,
        CancellationToken cancellationToken)
    {
        string fullPath;
        try
        {
            fullPath = pathSafetyService.GetSafeFullPath(canonicalRoot, relativePath);
        }
        catch (Exception ex)
        {
            return CreateError(relativePath, FileScanErrorCodes.PathEscape, ex.Message);
        }

        if (!pathSafetyService.IsPathUnderRoot(canonicalRoot, fullPath))
        {
            return CreateError(relativePath, FileScanErrorCodes.PathEscape, "Resolved path escapes monitored root.");
        }

        if (IsReparsePointOutsideRoot(fullPath, canonicalRoot))
        {
            return CreateError(relativePath, FileScanErrorCodes.UnsupportedPath, "Reparse point resolves outside monitored root.");
        }

        try
        {
            var metadata = await metadataService.TryGetMetadataAsync(canonicalRoot, fullPath, cancellationToken);
            if (metadata is null)
            {
                return CreateError(relativePath, FileScanErrorCodes.FileNotFound, $"File disappeared or is inaccessible: {relativePath}");
            }

            return new FileScanResult { Metadata = metadata };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return CreateError(relativePath, ClassifyError(ex), FormatUserMessage(relativePath, ex));
        }
    }

    private IEnumerable<string> EnumerateRelativeFilePaths(
        string canonicalRoot,
        IReadOnlyList<string> exclusionPatterns,
        CancellationToken cancellationToken)
    {
        var pendingDirectories = new Queue<string>();
        pendingDirectories.Enqueue(canonicalRoot);

        while (pendingDirectories.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentDirectory = pendingDirectories.Dequeue();
            string relativeDirectory;

            try
            {
                relativeDirectory = currentDirectory.Equals(canonicalRoot, StringComparison.OrdinalIgnoreCase)
                    ? string.Empty
                    : pathSafetyService.NormalizeRelativePath(Path.GetRelativePath(canonicalRoot, currentDirectory));
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Skipping directory due to path normalization failure: {Directory}", currentDirectory);
                continue;
            }

            if (!string.IsNullOrEmpty(relativeDirectory)
                && exclusionService.IsExcluded(relativeDirectory, exclusionPatterns))
            {
                continue;
            }

            IEnumerable<string> entries;
            try
            {
                entries = Directory.EnumerateFileSystemEntries(currentDirectory);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Unable to enumerate directory: {Directory}", currentDirectory);
                continue;
            }

            foreach (var entry in entries)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string entryRelative;
                try
                {
                    entryRelative = pathSafetyService.NormalizeRelativePath(Path.GetRelativePath(canonicalRoot, entry));
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Skipping entry due to path normalization failure: {Entry}", entry);
                    continue;
                }

                if (exclusionService.IsExcluded(entryRelative, exclusionPatterns))
                {
                    continue;
                }

                if (Directory.Exists(entry))
                {
                    if (!IsReparsePointOutsideRoot(entry, canonicalRoot))
                    {
                        pendingDirectories.Enqueue(entry);
                    }

                    continue;
                }

                if (File.Exists(entry))
                {
                    yield return entryRelative;
                }
            }
        }
    }

    private bool IsReparsePointOutsideRoot(string path, string canonicalRoot)
    {
        try
        {
            var attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.ReparsePoint) == 0)
            {
                return false;
            }

            var target = Path.GetFullPath(path);
            return !pathSafetyService.IsPathUnderRoot(canonicalRoot, target);
        }
        catch
        {
            return true;
        }
    }

    private static void ReportProgress(IProgress<FileScanProgress>? progress, int discovered, int processed, string? currentFile)
    {
        progress?.Report(new FileScanProgress
        {
            FilesDiscovered = discovered,
            FilesProcessed = processed,
            CurrentFile = currentFile
        });
    }

    private static FileScanResult CreateError(string relativePath, string errorCode, string message)
    {
        return new FileScanResult
        {
            Error = new FileScanError
            {
                RelativePath = relativePath,
                ErrorCode = errorCode,
                Message = message
            }
        };
    }

    private static string ClassifyError(Exception ex) => ex switch
    {
        UnauthorizedAccessException => FileScanErrorCodes.AccessDenied,
        DirectoryNotFoundException => FileScanErrorCodes.DirectoryNotFound,
        FileNotFoundException => FileScanErrorCodes.FileNotFound,
        IOException { HResult: unchecked((int)0x80070020) } => FileScanErrorCodes.FileLocked,
        IOException => FileScanErrorCodes.IoError,
        _ => FileScanErrorCodes.MetadataError
    };

    private static string FormatUserMessage(string relativePath, Exception ex) => ex switch
    {
        UnauthorizedAccessException => $"Access denied while reading: {relativePath}",
        FileNotFoundException => $"File not found: {relativePath}",
        DirectoryNotFoundException => $"Directory not found: {relativePath}",
        IOException { HResult: unchecked((int)0x80070020) } => $"File is locked: {relativePath}",
        IOException => $"I/O error while reading: {relativePath}",
        _ => $"Error while reading: {relativePath}"
    };
}
