using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace QuickMicSwitcher;

internal readonly record struct GitHubReleaseInfo(string TagName, Version Version, string ReleaseUrl);

internal sealed class GitHubReleaseService
{
    private const string LatestReleaseApiUrl = "https://api.github.com/repos/Firexik/QuickMicSwitcher/releases/latest";
    private const string ReleasesPageUrl = "https://github.com/Firexik/QuickMicSwitcher/releases";
    private static readonly HttpClient Client = CreateClient();

    public async Task<GitHubReleaseInfo> GetLatestReleaseAsync(CancellationToken cancellationToken = default)
    {
        AppLogger.Debug(nameof(GitHubReleaseService), $"Fetching latest release from: {LatestReleaseApiUrl}");
        using var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseApiUrl);
        using var response = await Client.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            AppLogger.Warning(nameof(GitHubReleaseService), "Latest release endpoint returned 404 (no published release).");
            throw new InvalidOperationException("GitHub Releases does not contain a published release yet.");
        }

        if (!response.IsSuccessStatusCode)
        {
            AppLogger.Warning(
                nameof(GitHubReleaseService),
                $"Latest release endpoint failed: {(int)response.StatusCode} {response.ReasonPhrase}");
            throw new InvalidOperationException(
                $"GitHub release check failed ({(int)response.StatusCode} {response.ReasonPhrase}).");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<LatestReleaseResponse>(stream, cancellationToken: cancellationToken);

        if (payload is null || string.IsNullOrWhiteSpace(payload.TagName))
        {
            AppLogger.Warning(nameof(GitHubReleaseService), "Latest release payload is missing a tag name.");
            throw new InvalidOperationException("GitHub release response does not contain a valid tag.");
        }

        if (!TryParseVersion(payload.TagName, out var latestVersion))
        {
            AppLogger.Warning(
                nameof(GitHubReleaseService),
                $"Latest release tag has unsupported format: {payload.TagName}");
            throw new InvalidOperationException(
                $"Latest release tag '{payload.TagName}' does not contain a supported version format.");
        }

        var releaseUrl = string.IsNullOrWhiteSpace(payload.HtmlUrl) ? ReleasesPageUrl : payload.HtmlUrl;
        AppLogger.Info(
            nameof(GitHubReleaseService),
            $"Latest release resolved: tag={payload.TagName}, version={latestVersion}, url={releaseUrl}");
        return new GitHubReleaseInfo(payload.TagName, latestVersion, releaseUrl);
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.Add(
            new ProductInfoHeaderValue("QuickMicSwitcher", "1.0"));
        client.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    private static bool TryParseVersion(string input, out Version version)
    {
        version = new Version(0, 0);

        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var normalized = input.Trim();
        if (normalized.StartsWith("v", StringComparison.OrdinalIgnoreCase))
        {
            normalized = normalized[1..];
        }

        var metadataSeparatorIndex = normalized.IndexOfAny(['-', '+']);
        if (metadataSeparatorIndex >= 0)
        {
            normalized = normalized[..metadataSeparatorIndex];
        }

        var parts = normalized.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || parts.Length > 4)
        {
            return false;
        }

        var numericParts = new int[parts.Length];

        for (var i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], out numericParts[i]) || numericParts[i] < 0)
            {
                return false;
            }
        }

        version = parts.Length switch
        {
            2 => new Version(numericParts[0], numericParts[1]),
            3 => new Version(numericParts[0], numericParts[1], numericParts[2]),
            _ => new Version(numericParts[0], numericParts[1], numericParts[2], numericParts[3])
        };

        return true;
    }

    private sealed class LatestReleaseResponse
    {
        [JsonPropertyName("tag_name")]
        public string? TagName { get; init; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; init; }
    }
}
