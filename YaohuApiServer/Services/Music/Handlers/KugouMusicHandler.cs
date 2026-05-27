namespace YaohuApiServer.Services.Music.Handlers;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using YaohuApiServer.Configuration;
using YaohuApiServer.Models;

/// <summary>酷狗音乐 — /api/music/kg (支持VIP和自定义音质)</summary>
public class KugouMusicHandler : MusicApiBase, IMusicApiHandler
{
    public string PlatformCode => "kg";

    public KugouMusicHandler(YaohuSettings settings) : base(settings) { }

    public async Task<(bool, string, List<SongItem>)> SearchAsync(string keyword, int page, int limit)
    {
        var url = _baseUrl + "/api/music/kg?key=" + _apiKey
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
                    var n = Str(item, "n") ?? "1";
                    var qList = new List<string>();
                    if (item.TryGetProperty("qualities", out var qArr) && qArr.ValueKind == JsonValueKind.Array)
                        foreach (var q in qArr.EnumerateArray())
                            qList.Add(q.GetString() ?? "");

                    songs.Add(new SongItem
                    {
                        Id = n + "|" + keyword,
                        Name = Str(item, "name") ?? "",
                        Singer = Str(item, "singer") ?? "",
                        Album = Str(item, "album") ?? "",
                        Qualities = qList,
                    });
                }
            }
            return (true, "", songs);
        }
        catch { return (false, "解析失败", new()); }
    }

    public async Task<(bool, string, string)> GetUrlAsync(string id, string quality)
    {
        var parts = id.Split(new[] { '|' }, 2);
        var index = parts[0];
        var kw = parts.Length > 1 ? parts[1] : id;

        var url = _baseUrl + "/api/music/kg?key=" + _apiKey
            + "&msg=" + Uri.EscapeDataString(kw) + "&n=" + index + "&quality=" + quality;
        var json = await GetAsync(url);
        if (json == null) return (false, "请求失败", "");

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var data = root.TryGetProperty("data", out var d) ? d : root;
            var playUrl = Str(data, "play_url") ?? Str(data, "url") ?? "";
            return (true, "", playUrl);
        }
        catch { return (false, "解析失败", ""); }
    }

    public Task<(bool, string, LyricResult?)> GetLyricAsync(string id)
        => Task.FromResult((false, "酷狗暂不支持独立歌词接口", (LyricResult?)null));
}
