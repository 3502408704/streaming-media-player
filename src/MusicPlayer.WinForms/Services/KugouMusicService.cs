using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Services;

public class KugouMusicService : IMusicSource, IDisposable
{
    private readonly HttpClient _http;
    private readonly Dictionary<long, string> _hashCache = new();

    public string Name => "酷狗音乐";
    public string Code => "kg";

    public KugouMusicService()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
        };
        _http = new HttpClient(handler);
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Linux; Android 12) AppleWebKit/537.36");
        _http.Timeout = TimeSpan.FromSeconds(10);
    }

    public async Task<SearchResult> SearchAsync(string keyword, int page = 1, int limit = 30)
    {
        var url = $"http://mobilecdn.kugou.com/api/v3/search/song?format=json&keyword={Uri.EscapeDataString(keyword)}&page={page}&pagesize={limit}&showtype=1";
        
        var resp = await _http.GetStringAsync(url);
        var doc = JsonDocument.Parse(resp);
        var root = doc.RootElement;

        var songs = new List<SongInfo>();
        lock (_hashCache) { _hashCache.Clear(); }

        if (root.TryGetProperty("data", out var data) && data.TryGetProperty("info", out var info))
        {
            int index = 0;
            foreach (var item in info.EnumerateArray())
            {
                var hash = item.GetProperty("hash").GetString() ?? "";
                if (string.IsNullOrEmpty(hash)) continue;

                var fakeId = (long)(hash.GetHashCode() & 0x7FFFFFFF) + (index * 100000L);
                index++;

                lock (_hashCache) { _hashCache[fakeId] = hash; }

                long durationMs = 0;
                if (item.TryGetProperty("timelength", out var tlEl))
                    durationMs = tlEl.GetInt64();
                else if (item.TryGetProperty("duration", out var durEl))
                    durationMs = durEl.GetInt32() * 1000L;

                songs.Add(new SongInfo
                {
                    SongId = fakeId,
                    SongName = CleanHtml(item.GetProperty("songname").GetString() ?? ""),
                    ArtistName = CleanHtml(item.GetProperty("singername").GetString() ?? ""),
                    AlbumName = CleanHtml(item.GetProperty("album_name").GetString() ?? ""),
                    DurationMs = durationMs,
                });
            }
        }

        var total = 0;
        if (root.TryGetProperty("data", out var data2) && data2.TryGetProperty("total", out var totalEl))
            total = totalEl.GetInt32();

        return new SearchResult
        {
            Songs = songs,
            TotalCount = total,
            Page = page,
            PageSize = limit,
        };
    }

    private static string CleanHtml(string input)
    {
        return input.Replace("&nbsp;", " ").Replace("&amp;", "&").Replace("&lt;", "<").Replace("&gt;", ">");
    }

    public async Task<string?> GetSongUrlAsync(long songId, string quality = "128k")
    {
        var hash = GetHash(songId);
        if (string.IsNullOrEmpty(hash)) return null;

        try
        {
            // 尝试免费歌曲接口
            var url = $"http://m.kugou.com/app/i/getSongInfo.php?hash={hash}&cmd=playInfo";
            var resp = await _http.GetStringAsync(url);
            var doc = JsonDocument.Parse(resp);
            
            if (doc.RootElement.TryGetProperty("url", out var u) && u.ValueKind == JsonValueKind.String)
            {
                var pu = u.GetString();
                if (!string.IsNullOrEmpty(pu) && pu != "null" && pu.StartsWith("http"))
                    return pu;
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    public async Task<SongInfo?> GetSongInfoAsync(long songId)
    {
        var hash = GetHash(songId);
        if (string.IsNullOrEmpty(hash)) return null;

        try
        {
            var url = $"http://m.kugou.com/app/i/getSongInfo.php?hash={hash}";
            var resp = await _http.GetStringAsync(url);
            var doc = JsonDocument.Parse(resp);
            var root = doc.RootElement;

            return new SongInfo
            {
                SongId = songId,
                SongName = root.GetProperty("songName").GetString() ?? "",
                ArtistName = root.GetProperty("author_name").GetString() ?? "",
                AlbumName = root.GetProperty("album_name").GetString() ?? "",
                DurationMs = root.TryGetProperty("timelength", out var tl) ? tl.GetInt64() : 0,
                CoverUrl = root.TryGetProperty("imgUrl", out var img) ? img.GetString() : null,
            };
        }
        catch
        {
            return null;
        }
    }

    public async Task<LyricData?> GetLyricAsync(long songId)
    {
        var hash = GetHash(songId);
        if (string.IsNullOrEmpty(hash)) return null;

        try
        {
            var searchUrl = $"http://lyrics.kugou.com/search?ver=1&man=yes&client=pc&hash={hash}";
            var searchResp = await _http.GetStringAsync(searchUrl);
            var searchDoc = JsonDocument.Parse(searchResp);
            
            if (!searchDoc.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
                return null;

            var first = candidates[0];
            var lyricId = first.GetProperty("id").GetString();
            var accessKey = first.GetProperty("accesskey").GetString();
            
            if (string.IsNullOrEmpty(lyricId) || string.IsNullOrEmpty(accessKey))
                return null;

            var dlUrl = $"http://lyrics.kugou.com/download?ver=1&client=pc&id={lyricId}&accesskey={accessKey}";
            var dlResp = await _http.GetStringAsync(dlUrl);
            var dlDoc = JsonDocument.Parse(dlResp);
            
            if (!dlDoc.RootElement.TryGetProperty("content", out var content))
                return null;

            var base64Content = content.GetString();
            if (string.IsNullOrEmpty(base64Content)) return null;

            var krcBytes = Convert.FromBase64String(base64Content);
            var lrcText = DecodeKrc(krcBytes);
            if (string.IsNullOrEmpty(lrcText)) return null;

            return ParseLrc(lrcText);
        }
        catch
        {
            return null;
        }
    }

    private string? GetHash(long songId)
    {
        lock (_hashCache)
        {
            return _hashCache.TryGetValue(songId, out var hash) ? hash : null;
        }
    }

    private static string DecodeKrc(byte[] data)
    {
        try
        {
            var encryptKey = new byte[] { 64, 71, 97, 119, 94, 50, 116, 71, 81, 54, 49, 45, 206, 210, 110, 105 };
            var content = new byte[data.Length - 4];
            Array.Copy(data, 4, content, 0, content.Length);
            
            for (int i = 0; i < content.Length; i++)
                content[i] ^= encryptKey[i % encryptKey.Length];
            
            using var ms = new System.IO.MemoryStream(content);
            using var deflate = new System.IO.Compression.DeflateStream(ms, System.IO.Compression.CompressionMode.Decompress);
            using var reader = new System.IO.StreamReader(deflate, Encoding.UTF8);
            return reader.ReadToEnd() ?? "";
        }
        catch
        {
            return null;
        }
    }

    private static LyricData? ParseLrc(string krcText)
    {
        var result = new LyricData();
        var timeRegex = new Regex(@"^\[(\d+),\d+\]");
        var lines = krcText.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        foreach (var line in lines)
        {
            var match = timeRegex.Match(line.Trim());
            if (!match.Success) continue;

            var timeMs = int.Parse(match.Groups[1].Value);
            var text = timeRegex.Replace(line, "");
            text = Regex.Replace(text, @"<\d+,\d+(?:,\d+)?>", "").Trim();
            
            if (string.IsNullOrEmpty(text)) continue;
            result.Lyrics.Add(new LyricLine { TimeMs = timeMs, Text = text });
        }

        return result.Lyrics.Count > 0 ? result : null;
    }

    public void Dispose() => _http.Dispose();
}
