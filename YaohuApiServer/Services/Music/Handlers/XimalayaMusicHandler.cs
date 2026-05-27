namespace YaohuApiServer.Services.Music.Handlers;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using YaohuApiServer.Configuration;
using YaohuApiServer.Models;

/// <summary>喜马拉雅 — /api/music/xima (音频专辑/节目)</summary>
public class XimalayaMusicHandler : MusicApiBase, IMusicApiHandler
{
    public string PlatformCode => "xmla";

    public XimalayaMusicHandler(YaohuSettings settings) : base(settings) { }

    public async Task<(bool, string, List<SongItem>)> SearchAsync(string keyword, int page, int limit)
    {
        var url = _baseUrl + "/api/music/xima?key=" + _apiKey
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
            if (data.TryGetProperty("albums", out var list) && list.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in list.EnumerateArray())
                {
                    songs.Add(new SongItem
                    {
                        Id = Str(item, "n") ?? "0",
                        Name = Str(item, "title") ?? "",
                        Singer = Str(item, "anchorName") ?? "",
                        Album = (Str(item, "tracksCount") ?? "0") + "集",
                        Pic = Str(item, "picture"),
                    });
                }
            }
            return (true, "", songs);
        }
        catch { return (false, "解析失败", new()); }
    }

    public async Task<(bool, string, string)> GetUrlAsync(string id, string quality)
    {
        var url = _baseUrl + "/api/music/xima?key=" + _apiKey + "&msg=" + id + "&n=1&pageId=1";
        var json = await GetAsync(url);
        if (json == null) return (false, "请求失败", "");

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var data = root.TryGetProperty("data", out var d) ? d : root;
            if (data.TryGetProperty("tracks", out var tracks) && tracks.ValueKind == JsonValueKind.Array && tracks.GetArrayLength() > 0)
            {
                var first = tracks[0];
                var playUrl = Str(first, "url") ?? Str(first, "playUrl") ?? "";
                return (true, "", playUrl);
            }
            var directUrl = Str(data, "url") ?? Str(data, "playUrl") ?? "";
            return (true, "", directUrl);
        }
        catch { return (false, "解析失败", ""); }
    }

    public Task<(bool, string, LyricResult?)> GetLyricAsync(string id)
        => Task.FromResult((false, "喜马拉雅不支持歌词", (LyricResult?)null));
}
