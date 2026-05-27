namespace YaohuApiServer.Services.Music;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using YaohuApiServer.Configuration;
using YaohuApiServer.Models;
using YaohuApiServer.Services.Music.Handlers;

/// <summary>
/// 音乐API聚合器 — 根据平台代码自动路由到对应的 Handler
/// 每个平台一个独立 Handler 类，方便维护和扩展
/// </summary>
public class MusicApiAggregator
{
    private readonly Dictionary<string, IMusicApiHandler> _handlers = new();

    public MusicApiAggregator(YaohuSettings settings)
    {
        // 注册所有音乐平台 Handler（一个平台一个类）
        Register(new QQMusicHandler(settings));
        Register(new QQPlusMusicHandler(settings));
        Register(new KugouMusicHandler(settings));
        Register(new KuwoMusicHandler(settings));
        Register(new AppleMusicHandler(settings));
        Register(new XimalayaMusicHandler(settings));
        Register(new TidalMusicHandler(settings));
        Register(new NeteaseMusicHandler(settings));
            Register(new WyyMusicHandler(settings));
    }

    private void Register(IMusicApiHandler handler)
        => _handlers[handler.PlatformCode] = handler;

    /// <summary>获取指定平台的处理器</summary>
    public IMusicApiHandler? GetHandler(string platformCode)
        => _handlers.TryGetValue(platformCode, out var h) ? h : null;

    /// <summary>判断是否支持该平台</summary>
    public bool IsSupported(string platformCode)
        => _handlers.ContainsKey(platformCode);

    /// <summary>获取所有已注册的平台列表</summary>
    public List<string> GetPlatformCodes()
        => _handlers.Keys.ToList();

    /// <summary>搜索歌曲（自动路由到对应 Handler）</summary>
    public async Task<(bool success, string error, List<SongItem> songs)> SearchAsync(
        string platform, string keyword, int page = 1, int limit = 30)
    {
        var handler = GetHandler(platform);
        if (handler == null)
            return (false, "不支持的平台: " + platform, new List<SongItem>());
        return await handler.SearchAsync(keyword, page, limit);
    }

    /// <summary>获取播放链接（自动路由到对应 Handler）</summary>
    public async Task<(bool success, string error, string url)> GetUrlAsync(
        string platform, string id, string quality = "hq")
    {
        var handler = GetHandler(platform);
        if (handler == null)
            return (false, "不支持的平台: " + platform, "");
        return await handler.GetUrlAsync(id, quality);
    }

    /// <summary>获取歌词（自动路由到对应 Handler）</summary>
    public async Task<(bool success, string error, LyricResult? lyric)> GetLyricAsync(
        string platform, string id)
    {
        var handler = GetHandler(platform);
        if (handler == null)
            return (false, "不支持的平台: " + platform, null);
        return await handler.GetLyricAsync(id);
    }
}

