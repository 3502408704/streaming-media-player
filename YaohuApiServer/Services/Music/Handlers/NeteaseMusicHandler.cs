namespace YaohuApiServer.Services.Music.Handlers;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using YaohuApiServer.Configuration;
using YaohuApiServer.Models;

/// <summary>网易云音乐 VIP版 — /api/music/wyvip (支持VIP和自定义音质)</summary>
public class NeteaseMusicHandler : MusicApiBase, IMusicApiHandler
{
    public string PlatformCode => "wyvip";

    public NeteaseMusicHandler(YaohuSettings settings) : base(settings) { }

    public async Task<(bool, string, List<SongItem>)> SearchAsync(string keyword, int page, int limit)
    {
        var url = _baseUrl + "/api/music/wyvip?key=" + _apiKey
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
                        Id = Str(item, "id") ?? Str(item, "n") ?? "",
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
        var url = _baseUrl + "/api/music/wyvip?key=" + _apiKey
            + "&id=" + id + "&level=" + quality;
        var json = await GetAsync(url);
        if (json == null) return (false, "请求失败", "");

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var data = root.TryGetProperty("data", out var d) ? d : root;
            var playUrl = Str(data, "url") ?? Str(data, "play_url") ?? "";
            return (true, "", playUrl);
        }
        catch { return (false, "解析失败", ""); }
    }

    public Task<(bool, string, LyricResult?)> GetLyricAsync(string id)
        => Task.FromResult((false, "网易云暂不支持独立歌词接口", (LyricResult?)null));
}
