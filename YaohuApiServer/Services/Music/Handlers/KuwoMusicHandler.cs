namespace YaohuApiServer.Services.Music.Handlers;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using YaohuApiServer.Configuration;
using YaohuApiServer.Models;

/// <summary>酷我音乐 — /api/music/kuwo (支持VIP和自定义音质，支持歌词)</summary>
public class KuwoMusicHandler : MusicApiBase, IMusicApiHandler
{
    public string PlatformCode => "kw";

    public KuwoMusicHandler(YaohuSettings settings) : base(settings) { }

    public async Task<(bool, string, List<SongItem>)> SearchAsync(string keyword, int page, int limit)
    {
        var url = _baseUrl + "/api/music/kuwo?key=" + _apiKey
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
                    songs.Add(new SongItem
                    {
                        Id = Str(item, "rid") ?? Str(item, "n") ?? "",
                        Name = Str(item, "name") ?? "",
                        Singer = Str(item, "singer") ?? "",
                        Album = Str(item, "album") ?? "",
                    });
                }
            }
            return (true, "", songs);
        }
        catch { return (false, "解析失败", new()); }
    }

    public async Task<(bool, string, string)> GetUrlAsync(string id, string quality)
    {
        var url = _baseUrl + "/api/music/kuwo?key=" + _apiKey + "&action=song&id=" + id + "&size=" + quality;
        var json = await GetAsync(url);
        if (json == null) return (false, "请求失败", "");

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var data = root.TryGetProperty("data", out var d) ? d : root;
            var playUrl = "";
            if (data.TryGetProperty("vipmusic", out var vip))
                playUrl = Str(vip, "url") ?? "";
            if (string.IsNullOrEmpty(playUrl))
                playUrl = Str(data, "url") ?? Str(data, "play_url") ?? "";
            return (true, "", playUrl);
        }
        catch { return (false, "解析失败", ""); }
    }

    public async Task<(bool, string, LyricResult?)> GetLyricAsync(string id)
    {
        var url = _baseUrl + "/api/music/kuwo?key=" + _apiKey + "&action=song&id=" + id + "&size=SQ";
        var json = await GetAsync(url);
        if (json == null) return (false, "请求失败", null);
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var data = root.TryGetProperty("data", out var d) ? d : root;
            if (data.TryGetProperty("lyric", out var ly) && ly.TryGetProperty("lrc", out var lrc))
            {
                var text = lrc.GetString();
                if (!string.IsNullOrEmpty(text))
                    return (true, "", new LyricResult { Lyric = text });
            }
            return (false, "未找到歌词", null);
        }
        catch { return (false, "解析失败", null); }
    }
}
