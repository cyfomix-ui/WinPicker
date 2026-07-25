namespace WinPicker;

public sealed record UpdateCheckResult(
    GitHubReleaseInfo Release,
    Version CurrentVersion,
    Version LatestVersion,
    GitHubReleaseAsset? DownloadAsset,
    GitHubReleaseAsset? ChecksumAsset,
    bool IsUpdateAvailable);

public sealed class AppUpdateService
{
    private readonly AppSettings _settings;
    private readonly Logger _logger;

    public AppUpdateService(AppSettings settings, Logger logger)
    {
        _settings = settings;
        _logger = logger;
    }

    public bool ShouldCheckAutomatically(DateTime utcNow)
    {
        if (!_settings.CheckForUpdatesOnStartup)
            return false;
        return !_settings.LastUpdateCheckUtc.HasValue || utcNow - _settings.LastUpdateCheckUtc.Value >= TimeSpan.FromHours(24);
    }

    public UpdateCheckResult? Evaluate(GitHubReleaseInfo release)
    {
        if (release.Draft || release.Prerelease)
            return null;
        if (!TryParseVersion(VersionInfoService.Current.NormalizedVersion, out var current) || !TryParseVersion(release.TagName, out var latest))
        {
            _logger.Warn($"Update version parse failed. current={VersionInfoService.Current.NormalizedVersion} latest={release.TagName}");
            return null;
        }

        var asset = SelectDownloadAsset(release.Assets);
        var checksum = asset is null ? null : SelectChecksumAsset(release.Assets, asset);
        return new UpdateCheckResult(release, current, latest, asset, checksum, latest > current);
    }

    public bool IsSkipped(string tagName) =>
        !string.IsNullOrWhiteSpace(_settings.SkippedUpdateVersion) &&
        NormalizeTag(_settings.SkippedUpdateVersion).Equals(NormalizeTag(tagName), StringComparison.OrdinalIgnoreCase);

    public void SkipVersion(string tagName)
    {
        _settings.SkippedUpdateVersion = NormalizeTag(tagName);
        SettingsService.Save(_settings, _logger);
    }

    public void MarkChecked(DateTime utcNow)
    {
        _settings.LastUpdateCheckUtc = utcNow;
        SettingsService.Save(_settings, _logger);
    }

    public static bool TryParseVersion(string? value, out Version version)
    {
        version = new Version(0, 0, 0, 0);
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var text = NormalizeTag(value);
        var dash = text.IndexOfAny(['-', '+']);
        if (dash >= 0)
            text = text[..dash];

        var parts = text.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length is < 1 or > 4)
            return false;

        var numbers = new int[4];
        for (var i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], out numbers[i]) || numbers[i] < 0)
                return false;
        }

        version = new Version(numbers[0], numbers[1], numbers[2], numbers[3]);
        return true;
    }

    public static string NormalizeTag(string? value) => (value ?? string.Empty).Trim().TrimStart('v', 'V');

    public static GitHubReleaseAsset? SelectDownloadAsset(IEnumerable<GitHubReleaseAsset> assets)
    {
        return assets
            .Where(a => IsDistributionAssetName(a.Name))
            .OrderBy(a => Path.GetExtension(a.Name).Equals(".zip", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenByDescending(a => ContainsX64(a.Name))
            .ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }

    public static GitHubReleaseAsset? SelectChecksumAsset(IEnumerable<GitHubReleaseAsset> assets, GitHubReleaseAsset selectedAsset)
    {
        var exactNames = new[]
        {
            selectedAsset.Name + ".sha256",
            Path.GetFileNameWithoutExtension(selectedAsset.Name) + ".sha256"
        };

        return assets.FirstOrDefault(a => exactNames.Any(n => a.Name.Equals(n, StringComparison.OrdinalIgnoreCase)))
            ?? assets.FirstOrDefault(a => a.Name.EndsWith(".sha256", StringComparison.OrdinalIgnoreCase) && a.Name.Contains("WinPicker", StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsAllowedGitHubUrl(Uri uri)
    {
        if (!uri.IsAbsoluteUri || !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            return false;
        var host = uri.IdnHost;
        return host.Equals("github.com", StringComparison.OrdinalIgnoreCase) ||
               host.EndsWith(".github.com", StringComparison.OrdinalIgnoreCase) ||
               host.Equals("githubusercontent.com", StringComparison.OrdinalIgnoreCase) ||
               host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase);
    }

    public static string SanitizeFileName(string fileName)
    {
        var name = Path.GetFileName(fileName ?? string.Empty);
        foreach (var c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        name = name.Replace('/', '_').Replace('\\', '_').Trim();
        return string.IsNullOrWhiteSpace(name) ? "WinPicker_Update.zip" : name;
    }

    private static bool IsDistributionAssetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || !name.StartsWith("WinPicker", StringComparison.OrdinalIgnoreCase))
            return false;
        if (name.EndsWith(".sha256", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            return false;
        var extension = Path.GetExtension(name);
        return extension.Equals(".zip", StringComparison.OrdinalIgnoreCase) || extension.Equals(".exe", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ContainsX64(string name) =>
        name.Contains("win-x64", StringComparison.OrdinalIgnoreCase) || name.Contains("x64", StringComparison.OrdinalIgnoreCase);
}
