using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Services;

public class ApiProxyService : IMusicSource, IDisposable
{
    private readonly HttpClient _http;
    private readonly string _platformCode;
    private readonly string _platformName;
    private const string BaseUrl = "http://47.112.221.5:12000/music/api.php";

    private readonly Dictionary<long, SongExtra> _extraCache = new();

    private struct SongExtra
    {
        public string OriginalId;
        public string? Mid;
        public string? MediaMid;
        public string? Cid;
        public string? ContentId;
        public string? AudioUrl;
    }

    public string Name => _platformName;
    public string Code => _platformCode;

    public ApiProxyService(string platformCode, string platformName)
    {
        _platformCode = platformCode;
        _platformName = platformName;
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
        };
        _http = new HttpClient(handler);
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
        _http.Timeout = TimeSpan.FromSeconds(15);
    }

    // ========== 搜索 ==========

    public async Task<SearchResult> SearchAsync(string keyword, int page = 1, int limit = 30)
    {
        var url = $"{BaseUrl}?action=search&platform={_platformCode}&keyword={Uri.EscapeDataString(keyword)}";
        
        var resp = await _http.GetStringAsync(url);
        var doc = JsonDocument.Parse(resp);
        var root = doc.RootElement;

        // 兼容 success 为 boolean 或 string 的情况
        bool isSuccess = false;
        if (root.TryGetProperty("success", out var success))
        {
            if (success.ValueKind == JsonValueKind.True) isSuccess = true;
            else if (success.ValueKind == JsonValueKind.String && success.GetString() == "true") isSuccess = true;
        }

        if (!isSuccess)
        {
            var err = root.TryGetProperty("error", out var e) ? e.GetString() : "未知错误";
            throw new Exception(err);
        }

        // 喜马拉雅特殊处理：data 下是 value 数组
        JsonElement.ArrayEnumerator items;
        if (_platformCode == "xmla")
        {
            if (!root.TryGetProperty("data", out var data) || !data.TryGetProperty("value", out var val))
                return new SearchResult();
            items = val.EnumerateArray();
        }
        else
        {
            if (!root.TryGetProperty("data", out var data))
                return new SearchResult();
            items = data.EnumerateArray();
        }

        var songs = new List<SongInfo>();
        lock (_extraCache) { _extraCache.Clear(); }

        int index = 0;
        foreach (var item in items)
        {
            var origId = item.GetProperty("id").GetString() ?? "";
            if (string.IsNullOrEmpty(origId)) continue;

            // 生成稳定的 fakeId
            var fakeId = (long)(origId.GetHashCode() & 0x7FFFFFFF) + (index * 100000L);
            index++;

            // 解析时长（秒 → 毫秒）
            var durationSec = 0;
            if (item.TryGetProperty("duration", out var durEl))
            {
                if (durEl.ValueKind == JsonValueKind.Number)
                    durationSec = durEl.GetInt32();
                else if (durEl.ValueKind == JsonValueKind.String)
                    int.TryParse(durEl.GetString(), out durationSec);
            }

            var songName = item.GetProperty("name").GetString() ?? "";
            var singer = item.TryGetProperty("singer", out var s) ? s.GetString() ?? "" : "";

            // 存储额外信息
            var extra = new SongExtra { OriginalId = origId };

            // QQ音乐额外字段
            if (item.TryGetProperty("mid", out var midEl))
                extra.Mid = midEl.GetString();
            if (item.TryGetProperty("media_mid", out var mediaMidEl))
                extra.MediaMid = mediaMidEl.GetString();

            // 咪咕额外字段
            if (item.TryGetProperty("cid", out var cidEl))
                extra.Cid = cidEl.GetString();
            if (item.TryGetProperty("contentId", out var contentIdEl))
                extra.ContentId = contentIdEl.GetString();

            // 喜马拉雅直链
            if (item.TryGetProperty("url", out var audioUrlEl))
                extra.AudioUrl = audioUrlEl.GetString();

            lock (_extraCache) { _extraCache[fakeId] = extra; }

            var album = item.TryGetProperty("album", out var al) ? al.GetString() ?? "" : "";

            songs.Add(new SongInfo
            {
                SongId = fakeId,
                SongName = songName,
                ArtistName = singer,
                AlbumName = album,
                DurationMs = durationSec * 1000L,
                CoverUrl = item.TryGetProperty("pic", out var pic) ? pic.GetString() : null,
            });
        }

        return new SearchResult
        {
            Songs = songs,
            TotalCount = songs.Count,
            Page = page,
            PageSize = limit,
        };
    }

    // ========== 获取播放链接 ==========

    public async Task<string?> GetSongUrlAsync(long songId, string quality = "128")
    {
        SongExtra extra;
        lock (_extraCache)
        {
            if (!_extraCache.TryGetValue(songId, out extra))
                return null;
        }

        // 喜马拉雅直接返回直链
        if (_platformCode == "xmla" && !string.IsNullOrEmpty(extra.AudioUrl))
            return extra.AudioUrl;

        try
        {
            var url = $"{BaseUrl}?action=url&platform={_platformCode}&id={extra.OriginalId}&qn={quality}";

            // QQ音乐额外参数
            if (!string.IsNullOrEmpty(extra.Mid))
                url += $"&mid={extra.Mid}";
            if (!string.IsNullOrEmpty(extra.MediaMid))
                url += $"&media_mid={extra.MediaMid}";

            // 咪咕用 stream 接口
            if (_platformCode == "mg")
            {
                url = $"{BaseUrl}?action=stream&platform=mg&id={extra.OriginalId}&qn={quality}";
                if (!string.IsNullOrEmpty(extra.ContentId))
                    url += $"&contentId={extra.ContentId}";
                return url; // stream 接口直接返回音频流，URL 本身可播放
            }

            var resp = await _http.GetStringAsync(url);
            var doc = JsonDocument.Parse(resp);
            var root = doc.RootElement;

            if (root.TryGetProperty("url", out var urlEl))
            {
                var playUrl = urlEl.GetString();
                if (!string.IsNullOrEmpty(playUrl) && playUrl != "null" && playUrl.StartsWith("http"))
                    return playUrl;
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    // ========== 歌曲信息 ==========

    public async Task<SongInfo?> GetSongInfoAsync(long songId)
    {
        SongExtra extra;
        lock (_extraCache)
        {
            if (!_extraCache.TryGetValue(songId, out extra))
                return null;
        }

        try
        {
            // 用搜索代替详情（API 没有单独的 info 接口）
            // 返回基本信息
            return new SongInfo
            {
                SongId = songId,
            };
        }
        catch
        {
            return null;
        }
    }

    // ========== 获取歌词 ==========

    public async Task<LyricData?> GetLyricAsync(long songId)
    {
        SongExtra extra;
        lock (_extraCache)
        {
            if (!_extraCache.TryGetValue(songId, out extra))
                return null;
        }

        // 喜马拉雅无歌词
        if (_platformCode == "xmla")
            return null;

        try
        {
            var url = $"{BaseUrl}?action=lyric&platform={_platformCode}&id={extra.OriginalId}";
            if (_platformCode == "mg" && !string.IsNullOrEmpty(extra.Cid))
                url += $"&cid={extra.Cid}";

            var resp = await _http.GetStringAsync(url);
            var doc = JsonDocument.Parse(resp);
            var root = doc.RootElement;

            if (!root.TryGetProperty("success", out var success) || !success.GetBoolean())
                return null;

            if (!root.TryGetProperty("data", out var data))
                return null;

            var lrcText = data.TryGetProperty("lyric", out var lrc) ? lrc.GetString() : null;
            var tlyricText = data.TryGetProperty("tlyric", out var tlrc) ? tlrc.GetString() : null;

            if (string.IsNullOrEmpty(lrcText))
                return null;

            return ParseLrc(lrcText, tlyricText);
        }
        catch
        {
            return null;
        }
    }

    private static LyricData? ParseLrc(string lrcText, string? tlyricText)
    {
        var result = new LyricData();
        var timeRegex = new Regex(@"^\[(\d{2}):(\d{2})\.(\d{2,3})\]");
        var lines = lrcText.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        foreach (var line in lines)
        {
            var match = timeRegex.Match(line.Trim());
            if (!match.Success) continue;

            var min = int.Parse(match.Groups[1].Value);
            var sec = int.Parse(match.Groups[2].Value);
            var msStr = match.Groups[3].Value.PadRight(3, '0');
            var ms = int.Parse(msStr[..3]);
            var timeMs = min * 60000.0 + sec * 1000.0 + ms;
            var text = line[match.Length..].Trim();

            if (string.IsNullOrEmpty(text)) continue;
            result.Lyrics.Add(new LyricLine { TimeMs = timeMs, Text = text });
        }

        if (!string.IsNullOrEmpty(tlyricText))
        {
            result.Translation = new List<LyricLine>();
            var lines2 = tlyricText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines2)
            {
                var match = timeRegex.Match(line.Trim());
                if (!match.Success) continue;
                var min = int.Parse(match.Groups[1].Value);
                var sec = int.Parse(match.Groups[2].Value);
                var msStr = match.Groups[3].Value.PadRight(3, '0');
                var ms = int.Parse(msStr[..3]);
                var timeMs = min * 60000.0 + sec * 1000.0 + ms;
                var text = line[match.Length..].Trim();
                if (!string.IsNullOrEmpty(text))
                    result.Translation.Add(new LyricLine { TimeMs = timeMs, Text = text });
            }
        }

        return result.Lyrics.Count > 0 ? result : null;
    }

    public void Dispose() => _http.Dispose();
}