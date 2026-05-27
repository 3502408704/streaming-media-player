namespace YaohuApiServer.Services.Music.Handlers;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using YaohuApiServer.Configuration;
using YaohuApiServer.Models;

/// <summary>Apple Music — /api/music/apple (支持多地区)</summary>
public class AppleMusicHandler : MusicApiBase, IMusicApiHandler
{
    public string PlatformCode => "apple";
    public string? Region { get; set; } = "cn";

    public AppleMusicHandler(YaohuSettings settings) : base(settings) { }

    public async Task<(bool, string, List<SongItem>)> SearchAsync(string keyword, int page, int limit)
    {
        var locParam = !string.IsNullOrEmpty(Region) ? "&loc=" + Region : "";
        var url = _baseUrl + "/api/music/apple?key=" + _apiKey
            + "&msg=" + Uri.EscapeDataString(keyword) + "&g=" + limit + locParam;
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
                    songs.Add(new SongItem
                    {
                        Id = n + "|" + keyword + "|" + (Region ?? "cn"),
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
        var parts = id.Split('|');
        var index = parts[0];
        var kw = parts.Length > 1 ? parts[1] : id;
        var region = parts.Length > 2 ? parts[2] : (Region ?? "cn");

        var url = _baseUrl + "/api/music/apple?key=" + _apiKey
            + "&msg=" + Uri.EscapeDataString(kw) + "&n=" + index + "&loc=" + region;
        var json = await GetAsync(url);
        if (json == null) return (false, "请求失败", "");

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var data = root.TryGetProperty("data", out var d) ? d : root;
            var playUrl = Str(data, "url") ?? Str(data, "playUrl") ?? "";
            return (true, "", playUrl);
        }
        catch { return (false, "解析失败", ""); }
    }

    public Task<(bool, string, LyricResult?)> GetLyricAsync(string id)
        => Task.FromResult((false, "Apple Music 暂不支持歌词接口", (LyricResult?)null));
}
