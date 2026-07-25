using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace WinPicker;

public sealed record UpdateDownloadProgress(long BytesReceived, long? TotalBytes)
{
    public int Percent => TotalBytes is > 0 ? (int)Math.Clamp(BytesReceived * 100L / TotalBytes.Value, 0, 100) : 0;
}

public sealed record UpdateDownloadResult(string FilePath, bool HashAvailable, bool HashVerified, string? ExpectedHash, string ActualHash);

public sealed class UpdateDownloadService : IDisposable
{
    private readonly HttpClient _client;
    private readonly Logger _logger;

    public UpdateDownloadService(Logger logger)
    {
        _logger = logger;
        var handler = new HttpClientHandler { AllowAutoRedirect = false, AutomaticDecompression = DecompressionMethods.All };
        _client = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(10) };
        _client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("WinPicker", VersionInfoService.Current.NormalizedVersion));
    }

    public async Task<UpdateDownloadResult> DownloadAsync(
        GitHubReleaseAsset asset,
        GitHubReleaseAsset? checksumAsset,
        IProgress<UpdateDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        if (!AppUpdateService.IsAllowedGitHubUrl(asset.DownloadUrl))
            throw new InvalidOperationException(UiText.UpdateInvalidDownloadUrl);

        var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        Directory.CreateDirectory(downloads);
        var safeName = AppUpdateService.SanitizeFileName(asset.Name);
        var finalPath = CreateUniquePath(downloads, safeName);
        var tempPath = finalPath + ".download";

        try
        {
            using var response = await SendWithValidatedRedirectsAsync(asset.DownloadUrl, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength ?? (asset.Size > 0 ? asset.Size : null);
            await using var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await using var destination = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
            using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[81920];
            long received = 0;
            while (true)
            {
                var read = await source.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken).ConfigureAwait(false);
                if (read == 0)
                    break;
                await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                sha.AppendData(buffer, 0, read);
                received += read;
                progress?.Report(new UpdateDownloadProgress(received, total));
            }
            await destination.FlushAsync(cancellationToken).ConfigureAwait(false);

            var actualHash = Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();
            var expectedHash = checksumAsset is null ? null : await DownloadExpectedHashAsync(checksumAsset, safeName, cancellationToken).ConfigureAwait(false);
            var hashAvailable = !string.IsNullOrWhiteSpace(expectedHash);
            var verified = !hashAvailable || actualHash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase);
            if (!verified)
                throw new InvalidDataException(UiText.UpdateHashMismatch);

            File.Move(tempPath, finalPath);
            _logger.Info($"Update asset downloaded. file=\"{finalPath}\" sha256={actualHash} verified={hashAvailable}");
            return new UpdateDownloadResult(finalPath, hashAvailable, hashAvailable, expectedHash, actualHash);
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    private async Task<string?> DownloadExpectedHashAsync(GitHubReleaseAsset checksumAsset, string targetName, CancellationToken cancellationToken)
    {
        if (!AppUpdateService.IsAllowedGitHubUrl(checksumAsset.DownloadUrl))
            return null;
        using var response = await SendWithValidatedRedirectsAsync(checksumAsset.DownloadUrl, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        foreach (var line in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var match = Regex.Match(line, @"(?i)\b([a-f0-9]{64})\b(?:\s+[*]?(.+))?");
            if (!match.Success)
                continue;
            var listedName = match.Groups[2].Value.Trim();
            if (string.IsNullOrWhiteSpace(listedName) || Path.GetFileName(listedName).Equals(targetName, StringComparison.OrdinalIgnoreCase))
                return match.Groups[1].Value.ToLowerInvariant();
        }
        return null;
    }

    private async Task<HttpResponseMessage> SendWithValidatedRedirectsAsync(Uri initialUri, CancellationToken cancellationToken)
    {
        var uri = initialUri;
        for (var redirect = 0; redirect < 8; redirect++)
        {
            if (!AppUpdateService.IsAllowedGitHubUrl(uri))
                throw new InvalidOperationException(UiText.UpdateInvalidDownloadUrl);
            var response = await _client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            if ((int)response.StatusCode is >= 300 and < 400 && response.Headers.Location is not null)
            {
                var next = response.Headers.Location.IsAbsoluteUri ? response.Headers.Location : new Uri(uri, response.Headers.Location);
                response.Dispose();
                uri = next;
                continue;
            }
            return response;
        }
        throw new HttpRequestException("Too many redirects.");
    }

    private static string CreateUniquePath(string directory, string fileName)
    {
        var path = Path.Combine(directory, fileName);
        if (!File.Exists(path) && !File.Exists(path + ".download"))
            return path;
        var stem = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        for (var i = 1; i < 10000; i++)
        {
            path = Path.Combine(directory, $"{stem} ({i}){extension}");
            if (!File.Exists(path) && !File.Exists(path + ".download"))
                return path;
        }
        throw new IOException("Unable to create a unique download path.");
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }

    public void Dispose() => _client.Dispose();
}
