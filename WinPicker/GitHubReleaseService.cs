using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WinPicker;

public sealed record GitHubReleaseAsset(string Name, long Size, Uri DownloadUrl, string ContentType);

public sealed record GitHubReleaseInfo(
    string TagName,
    string Name,
    DateTimeOffset? PublishedAt,
    string Body,
    Uri HtmlUrl,
    bool Draft,
    bool Prerelease,
    IReadOnlyList<GitHubReleaseAsset> Assets);

public sealed class GitHubReleaseService : IDisposable
{
    public const string LatestReleaseApiUrl = "https://api.github.com/repos/cyfomix-ui/WinPicker/releases/latest";
    private readonly HttpClient _client;
    private readonly Logger _logger;

    public GitHubReleaseService(Logger logger)
    {
        _logger = logger;
        _client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(10)
        };
        _client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("WinPicker", VersionInfoService.Current.NormalizedVersion));
        _client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        _client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
    }

    public async Task<GitHubReleaseInfo?> GetLatestReleaseAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _client.GetAsync(LatestReleaseApiUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                _logger.Warn($"GitHub latest release request failed. status={(int)response.StatusCode} reason={response.ReasonPhrase}");
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var dto = await JsonSerializer.DeserializeAsync<ReleaseDto>(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (dto is null || string.IsNullOrWhiteSpace(dto.TagName) || string.IsNullOrWhiteSpace(dto.HtmlUrl))
            {
                _logger.Warn("GitHub latest release response was incomplete.");
                return null;
            }

            if (!Uri.TryCreate(dto.HtmlUrl, UriKind.Absolute, out var htmlUrl) || !AppUpdateService.IsAllowedGitHubUrl(htmlUrl))
            {
                _logger.Warn("GitHub latest release response contained an invalid release URL.");
                return null;
            }

            var assets = new List<GitHubReleaseAsset>();
            foreach (var asset in dto.Assets ?? Array.Empty<AssetDto>())
            {
                if (string.IsNullOrWhiteSpace(asset.Name) || string.IsNullOrWhiteSpace(asset.BrowserDownloadUrl))
                    continue;
                if (!Uri.TryCreate(asset.BrowserDownloadUrl, UriKind.Absolute, out var downloadUrl) || !AppUpdateService.IsAllowedGitHubUrl(downloadUrl))
                    continue;
                assets.Add(new GitHubReleaseAsset(asset.Name, Math.Max(0, asset.Size), downloadUrl, asset.ContentType ?? string.Empty));
            }

            return new GitHubReleaseInfo(
                dto.TagName.Trim(),
                string.IsNullOrWhiteSpace(dto.Name) ? dto.TagName.Trim() : dto.Name.Trim(),
                dto.PublishedAt,
                dto.Body ?? string.Empty,
                htmlUrl,
                dto.Draft,
                dto.Prerelease,
                assets);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.Warn("GitHub latest release request timed out.");
            return null;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error("GitHub latest release request failed.", ex);
            return null;
        }
    }

    public void Dispose() => _client.Dispose();

    private sealed class ReleaseDto
    {
        [JsonPropertyName("tag_name")] public string? TagName { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("published_at")] public DateTimeOffset? PublishedAt { get; set; }
        [JsonPropertyName("body")] public string? Body { get; set; }
        [JsonPropertyName("html_url")] public string? HtmlUrl { get; set; }
        [JsonPropertyName("draft")] public bool Draft { get; set; }
        [JsonPropertyName("prerelease")] public bool Prerelease { get; set; }
        [JsonPropertyName("assets")] public AssetDto[]? Assets { get; set; }
    }

    private sealed class AssetDto
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("size")] public long Size { get; set; }
        [JsonPropertyName("browser_download_url")] public string? BrowserDownloadUrl { get; set; }
        [JsonPropertyName("content_type")] public string? ContentType { get; set; }
    }
}
