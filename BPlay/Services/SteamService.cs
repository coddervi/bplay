using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using BPlay.Models;

namespace BPlay.Services;

public class SteamService
{
    private static readonly HttpClient Http = new();

    public async Task<string?> LoginAsync()
    {
        const int port = 48731;
        using var listener = new HttpListener();
        string callback = $"http://127.0.0.1:{port}/";
        listener.Prefixes.Add(callback);
        listener.Start();
        string url = "https://steamcommunity.com/openid/login?openid.ns=http://specs.openid.net/auth/2.0&openid.mode=checkid_setup&openid.return_to=" + Uri.EscapeDataString(callback) + "&openid.realm=" + Uri.EscapeDataString(callback) + "&openid.identity=http://specs.openid.net/auth/2.0/identifier_select&openid.claimed_id=http://specs.openid.net/auth/2.0/identifier_select";
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        var ctx = await listener.GetContextAsync().WaitAsync(TimeSpan.FromMinutes(3));
        var values = System.Web.HttpUtility.ParseQueryString(ctx.Request.Url?.Query ?? "");
        string? claimed = values["openid.claimed_id"];
        bool valid = false;
        if (values["openid.mode"] == "id_res" && claimed != null)
        {
            var form = new List<KeyValuePair<string, string>>();
            foreach (string? key in values.AllKeys)
                if (key != null && key.StartsWith("openid.", StringComparison.Ordinal) && key != "openid.mode")
                    form.Add(new(key, values[key] ?? ""));
            form.Add(new("openid.mode", "check_authentication"));
            using var verify = await Http.PostAsync("https://steamcommunity.com/openid/login", new FormUrlEncodedContent(form));
            valid = verify.IsSuccessStatusCode && (await verify.Content.ReadAsStringAsync()).Contains("is_valid:true", StringComparison.OrdinalIgnoreCase);
        }
        var html = Encoding.UTF8.GetBytes(valid
            ? "<html><body style='background:#15151d;color:white;font-family:sans-serif'><h2>Steam connected. Close this tab.</h2></body></html>"
            : "<html><body style='background:#15151d;color:white;font-family:sans-serif'><h2>Steam login could not be verified.</h2></body></html>");
        ctx.Response.ContentType = "text/html";
        await ctx.Response.OutputStream.WriteAsync(html);
        ctx.Response.Close();
        if (!valid) return null;
        var match = Regex.Match(claimed!, @"https://steamcommunity\.com/openid/id/(\d+)");
        return match.Success ? match.Groups[1].Value : null;
    }

    public async Task<List<Game>> GetGamesAsync(string steamId)
    {
        string key = SteamApiKeyProvider.GetKey();
        string url = $"https://api.steampowered.com/IPlayerService/GetOwnedGames/v1/?key={Uri.EscapeDataString(key)}&steamid={Uri.EscapeDataString(steamId)}&include_appinfo=true&include_played_free_games=true&format=json";
        using var response = await Http.GetAsync(url);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        if (!json.RootElement.TryGetProperty("response", out var root) || !root.TryGetProperty("games", out var games) || games.ValueKind != JsonValueKind.Array)
            return [];
        var result = new List<Game>();
        foreach (var item in games.EnumerateArray())
        {
            uint appId = item.TryGetProperty("appid", out var app) ? app.GetUInt32() : 0;
            string name = item.TryGetProperty("name", out var nm) ? nm.GetString() ?? "Steam game" : "Steam game";
            long seconds = item.TryGetProperty("playtime_forever", out var pt) ? (long)pt.GetInt64() * 60 : 0;
            if (appId != 0) result.Add(new Game { Name = name, SteamAppId = appId, TotalSeconds = seconds });
        }
        return result;
    }

    public async Task EnrichGameAsync(Game game)
    {
        if (!game.SteamAppId.HasValue) return;
        try
        {
            string url = $"https://store.steampowered.com/api/appdetails?appids={game.SteamAppId.Value}&l=russian";
            using var response = await Http.GetAsync(url);
            response.EnsureSuccessStatusCode();
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (!doc.RootElement.TryGetProperty(game.SteamAppId.Value.ToString(), out var app) ||
                !app.TryGetProperty("data", out var data)) return;
            if (data.TryGetProperty("name", out var name)) game.Name = name.GetString() ?? game.Name;
            if (data.TryGetProperty("header_image", out var image)) game.ImageUrl = image.GetString();
            if (data.TryGetProperty("short_description", out var description)) game.Description = description.GetString();
        }
        catch { /* Metadata is optional; the imported game remains usable offline. */ }
    }

    public async Task EnrichGamesAsync(IEnumerable<Game> games)
    {
        using var gate = new SemaphoreSlim(5);
        var tasks = games.Where(g => g.SteamAppId.HasValue && string.IsNullOrWhiteSpace(g.ImageUrl))
            .Select(async game => { await gate.WaitAsync(); try { await EnrichGameAsync(game); } finally { gate.Release(); } });
        await Task.WhenAll(tasks);
    }
}