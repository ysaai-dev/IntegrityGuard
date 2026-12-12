namespace IntegrityGuard.Application.Services;

public static class FileContentClassifier
{
    public const int BinarySampleSize = 8192;
    public const long DefaultMaxTextDiffBytes = 2 * 1024 * 1024;

    public static bool IsLikelyBinary(ReadOnlySpan<byte> sample)
    {
        if (sample.IsEmpty)
        {
            return false;
        }

        if (sample.Contains((byte)0))
        {
            return true;
        }

        var controlCount = 0;
        foreach (var b in sample)
        {
            if (b is 9 or 10 or 13 or 32)
            {
                continue;
            }

            if (b < 32 || b == 127)
            {
                controlCount++;
            }
        }

        return controlCount * 10 > sample.Length;
    }

    public static bool TryReadTextFile(string path, long maxBytes, out string text, out string? error)
    {
        text = string.Empty;
        error = null;

        var info = new FileInfo(path);
        if (!info.Exists)
        {
            error = "File not found.";
            return false;
        }

        if (info.Length > maxBytes)
        {
            error = $"File is too large to diff ({info.Length:N0} bytes; limit {maxBytes:N0}).";
            return false;
        }

        var bytes = File.ReadAllBytes(path);
        if (IsLikelyBinary(bytes.AsSpan(0, Math.Min(bytes.Length, BinarySampleSize))))
        {
            error = "File appears to be binary.";
            return false;
        }

        text = System.Text.Encoding.UTF8.GetString(bytes);
        return true;
    }
}
