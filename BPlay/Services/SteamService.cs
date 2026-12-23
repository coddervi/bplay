using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using BPlay.Models;

namespace BPlay.Services;

/// <summary>
/// BPlay's own library importer. Steam is treated only as one installed-games source;
/// the launcher keeps its own records and can launch games directly by executable path.
/// </summary>
public sealed class SteamService
{
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("BPlay/2.0 (Windows game library)");
        return client;
    }

    public Task<List<Game>> ScanInstalledGamesAsync() => Task.Run(ScanInstalledGames);

    public async Task EnrichMetadataAsync(IEnumerable<Game> games, CancellationToken cancellationToken = default)
    {
        foreach (var game in games.Where(g => g.SteamAppId.HasValue))
        {
            cancellationToken.ThrowIfCancellationRequested();
            uint id = game.SteamAppId!.Value;
            // Direct CDN URLs avoid depending on the local Steam artwork cache.
            game.ImageUrl = $"https://cdn.akamai.steamstatic.com/steam/apps/{id}/library_600x900.jpg";
            game.HeroImageUrl = $"https://cdn.akamai.steamstatic.com/steam/apps/{id}/library_hero.jpg";
            game.StoreUrl = $"https://store.steampowered.com/app/{id}/";
            try
            {
                string json = await Http.GetStringAsync($"https://store.steampowered.com/api/appdetails?appids={id}&l=russian", cancellationToken);
                using var doc = JsonDocument.Parse(json);
                if (!doc.RootElement.TryGetProperty(id.ToString(), out var app) ||
                    !app.TryGetProperty("success", out var success) || !success.GetBoolean() ||
                    !app.TryGetProperty("data", out var data)) continue;

                game.Name = Read(data, "name", game.Name);
                game.Description = Read(data, "short_description", game.Description ?? "Описание пока недоступно.");
                game.Developer = ReadArray(data, "developers");
                game.Publisher = ReadArray(data, "publishers");
                game.Genre = ReadGenres(data);
                game.ReleaseDate = data.TryGetProperty("release_date", out var release) ? Read(release, "date", "") : "";
                string header = Read(data, "header_image", "");
                if (Uri.TryCreate(header, UriKind.Absolute, out _)) game.ImageUrl = header;
            }
            catch
            {
                game.Description ??= "Игра импортирована в библиотеку BPlay.";
            }
        }
    }

    private static List<Game> ScanInstalledGames()
    {
        var results = new Dictionary<uint, Game>();
        foreach (string steamRoot in FindSteamRoots())
        {
            string steamApps = Path.Combine(steamRoot, "steamapps");
            if (!Directory.Exists(steamApps)) continue;
            foreach (string manifest in Directory.EnumerateFiles(steamApps, "appmanifest_*.acf", SearchOption.TopDirectoryOnly))
            {
                try
                {
                    string text = File.ReadAllText(manifest);
                    string fileId = Path.GetFileNameWithoutExtension(manifest)["appmanifest_".Length..];
                    if (!uint.TryParse(fileId, out uint appId)) continue;
                    string name = ReadVdfValue(text, "name") ?? $"Steam App {appId}";
                    string installDir = ReadVdfValue(text, "installdir") ?? name;
                    string gameFolder = Path.Combine(steamApps, "common", installDir);
                    string? executable = FindLikelyExecutable(gameFolder, name);
                    results[appId] = new Game
                    {
                        Name = name, SteamAppId = appId, ExePath = executable,
                        InstallDirectory = Directory.Exists(gameFolder) ? gameFolder : null,
                        Source = "Steam import",
                        IsInstalled = Directory.Exists(gameFolder),
                        ImageUrl = $"https://cdn.akamai.steamstatic.com/steam/apps/{appId}/library_600x900.jpg",
                        HeroImageUrl = $"https://cdn.akamai.steamstatic.com/steam/apps/{appId}/library_hero.jpg",
                        StoreUrl = $"https://store.steampowered.com/app/{appId}/",
                        Description = "Загружаем описание игры…"
                    };
                }
                catch { }
            }
        }
        return results.Values.OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private static string? FindLikelyExecutable(string folder, string gameName)
    {
        if (!Directory.Exists(folder)) return null;
        try
        {
            var files = Directory.EnumerateFiles(folder, "*.exe", SearchOption.TopDirectoryOnly)
                .Where(p => !Path.GetFileName(p).Equals("UnityCrashHandler64.exe", StringComparison.OrdinalIgnoreCase)
                    && !Path.GetFileName(p).Equals("unins000.exe", StringComparison.OrdinalIgnoreCase)
                    && !Path.GetFileName(p).Equals("Launcher.exe", StringComparison.OrdinalIgnoreCase))
                .ToList();
            return files.OrderByDescending(p => Similarity(Path.GetFileNameWithoutExtension(p), gameName)).FirstOrDefault();
        }
        catch { return null; }
    }

    private static int Similarity(string a, string b) =>
        string.Equals(a, b, StringComparison.OrdinalIgnoreCase) ? 2 :
        a.Contains(b, StringComparison.OrdinalIgnoreCase) || b.Contains(a, StringComparison.OrdinalIgnoreCase) ? 1 : 0;

    private static IEnumerable<string> FindSteamRoots()
    {
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string? registryPath = null;
        try
        {
            registryPath = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string
                ?? Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string
                ?? Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam", "InstallPath", null) as string;
        }
        catch { }
        AddRoot(registryPath);
        AddRoot(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
        AddRoot(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam"));
        foreach (string root in roots.ToArray())
        {
            string folders = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(folders)) continue;
            try
            {
                string content = File.ReadAllText(folders);
                foreach (Match match in Regex.Matches(content, "\"path\"\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase))
                    AddRoot(match.Groups[1].Value.Replace(@"\\", @"\"));
            }
            catch { }
        }
        return roots;
        void AddRoot(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            path = Environment.ExpandEnvironmentVariables(path.Trim().Replace('/', Path.DirectorySeparatorChar));
            if (Directory.Exists(Path.Combine(path, "steamapps"))) roots.Add(Path.GetFullPath(path));
        }
    }

    private static string? ReadVdfValue(string content, string key)
    {
        var match = Regex.Match(content, "\"" + Regex.Escape(key) + "\"\\s*\"((?:\\\\.|[^\"])*)\"", RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value.Replace("\\\"", "\"").Replace("\\\\", "\\") : null;
    }

    private static string Read(JsonElement element, string property, string fallback) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? fallback : fallback;

    private static string? ReadArray(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Array
            ? string.Join(", ", value.EnumerateArray().Select(x => x.GetString()).Where(x => !string.IsNullOrWhiteSpace(x))) : null;

    private static string? ReadGenres(JsonElement data)
    {
        if (!data.TryGetProperty("genres", out var genres) || genres.ValueKind != JsonValueKind.Array) return null;
        return string.Join(", ", genres.EnumerateArray().Select(x => Read(x, "description", "")).Where(x => x.Length > 0));
    }
}