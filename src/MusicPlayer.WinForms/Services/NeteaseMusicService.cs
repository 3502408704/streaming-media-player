using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Services;

public class NeteaseMusicService : IMusicSource, IDisposable
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = null
    };

    public string Name => "网易云音乐";
    public string Code => "wy";

    public NeteaseMusicService()
    {
        var handler = new HttpClientHandler
        {
            UseCookies = true,
            AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
        };
        _http = new HttpClient(handler);
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
        _http.Timeout = TimeSpan.FromSeconds(15);
    }

    public async Task<SearchResult> SearchAsync(string keyword, int page = 1, int limit = 30)
    {
        var offset = (page - 1) * limit;
        var url = "https://music.163.com/api/search/get/";
        var formData = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("s", keyword),
            new KeyValuePair<string, string>("type", "1"),
            new KeyValuePair<string, string>("offset", offset.ToString()),
            new KeyValuePair<string, string>("limit", limit.ToString()),
        });

        var resp = await _http.PostAsync(url, formData);
        resp.EnsureSuccessStatusCode();
        var json = await resp.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<NeteaseSearchResponse>(json, _jsonOptions);

        if (result?.Code != 200 || result.Result == null)
            return new SearchResult();

        var songs = (result.Result.Songs ?? Array.Empty<NeteaseSongInfo>()).Select(s => new SongInfo
        {
            SongId = s.Id,
            SongName = s.Name,
            ArtistName = string.Join(" / ", s.Artists?.Select(a => a.Name) ?? Array.Empty<string>()),
            AlbumName = s.Album?.Name,
            AlbumId = s.Album?.Id,
            DurationMs = s.Duration,
            CoverUrl = s.Album?.PicUrl,
        }).ToList();

        return new SearchResult
        {
            Songs = songs,
            TotalCount = result.Result.SongCount,
            Page = page,
            PageSize = limit,
        };
    }

    public async Task<string?> GetSongUrlAsync(long songId, string quality = "128k")
    {
        var qualityMap = new Dictionary<string, string>
        {
            ["128k"] = "standard",
            ["192k"] = "higher",
            ["320k"] = "exhigh",
            ["flac"] = "lossless",
            ["hires"] = "hires",
        };

        if (!qualityMap.ContainsKey(quality)) quality = "128k";
        var level = qualityMap[quality];

        var path = "/api/song/enhance/player/url/v1";
        var url = "https://interface.music.163.com/eapi/song/enhance/player/url/v1";
        
        var data = new Dictionary<string, object>
        {
            ["ids"] = new object[] { songId },
            ["level"] = level,
            ["encodeType"] = "mp3",
        };
        var dataJson = JsonSerializer.Serialize(data);
        var encrypted = NeteaseEncryption.EEncrypt(path, dataJson);
        
        var formData = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("params", encrypted),
        });

        var resp = await _http.PostAsync(url, formData);
        resp.EnsureSuccessStatusCode();
        var respJson = await resp.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<NeteaseUrlResponse>(respJson, _jsonOptions);

        return result?.Data?.FirstOrDefault()?.Url;
    }

    public async Task<SongInfo?> GetSongInfoAsync(long songId)
    {
        var path = "/api/v3/song/detail";
        var url = "https://interface.music.163.com/eapi/v3/song/detail";
        
        var data = new Dictionary<string, object>
        {
            ["c"] = $@"[{{""id"":{songId}}}]",
            ["ids"] = new object[] { songId },
        };
        var dataJson = JsonSerializer.Serialize(data);
        var encrypted = NeteaseEncryption.EEncrypt(path, dataJson);
        
        var formData = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("params", encrypted),
        });

        var resp = await _http.PostAsync(url, formData);
        resp.EnsureSuccessStatusCode();
        var respJson = await resp.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<NeteaseDetailResponse>(respJson, _jsonOptions);

        if (result?.Code != 200 || result.Songs == null || result.Songs.Length == 0)
            return null;

        var s = result.Songs[0];
        return new SongInfo
        {
            SongId = s.Id,
            SongName = s.Name,
            ArtistName = string.Join(" / ", s.Artists?.Select(a => a.Name) ?? Array.Empty<string>()),
            AlbumName = s.Album?.Name,
            AlbumId = s.Album?.Id,
            DurationMs = s.Duration,
            CoverUrl = s.Album?.PicUrl,
        };
    }

    public async Task<LyricData?> GetLyricAsync(long songId)
    {
        var path = "/api/song/lyric/v1";
        var url = "https://interface3.music.163.com/eapi/song/lyric/v1";
        
        var data = new Dictionary<string, object>
        {
            ["id"] = songId,
            ["cp"] = false,
            ["tv"] = 0,
            ["lv"] = 0,
            ["rv"] = 0,
            ["kv"] = 0,
            ["yv"] = 0,
            ["ytv"] = 0,
            ["yrv"] = 0,
        };
        var dataJson = JsonSerializer.Serialize(data);
        var encrypted = NeteaseEncryption.EEncrypt(path, dataJson);
        
        var formData = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("params", encrypted),
        });

        var resp = await _http.PostAsync(url, formData);
        resp.EnsureSuccessStatusCode();
        var respJson = await resp.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<NeteaseLyricResponse>(respJson, _jsonOptions);

        if (result?.Code != 200 || result.Lrc?.Lyric == null)
            return null;

        return ParseLrc(result.Lrc.Lyric, result.TLyric?.Lyric);
    }

    private static LyricData ParseLrc(string lrcText, string? transText)
    {
        var lyric = new LyricData();
        
        lyric.Lyrics = ParseLrcLines(lrcText.Split('\n', StringSplitOptions.RemoveEmptyEntries));
        if (transText != null)
            lyric.Translation = ParseLrcLines(transText.Split('\n', StringSplitOptions.RemoveEmptyEntries));

        return lyric;
    }

    private static List<LyricLine> ParseLrcLines(string[] lines)
    {
        var result = new List<LyricLine>();
        foreach (var line in lines)
        {
            var match = Regex.Match(line, @"^\[(\d{2}):(\d{2})\.?(\d{0,3})\]");
            if (!match.Success) continue;

            var min = int.Parse(match.Groups[1].Value);
            var sec = int.Parse(match.Groups[2].Value);
            var msStr = match.Groups[3].Value;
            var ms = string.IsNullOrEmpty(msStr) ? 0 : int.Parse(msStr.PadRight(3, '0'));
            var timeMs = min * 60000.0 + sec * 1000.0 + ms;
            var text = line.Substring(match.Length).Trim();
            
            if (!string.IsNullOrEmpty(text))
                result.Add(new LyricLine { TimeMs = timeMs, Text = text });
        }
        return result;
    }

    public void Dispose() => _http.Dispose();

    // JSON 响应模型
    private class NeteaseSearchResponse
    {
        [JsonPropertyName("code")] public int Code { get; set; }
        [JsonPropertyName("result")] public NeteaseSearchResult? Result { get; set; }
    }

    private class NeteaseSearchResult
    {
        [JsonPropertyName("songs")] public NeteaseSongInfo[]? Songs { get; set; }
        [JsonPropertyName("songCount")] public int SongCount { get; set; }
    }

    private class NeteaseSongInfo
    {
        [JsonPropertyName("id")] public long Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("artists")] public NeteaseArtist[]? Artists { get; set; }
        [JsonPropertyName("album")] public NeteaseAlbum? Album { get; set; }
        [JsonPropertyName("duration")] public long Duration { get; set; }
    }

    private class NeteaseArtist
    {
        [JsonPropertyName("id")] public long Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = "";
    }

    private class NeteaseAlbum
    {
        [JsonPropertyName("id")] public long Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("picUrl")] public string? PicUrl { get; set; }
    }

    private class NeteaseUrlResponse
    {
        [JsonPropertyName("code")] public int Code { get; set; }
        [JsonPropertyName("data")] public NeteaseUrlData[]? Data { get; set; }
    }

    private class NeteaseUrlData
    {
        [JsonPropertyName("url")] public string? Url { get; set; }
    }

    private class NeteaseDetailResponse
    {
        [JsonPropertyName("code")] public int Code { get; set; }
        [JsonPropertyName("songs")] public NeteaseSongInfo[]? Songs { get; set; }
    }

    private class NeteaseLyricResponse
    {
        [JsonPropertyName("code")] public int Code { get; set; }
        [JsonPropertyName("lrc")] public NeteaseLrc? Lrc { get; set; }
        [JsonPropertyName("tlyric")] public NeteaseLrc? TLyric { get; set; }
    }

    private class NeteaseLrc
    {
        [JsonPropertyName("lyric")] public string? Lyric { get; set; }
    }
}
