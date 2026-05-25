namespace MusicPlayer.WinForms.Models;

public class SongInfo
{
    public long SongId { get; set; }
    public string SongName { get; set; } = "";
    public string ArtistName { get; set; } = "";
    public string? AlbumName { get; set; }
    public long? AlbumId { get; set; }
    public long DurationMs { get; set; }
    public string? CoverUrl { get; set; }
    public string? MusicUrl { get; set; }
    public string DurationFormatted
    {
        get
        {
            var ts = TimeSpan.FromMilliseconds(DurationMs);
            return $"{(int)ts.TotalMinutes}:{ts.Seconds:D2}";
        }
    }
}
