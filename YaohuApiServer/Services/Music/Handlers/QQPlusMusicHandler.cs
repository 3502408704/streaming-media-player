namespace YaohuApiServer.Services.Music.Handlers;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using YaohuApiServer.Configuration;
using YaohuApiServer.Models;

/// <summary>QQ音乐增强版 — /api/music/qq_plus (支持VIP和自定义音质，内置歌词)</summary>
public class QQPlusMusicHandler : MusicApiBase, IMusicApiHandler
{
    public string PlatformCode => "qq_plus";

    public QQPlusMusicHandler(YaohuSettings settings) : base(settings) { }

    public async Task<(bool, string, List<SongItem>)> SearchAsync(string keyword, int page, int limit)
    {
        var url = _baseUrl + "/api/music/qq_plus?key=" + _apiKey
            + "&msg=" + Uri.EscapeDataString(keyword) + "&g=" + limit;
        var json = await GetAsync(url);
        if (json == null) return (false, "请求失败", new());

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!TryCode(root, out var err)) return (false, err, new());

            var songs = new List<SongItem>();
            var data = root.TryGetProperty("data", out var d) ? d : root;
            if (data.TryGetProperty("songs", out var list) && list.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in list.EnumerateArray())
                {
                    var mid = Str(item, "mid") ?? "";
                    var name = Str(item, "name") ?? "";
                    // 复合ID: mid|name (GetUrl时用name作为msg)
                    songs.Add(new SongItem
                    {
                        Id = mid + "|" + name,
                        Name = name,
                        Singer = Str(item, "singer") ?? "",
                        Album = Str(item, "album") ?? "",
                        Pic = Str(item, "picture"),
                        Mid = mid,
                    });
                }
            }
            return (true, "", songs);
        }
        catch { return (false, "解析失败", new()); }
    }

    public async Task<(bool, string, string)> GetUrlAsync(string id, string quality)
    {
        // ID格式: mid|name → 用name作为msg参数
        var parts = id.Split(new[] { '|' }, 2);
        var kw = parts.Length > 1 ? parts[1] : id;

        var url = _baseUrl + "/api/music/qq_plus?key=" + _apiKey
            + "&msg=" + Uri.EscapeDataString(kw) + "&n=1&size=" + quality;
        var json = await GetAsync(url);
        if (json == null) return (false, "请求失败", "");

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var data = root.TryGetProperty("data", out var d) ? d : root;
            var playUrl = Str(data, "musicurl")
                ?? (data.TryGetProperty("music_url", out var mu) ? Str(mu, "url") : null)
                ?? Str(data, "url") ?? Str(data, "play_url") ?? "";
            return (true, "", playUrl);
        }
        catch { return (false, "解析失败", ""); }
    }

    public Task<(bool, string, LyricResult?)> GetLyricAsync(string id)
        => Task.FromResult((false, "请先获取播放链接，歌词在响应中的 lrctxt 字段", (LyricResult?)null));
}
