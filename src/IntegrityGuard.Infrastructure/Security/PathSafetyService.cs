using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Security;

public sealed class PathSafetyService : IPathSafetyService
{
    public string NormalizeRelativePath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return string.Empty;
        }

        var normalized = relativePath
            .Replace('\\', '/')
            .Trim()
            .TrimStart('/');

        while (normalized.Contains("//", StringComparison.Ordinal))
        {
            normalized = normalized.Replace("//", "/", StringComparison.Ordinal);
        }

        var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var safeSegments = new List<string>();

        foreach (var segment in segments)
        {
            if (segment == ".")
            {
                continue;
            }

            if (segment == "..")
            {
                throw new InvalidOperationException($"Path traversal detected in relative path: {relativePath}");
            }

            safeSegments.Add(segment);
        }

        return string.Join('/', safeSegments);
    }

    public bool IsPathUnderRoot(string rootPath, string candidatePath)
    {
        var canonicalRoot = GetCanonicalPath(rootPath);
        var canonicalCandidate = GetCanonicalPath(candidatePath);

        if (!canonicalCandidate.StartsWith(canonicalRoot, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (canonicalCandidate.Length == canonicalRoot.Length)
        {
            return true;
        }

        var nextChar = canonicalCandidate[canonicalRoot.Length];
        return nextChar is '\\' or '/';
    }

    public string GetSafeFullPath(string rootPath, string relativePath)
    {
        var normalizedRelative = NormalizeRelativePath(relativePath);
        var fullPath = Path.GetFullPath(Path.Combine(rootPath, normalizedRelative.Replace('/', Path.DirectorySeparatorChar)));

        if (!IsPathUnderRoot(rootPath, fullPath))
        {
            throw new InvalidOperationException($"Resolved path escapes monitored root: {relativePath}");
        }

        return fullPath;
    }

    public void EnsureSafeDestination(string rootPath, string relativePath)
    {
        _ = GetSafeFullPath(rootPath, relativePath);
    }

    public bool IsApplicationDataPath(string path, string applicationDataRoot)
    {
        var canonicalPath = GetCanonicalPath(path);
        var canonicalAppData = GetCanonicalPath(applicationDataRoot);
        return IsPathUnderRoot(canonicalAppData, canonicalPath) || canonicalPath.Equals(canonicalAppData, StringComparison.OrdinalIgnoreCase);
    }

    private static string GetCanonicalPath(string path)
    {
        var fullPath = Path.GetFullPath(path);

        if (OperatingSystem.IsWindows())
        {
            try
            {
                var fileInfo = new FileInfo(fullPath);
                if (fileInfo.Exists || Directory.Exists(fullPath))
                {
                    return fileInfo.FullName.TrimEnd('\\');
                }
            }
            catch
            {
                // Fall back to GetFullPath result.
            }
        }

        return fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }
}
