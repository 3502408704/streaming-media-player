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

        // 兼容 success 为 boolean 或 string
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

        // 所有平台 data 都是数组（xmla 也是数组，不是 data.value）
        if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            return new SearchResult();

        var songs = new List<SongInfo>();
        lock (_extraCache) { _extraCache.Clear(); }

        int index = 0;
        foreach (var item in data.EnumerateArray())
        {
            // ID: 兼容数字和字符串
            string? origId = null;
            
            // 酷狗用 hash 字段作 ID
            if (_platformCode == "kg" && item.TryGetProperty("hash", out var hashEl))
            {
                origId = hashEl.GetString();
            }
            
            // 其他平台用 id 字段
            if (string.IsNullOrEmpty(origId) && item.TryGetProperty("id", out var idEl))
            {
                if (idEl.ValueKind == JsonValueKind.String)
                    origId = idEl.GetString();
                else if (idEl.ValueKind == JsonValueKind.Number)
                    origId = idEl.GetInt64().ToString();
            }
            
            if (string.IsNullOrEmpty(origId)) continue;

            var fakeId = (long)(origId.GetHashCode() & 0x7FFFFFFF) + (index * 100000L);
            index++;

            // 时长：兼容数字（含浮点）、字符串
            var durationSec = 0;
            if (item.TryGetProperty("duration", out var durEl))
            {
                if (durEl.ValueKind == JsonValueKind.Number)
                    durationSec = (int)Math.Round(durEl.GetDouble());
                else if (durEl.ValueKind == JsonValueKind.String)
                    int.TryParse(durEl.GetString(), out durationSec);
            }

            var songName = item.TryGetProperty("name", out var nameEl) ? nameEl.GetString() ?? "" : "";
            var singer = item.TryGetProperty("singer", out var singerEl) ? singerEl.GetString() ?? "" : "";
            var album = item.TryGetProperty("album", out var albumEl) ? albumEl.GetString() ?? "" : "";

            // 存储额外信息
            var extra = new SongExtra { OriginalId = origId };

            // QQ音乐额外字段
            if (item.TryGetProperty("mid", out var midEl))
                extra.Mid = midEl.ValueKind == JsonValueKind.String ? midEl.GetString() : midEl.GetInt64().ToString();
            if (item.TryGetProperty("media_mid", out var mediaMidEl))
                extra.MediaMid = mediaMidEl.ValueKind == JsonValueKind.String ? mediaMidEl.GetString() : mediaMidEl.GetInt64().ToString();

            // 咪咕额外字段
            if (item.TryGetProperty("cid", out var cidEl))
                extra.Cid = cidEl.ValueKind == JsonValueKind.String ? cidEl.GetString() : cidEl.GetInt64().ToString();
            if (item.TryGetProperty("contentId", out var contentIdEl))
                extra.ContentId = contentIdEl.ValueKind == JsonValueKind.String ? contentIdEl.GetString() : contentIdEl.GetInt64().ToString();

            // 喜马拉雅直链
            if (item.TryGetProperty("url", out var audioUrlEl))
                extra.AudioUrl = audioUrlEl.ValueKind == JsonValueKind.String ? audioUrlEl.GetString() : "";

            lock (_extraCache) { _extraCache[fakeId] = extra; }

            songs.Add(new SongInfo
            {
                SongId = fakeId,
                SongName = songName,
                ArtistName = singer,
                AlbumName = album,
                DurationMs = durationSec * 1000L,
                CoverUrl = item.TryGetProperty("pic", out var pic) ? (pic.ValueKind == JsonValueKind.String ? pic.GetString() : "") : null,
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
            var qnVal = quality.TrimEnd('k'); // API uses 128/320/999
            var url = $"{BaseUrl}?action=url&platform={_platformCode}&id={extra.OriginalId}&qn={qnVal}";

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