using System.Threading.Tasks;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Services;

public interface IMusicSource
{
    string Name { get; }
    string Code { get; }
    Task<SearchResult> SearchAsync(string keyword, int page, int limit);
    Task<string?> GetSongUrlAsync(long songId, string quality);
    Task<SongInfo?> GetSongInfoAsync(long songId);
    Task<LyricData?> GetLyricAsync(long songId);
}
