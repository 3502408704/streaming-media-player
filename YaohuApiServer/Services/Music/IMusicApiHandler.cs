namespace YaohuApiServer.Services.Music;
using System.Collections.Generic;
using System.Threading.Tasks;
using YaohuApiServer.Models;

/// <summary>
/// 音乐平台API处理器接口 — 每个平台一个实现类
/// </summary>
public interface IMusicApiHandler
{
    /// <summary>平台代码 (与前端约定一致)</summary>
    string PlatformCode { get; }

    /// <summary>搜索歌曲</summary>
    Task<(bool success, string error, List<SongItem> songs)> SearchAsync(string keyword, int page = 1, int limit = 30);

    /// <summary>获取播放链接</summary>
    Task<(bool success, string error, string url)> GetUrlAsync(string id, string quality = "hq");

    /// <summary>获取歌词 (可选)</summary>
    Task<(bool success, string error, LyricResult? lyric)> GetLyricAsync(string id);
}
