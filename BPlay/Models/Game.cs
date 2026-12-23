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
    public string? Description { get; set; }
    public string PlaytimeText => TimeSpan.FromSeconds(TotalSeconds).ToString(@"h\:mm");
}