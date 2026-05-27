namespace YaohuApiServer.Services.Music.Handlers;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using YaohuApiServer.Configuration;
using YaohuApiServer.Models;

/// <summary>QQ音乐 全能解析 (v2) — /api/qqmusic/v2</summary>
public class QQMusicHandler : MusicApiBase, IMusicApiHandler
{
    public string PlatformCode => "qq";

    public QQMusicHandler(YaohuSettings settings) : base(settings) { }

    public async Task<(bool, string, List<SongItem>)> SearchAsync(string keyword, int page, int limit)
    {
        var url = _baseUrl + "/api/qqmusic/v2?key=" + _apiKey
            + "&type=so&word=" + Uri.EscapeDataString(keyword)
            + "&per_page=" + limit + "&page=" + page;
        var json = await GetAsync(url);
        if (json == null) return (false, "请求失败", new());

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!TryCode(root, out var err)) return (false, err, new());

            var songs = new List<SongItem>();
            if (root.TryGetProperty("data", out var data) && data.TryGetProperty("list", out var list) && list.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in list.EnumerateArray())
                {
                    var album = "";
                    if (item.TryGetProperty("album", out var albumEl) && albumEl.TryGetProperty("name", out var an))
                        album = an.GetString() ?? "";
                    songs.Add(new SongItem
                    {
                        Id = (Str(item, "mid") ?? "") + "|" + (Str(item, "title") ?? "") + "|" + (Str(item, "author") ?? ""),
                        Name = Str(item, "title") ?? "",
                        Singer = Str(item, "author") ?? "",
                        Album = album,
                        Pic = Str(item, "pic"),
                        Duration = Int(item, "interval"),
                        Mid = Str(item, "mid"),
                    });
                }
            }
            return (true, "", songs);
        }
        catch { return (false, "解析失败", new()); }
    }

    public async Task<(bool, string, string)> GetUrlAsync(string id, string quality)
    {
        var parts = id.Split(new[] { '|' }, 3);
        var mid = parts[0];
        var songName = parts.Length > 1 ? parts[1] : "";

        var url = _baseUrl + "/api/qqmusic/v2?key=" + _apiKey + "&type=url&mid=" + mid + "&size=" + quality + "&format=json";
        var json = await GetAsync(url);
        if (json == null) return (false, "请求失败", "");

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!TryCode(root, out var err))
            {
                if (!string.IsNullOrEmpty(songName)) return await FallbackToQQPlus(songName, quality);
                return (false, err, "");
            }
            if (root.TryGetProperty("data", out var data) && data.TryGetProperty("url", out var urlEl))
                return (true, "", urlEl.GetString() ?? "");
            if (root.TryGetProperty("url", out var direct))
                return (true, "", direct.GetString() ?? "");
            if (!string.IsNullOrEmpty(songName)) return await FallbackToQQPlus(songName, quality);
            return (false, "未获取到播放链接", "");
        }
        catch
        {
            if (!string.IsNullOrEmpty(songName)) return await FallbackToQQPlus(songName, quality);
            return (false, "解析失败", "");
        }
    }

    private async Task<(bool, string, string)> FallbackToQQPlus(string songName, string quality)
    {
        var fallback = new QQPlusMusicHandler(new YaohuSettings { BaseUrl = _baseUrl, ApiKey = _apiKey, TimeoutSeconds = 15 });
        return await fallback.GetUrlAsync(songName, quality);
    }

    public async Task<(bool, string, LyricResult?)> GetLyricAsync(string id)
    {
        var url = _baseUrl + "/api/qqmusic/v2?key=" + _apiKey + "&type=lrc&mid=" + id + "&format=json";
        string? json;
        using (var hc = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(15) })
        {
            hc.DefaultRequestHeaders.UserAgent.ParseAdd("YaohuApiServer/1.0");
            try { json = await hc.GetStringAsync(url); }
            catch { return (false, "请求失败", null); }
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!TryCode(root, out var err)) return (false, err, null);
            if (!root.TryGetProperty("data", out var data)) return (false, "未找到歌词数据", null);

            string lyric;
            string? tlyric = null;

            if (data.ValueKind == JsonValueKind.String)
            {
                // data 直接是歌词文本字符串
                lyric = data.GetString() ?? "";
            }
            else
            {
                // data 是对象: { lyric: "...", tlyric: "..." }
                lyric = Str(data, "lyric") ?? "";
                tlyric = Str(data, "tlyric");
            }

            return (true, "", new LyricResult { Lyric = lyric, TLyric = tlyric });
        }
        catch { return (false, "解析失败", null); }
    }
}
