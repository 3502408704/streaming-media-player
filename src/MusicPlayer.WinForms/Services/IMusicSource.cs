using System.Threading.Tasks;
using MusicPlayer.WinForms.Abstractions;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Services;

/// <summary>音乐源接口，所有音乐平台服务需实现此接口。</summary>
public interface IMusicSource
{
    string Name { get; }
    string Code { get; }
    Task<SearchResult> SearchAsync(string keyword, int page, int limit);
    Task<string?> GetSongUrlAsync(SongInfo song, string quality);
    Task<SongInfo?> GetSongInfoAsync(SongIdentifier identifier);
    Task<LyricData?> GetLyricAsync(SongIdentifier identifier);
}
