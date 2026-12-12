namespace IntegrityGuard.Application.Services;

public static class FtpPathHelper
{
    public static string NormalizeRemotePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "/";
        }

        var normalized = path.Replace('\\', '/').Trim();
        if (!normalized.StartsWith('/'))
        {
            normalized = "/" + normalized;
        }

        while (normalized.Length > 1 && normalized.EndsWith('/'))
        {
            normalized = normalized[..^1];
        }

        return normalized;
    }

    public static string GetParentPath(string path)
    {
        var normalized = NormalizeRemotePath(path);
        if (normalized == "/")
        {
            return "/";
        }

        var lastSlash = normalized.LastIndexOf('/');
        return lastSlash <= 0 ? "/" : normalized[..lastSlash];
    }

    public static string CombineRemote(string directoryPath, string entryName)
    {
        var dir = NormalizeRemotePath(directoryPath);
        var name = entryName.Trim().Replace('\\', '/').Trim('/');
        if (string.IsNullOrEmpty(name) || name is "." or "..")
        {
            return dir;
        }

        return dir == "/" ? $"/{name}" : $"{dir}/{name}";
    }

    public static string GetRelativePath(string remoteRootPath, string fullRemotePath)
    {
        var root = NormalizeRemotePath(remoteRootPath);
        var full = NormalizeRemotePath(fullRemotePath);

        if (full.Equals(root, StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        var prefix = root == "/" ? "/" : root + "/";
        if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Remote path '{full}' is not under '{root}'.");
        }

        return full[prefix.Length..].Replace('/', Path.DirectorySeparatorChar);
    }
}
