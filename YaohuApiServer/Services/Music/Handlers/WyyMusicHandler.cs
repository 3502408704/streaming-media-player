namespace YaohuApiServer.Services.Music.Handlers;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using YaohuApiServer.Configuration;
using YaohuApiServer.Models;

/// <summary>网易云音乐 — 对接独立音乐API (47.112.221.5:12000)</summary>
public class WyyMusicHandler : MusicApiBase, IMusicApiHandler
{
    private readonly HttpClient _lyricHttp;
    private readonly string _lyricBase = "http://47.112.221.5:12000/music/api.php";

    public string PlatformCode => "wyy";

    public WyyMusicHandler(YaohuSettings settings) : base(settings)
    {
        _lyricHttp = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        _lyricHttp.DefaultRequestHeaders.UserAgent.ParseAdd("YaohuApiServer/1.1");
    }

    public async Task<(bool, string, List<SongItem>)> SearchAsync(string keyword, int page, int limit)
    {
        var url = _lyricBase + "?action=search&platform=wyy&keyword=" + Uri.EscapeDataString(keyword);
        var json = await GetFromNewApi(url);
        if (json == null) return (false, "请求失败", new());

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("error", out var err)) return (false, err.GetString() ?? "错误", new());
            if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                return (false, "无数据", new());

            var songs = new List<SongItem>();
            foreach (var item in data.EnumerateArray())
            {
                var songUrl = Str(item, "url") ?? "";
                songs.Add(new SongItem
                {
                    Id = GetId(item),
                    Name = Str(item, "name") ?? "",
                    Singer = Str(item, "singer") ?? "",
                    Album = Str(item, "album") ?? "",
                    Pic = Str(item, "pic"),
                    Duration = (int)(GetDouble(item, "duration") * 1000),
                    DirectUrl = songUrl,
                });
                if (songs.Count >= limit) break;
            }
            return (true, "", songs);
        }
        catch { return (false, "解析失败", new()); }
    }

    public async Task<(bool, string, string)> GetUrlAsync(string id, string quality)
    {
        var url = _lyricBase + "?action=url&platform=wyy&id=" + id;
        var json = await GetFromNewApi(url);
        if (json == null) return (false, "请求失败", "");

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("url", out var urlEl))
                return (true, "", urlEl.GetString() ?? "");
            if (root.TryGetProperty("error", out var err))
                return (false, err.GetString() ?? "错误", "");
            return (false, "无播放链接", "");
        }
        catch { return (false, "解析失败", ""); }
    }

    public async Task<(bool, string, LyricResult?)> GetLyricAsync(string id)
    {
        var url = _lyricBase + "?action=lyric&platform=wyy&id=" + id;
        var json = await GetFromNewApi(url);
        if (json == null) return (false, "请求失败", null);

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!root.TryGetProperty("data", out var data)) return (false, "无歌词数据", null);
            var lyric = Str(data, "lyric") ?? "";
            var tlyric = Str(data, "tlyric");
            return (true, "", new LyricResult { Lyric = lyric, TLyric = tlyric });
        }
        catch { return (false, "解析失败", null); }
    }

    private async Task<string?> GetFromNewApi(string url)
    {
        try { return await _lyricHttp.GetStringAsync(url); }
        catch (Exception e) { Console.Error.WriteLine("[WyyAPI] " + e.Message); return null; }
    }

    private static string? GetId(JsonElement el)
    {
        if (el.TryGetProperty("id", out var v))
        {
            if (v.ValueKind == JsonValueKind.String) return v.GetString();
            if (v.ValueKind == JsonValueKind.Number) return v.GetInt64().ToString();
        }
        return null;
    }

    private static double GetDouble(JsonElement el, string prop)
    {
        if (el.TryGetProperty(prop, out var v))
        {
            if (v.ValueKind == JsonValueKind.Number) return v.GetDouble();
            if (v.ValueKind == JsonValueKind.String && double.TryParse(v.GetString(), out var d)) return d;
        }
        return 0;
    }
}
