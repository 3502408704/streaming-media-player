using MusicPlayer.WinForms.Abstractions;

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
    
    /// <summary>来源平台代码 (wyy/qq/kg/kw/mg/xmla)</summary>
    public string Platform { get; set; } = "";
    
    /// <summary>平台原始ID（非FakeID）</summary>
    public string PlatformId { get; set; } = "";
    
    /// <summary>获取歌曲标识符</summary>
    public SongIdentifier GetIdentifier() => new(Platform, PlatformId);
    
    public string DurationFormatted
    {
        get
        {
            var ts = TimeSpan.FromMilliseconds(DurationMs);
            return $"{(int)ts.TotalMinutes}:{ts.Seconds:D2}";
        }
    }
}
