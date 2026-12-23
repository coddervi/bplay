namespace BPlay.Models;

public class Game
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "Game";
    public string? ExePath { get; set; }
    public uint? SteamAppId { get; set; }
    public long TotalSeconds { get; set; }
    public DateTime? LastPlayed { get; set; }
    public string? ImageUrl { get; set; }
    public string? HeroImageUrl { get; set; }
    public string? Description { get; set; }
    public string? Developer { get; set; }
    public string? Publisher { get; set; }
    public string? Genre { get; set; }
    public string? ReleaseDate { get; set; }
    public string? InstallDirectory { get; set; }
    public string? Source { get; set; }
    public string? StoreUrl { get; set; }
    public bool IsInstalled { get; set; } = true;
    public string PlaytimeText => FormatPlaytime(TotalSeconds);
    public string LastPlayedText => LastPlayed.HasValue ? LastPlayed.Value.ToString("dd.MM.yyyy HH:mm") : "Ещё не запускалась";

    private static string FormatPlaytime(long seconds)
    {
        var time = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return time.TotalHours >= 1 ? $"{(int)time.TotalHours} ч {time.Minutes:D2} мин" : $"{time.Minutes} мин";
    }
}