namespace YaohuApiServer.Services.Music.Handlers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using YaohuApiServer.Configuration;
using YaohuApiServer.Models;

/// <summary>Tidal — /api/music/tidal (专业版会员专属，HiFi音质)</summary>
public class TidalMusicHandler : MusicApiBase, IMusicApiHandler
{
    public string PlatformCode => "tidal";

    public TidalMusicHandler(YaohuSettings settings) : base(settings) { }

    public async Task<(bool, string, List<SongItem>)> SearchAsync(string keyword, int page, int limit)
    {
        var songs = new List<SongItem>();
        for (int i = 1; i <= Math.Min(limit, 5); i++)
        {
            var url = _baseUrl + "/api/music/tidal?key=" + _apiKey
                + "&msg=" + Uri.EscapeDataString(keyword) + "&n=" + i;
            var json = await GetAsync(url);
            if (json == null) break;

            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (!TryCode(root, out var _)) break;
                if (!root.TryGetProperty("data", out var data)) break;

                var name = Str(data, "name") ?? "";
                var singer = Str(data, "singer") ?? "";
                if (string.IsNullOrEmpty(name)) break;
                if (songs.Any(s => s.Id == name + "|" + singer)) break;

                songs.Add(new SongItem
                {
                    Id = name + "|" + singer,
                    Name = name,
                    Singer = singer,
                    Pic = Str(data, "image"),
                    DirectUrl = Str(data, "proxyUrl") ?? Str(data, "url"),
                });
            }
            catch { break; }
        }

        if (songs.Count == 0)
        {
            var url = _baseUrl + "/api/music/tidal?key=" + _apiKey
                + "&msg=" + Uri.EscapeDataString(keyword) + "&n=1";
            var json = await GetAsync(url);
            if (json == null) return (false, "请求失败", new());
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (!TryCode(root, out var err)) return (false, err, new());
                if (!root.TryGetProperty("data", out var data)) return (false, "未找到数据", new());
                var name = Str(data, "name") ?? "";
                var singer = Str(data, "singer") ?? "";
                if (string.IsNullOrEmpty(name)) return (false, "未找到歌曲", new());
                songs.Add(new SongItem
                {
                    Id = name + "|" + singer,
                    Name = name,
                    Singer = singer,
                    Pic = Str(data, "image"),
                    DirectUrl = Str(data, "proxyUrl") ?? Str(data, "url"),
                });
            }
            catch { return (false, "解析失败", new()); }
        }
        return (true, "", songs);
    }

    public async Task<(bool, string, string)> GetUrlAsync(string id, string quality)
    {
        var parts = id.Split(new[] { '|' }, 2);
        var name = parts[0];
        var singer = parts.Length > 1 ? parts[1] : "";
        var kw = !string.IsNullOrEmpty(singer) ? name + " " + singer : name;

        var url = _baseUrl + "/api/music/tidal?key=" + _apiKey
            + "&msg=" + Uri.EscapeDataString(kw) + "&n=1";
        var json = await GetAsync(url);
        if (json == null) return (false, "请求失败", "");

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!TryCode(root, out var err)) return (false, err, "");
            if (!root.TryGetProperty("data", out var data)) return (false, "未找到数据", "");
            var playUrl = Str(data, "proxyUrl") ?? Str(data, "url") ?? "";
            return (true, "", playUrl);
        }
        catch { return (false, "解析失败", ""); }
    }

    public Task<(bool, string, LyricResult?)> GetLyricAsync(string id)
        => Task.FromResult((false, "Tidal 不支持歌词接口", (LyricResult?)null));
}
