using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;

namespace BPlay.Services;

public sealed record ReleaseAsset(string Name, string DownloadUrl);
public sealed record UpdateRelease(string Tag, string Name, string Notes, string HtmlUrl, IReadOnlyList<ReleaseAsset> Assets)
{
    public Version Version => ParseVersion(Tag);
    public static Version ParseVersion(string value)
    {
        string normalized = value.Trim().TrimStart('v', 'V');
        int dash = normalized.IndexOf('-');
        if (dash >= 0) normalized = normalized[..dash];
        return Version.TryParse(normalized, out var version) ? version : new Version(0, 0, 0);
    }
}

public sealed class UpdateService
{
    private const string ReleasesApi = "https://api.github.com/repos/coddervi/bplay/releases/latest";
    private static readonly HttpClient Client = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("BPlay-Updater/1.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    public async Task<UpdateRelease?> CheckAsync(CancellationToken cancellationToken = default)
    {
        using var response = await Client.GetAsync(ReleasesApi, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = json.RootElement;
        string tag = ReadString(root, "tag_name");
        if (string.IsNullOrWhiteSpace(tag)) return null;

        var assets = new List<ReleaseAsset>();
        if (root.TryGetProperty("assets", out var array) && array.ValueKind == JsonValueKind.Array)
            foreach (var item in array.EnumerateArray())
            {
                string name = ReadString(item, "name");
                string url = ReadString(item, "browser_download_url");
                if (!string.IsNullOrWhiteSpace(name) && Uri.TryCreate(url, UriKind.Absolute, out _))
                    assets.Add(new ReleaseAsset(name, url));
            }

        return new UpdateRelease(tag, ReadString(root, "name"), ReadString(root, "body"),
            ReadString(root, "html_url"), assets);
    }

    public async Task<string> DownloadAsync(UpdateRelease release, string destinationDirectory, CancellationToken cancellationToken = default)
    {
        var asset = release.Assets.FirstOrDefault(a =>
            a.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
            a.Name.EndsWith(".msi", StringComparison.OrdinalIgnoreCase) ||
            a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
        if (asset == null)
            throw new InvalidOperationException("В этом GitHub Release пока нет установщика .exe/.msi или архива .zip.");

        Directory.CreateDirectory(destinationDirectory);
        string destination = Path.Combine(destinationDirectory, Path.GetFileName(asset.Name));
        using var response = await Client.GetAsync(asset.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);
        await input.CopyToAsync(output, cancellationToken);
        return destination;
    }

    public static void OpenDownloadedFile(string path)
    {
        if (path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".msi", StringComparison.OrdinalIgnoreCase))
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        else
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
    }

    private static string ReadString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty : string.Empty;
}