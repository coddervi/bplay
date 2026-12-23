using System.Text.RegularExpressions;
using Microsoft.Win32;
using BPlay.Models;

namespace BPlay.Services;

/// <summary>
/// Reads Steam's local library metadata. No Steam Web API key, account login or network requests.
/// </summary>
public sealed class SteamService
{
    public Task<List<Game>> ScanInstalledGamesAsync() => Task.Run(ScanInstalledGames);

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
                    string cache = Path.Combine(steamRoot, "appcache", "librarycache");

                    string? artwork = FindArtwork(cache, appId);
                    results[appId] = new Game
                    {
                        Name = name,
                        SteamAppId = appId,
                        ImageUrl = artwork,
                        Description = Directory.Exists(gameFolder)
                            ? "Установлена в Steam · " + installDir
                            : "Запись найдена в локальной библиотеке Steam"
                    };
                }
                catch
                {
                    // Ignore a damaged or temporarily locked manifest and continue scanning.
                }
            }
        }

        return results.Values.OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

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
                foreach (Match match in Regex.Matches(content, "\\\"path\\\"\\s*\\\"([^\\\"]+)\\\"", RegexOptions.IgnoreCase))
                {
                    string path = match.Groups[1].Value.Replace(@"\\", @"\");
                    AddRoot(path);
                }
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
        var match = Regex.Match(content, "\\\"" + Regex.Escape(key) + "\\\"\\s*\\\"((?:\\\\.|[^\\\"])*)\\\"", RegexOptions.IgnoreCase);
        if (!match.Success) return null;
        return match.Groups[1].Value.Replace("\\\"", "\\\"").Replace("\\\\", "\\");
    }

    private static string? FindArtwork(string cacheFolder, uint appId)
    {
        if (!Directory.Exists(cacheFolder)) return null;
        string[] candidates =
        [
            Path.Combine(cacheFolder, $"{appId}_header.jpg"),
            Path.Combine(cacheFolder, $"{appId}_library_600x900.jpg"),
            Path.Combine(cacheFolder, $"{appId}_library.jpg"),
            Path.Combine(cacheFolder, $"{appId}_library_hero.jpg")
        ];

        string? file = candidates.FirstOrDefault(File.Exists);
        return file == null ? null : new Uri(file).AbsoluteUri;
    }
}