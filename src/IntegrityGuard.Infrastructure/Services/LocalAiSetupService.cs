using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Downloads only the official Windows installer. Does not run it or change an existing runtime.</summary>
public sealed class LocalAiSetupService(HttpClient client, string cacheRoot) : ILocalAiSetupService, IDisposable
{
    private const long MaximumSize = 4L * 1024 * 1024 * 1024;
    private static readonly Uri Metadata = new("https://api.github.com/repos/ollama/ollama/releases/latest");

    public async Task<LocalAiSetupPackage> GetPackageAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        using var response = await GetAsync(Metadata, timeout.Token);
        await response.Content.LoadIntoBufferAsync(1024 * 1024, timeout.Token);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(timeout.Token));
        var root = json.RootElement;
        if (root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean())
            throw new InvalidDataException("No stable Ollama release is available.");
        var version = root.GetProperty("tag_name").GetString() ?? "";
        var asset = root.GetProperty("assets").EnumerateArray().Single(x => x.GetProperty("name").GetString() == "OllamaSetup.exe");
        var digest = asset.GetProperty("digest").GetString() ?? "";
        if (!digest.StartsWith("sha256:", StringComparison.Ordinal))
            throw new InvalidDataException("The official installer has no SHA-256 checksum. Download refused.");
        var package = new LocalAiSetupPackage(version, new Uri(asset.GetProperty("browser_download_url").GetString()!),
            asset.GetProperty("size").GetInt64(), digest[7..]);
        Validate(package);
        return package;
    }

    public async Task<string> DownloadAsync(LocalAiSetupPackage package, IProgress<LocalAiSetupProgress> progress, CancellationToken cancellationToken)
    {
        Validate(package);
        var folder = Path.Combine(Path.GetFullPath(cacheRoot), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var partial = Path.Combine(folder, "OllamaSetup.exe.partial");
        var complete = Path.Combine(folder, "OllamaSetup.exe");
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(folder)!);
            if (drive.AvailableFreeSpace < package.SizeBytes + 4L * 1024 * 1024 * 1024)
                throw new IOException("Not enough disk space for the installer and at least 4 GiB of runtime space. Models need additional space.");
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromMinutes(30));
            using var response = await GetAsync(package.DownloadUri, timeout.Token);
            if (response.Content.Headers.ContentLength is { } length && length != package.SizeBytes)
                throw new InvalidDataException("Installer size differs from the official release metadata.");
            await using var input = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long received = 0;
            await using (var output = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
            {
                var buffer = new byte[81920];
                var lastProgress = Environment.TickCount64;
                progress.Report(new(0, package.SizeBytes, "Downloading official Ollama installer…"));
                int count;
                while ((count = await input.ReadAsync(buffer, timeout.Token)) > 0)
                {
                    received += count;
                    if (received > package.SizeBytes) throw new InvalidDataException("Installer exceeds the published size.");
                    hash.AppendData(buffer, 0, count);
                    await output.WriteAsync(buffer.AsMemory(0, count), timeout.Token);
                    if (Environment.TickCount64 - lastProgress >= 200)
                    {
                        progress.Report(new(received, package.SizeBytes, "Downloading official Ollama installer…"));
                        lastProgress = Environment.TickCount64;
                    }
                }
            }
            timeout.Token.ThrowIfCancellationRequested();
            if (received != package.SizeBytes || !Convert.ToHexString(hash.GetHashAndReset()).Equals(package.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Installer checksum or size verification failed. The installer was not opened.");
            File.Move(partial, complete);
            progress.Report(new(received, package.SizeBytes, "Download verified. Opening Ollama setup…"));
            return complete;
        }
        catch
        {
            // These are only files created by this operation, never existing Ollama files/models.
            if (File.Exists(partial)) File.Delete(partial);
            if (!File.Exists(complete)) Directory.Delete(folder);
            throw;
        }
    }

    private static void Validate(LocalAiSetupPackage package)
    {
        if (!Regex.IsMatch(package.Version, @"^v[0-9]+\.[0-9]+\.[0-9]+$", RegexOptions.CultureInvariant)
            || package.SizeBytes <= 0 || package.SizeBytes > MaximumSize
            || !Regex.IsMatch(package.Sha256, "^[a-fA-F0-9]{64}$", RegexOptions.CultureInvariant)
            || package.DownloadUri.AbsoluteUri != $"https://github.com/ollama/ollama/releases/download/{package.Version}/OllamaSetup.exe")
            throw new InvalidDataException("The official installer metadata could not be verified.");
    }

    private async Task<HttpResponseMessage> GetAsync(Uri uri, CancellationToken ct)
    {
        for (var redirects = 0; redirects < 5; redirects++)
        {
            if (uri.Scheme != "https" || !string.IsNullOrEmpty(uri.UserInfo) || !uri.IsDefaultPort
                || uri.Host is not ("api.github.com" or "github.com" or "release-assets.githubusercontent.com" or "objects.githubusercontent.com"))
                throw new InvalidDataException("Unsupported installer download location.");
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.UserAgent.ParseAdd("IntegrityGuard-LocalAI-Setup/1.0");
            var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (response.StatusCode is HttpStatusCode.MovedPermanently or HttpStatusCode.Redirect or HttpStatusCode.SeeOther
                or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect)
            {
                var next = response.Headers.Location;
                response.Dispose();
                if (next == null) throw new InvalidDataException("Installer redirect has no destination.");
                uri = new Uri(uri, next);
                continue;
            }
            if (!response.IsSuccessStatusCode) { response.Dispose(); throw new HttpRequestException("The official download server returned an error."); }
            return response;
        }
        throw new InvalidDataException("Too many installer redirects.");
    }

    public void Dispose() => client.Dispose();
}
