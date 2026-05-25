using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Services;

public class KuwoMusicService : IMusicSource, IDisposable
{
    private readonly HttpClient _http;
    private static readonly byte[] BufKey = Encoding.UTF8.GetBytes("yeelion");
    
    public string Name => "酷我音乐";
    public string Code => "kw";

    public KuwoMusicService()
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

    // ========== 搜索 ==========

    public async Task<SearchResult> SearchAsync(string keyword, int page = 1, int limit = 30)
    {
        var pn = page - 1;
        var url = $"http://search.kuwo.cn/r.s?client=kt&all={Uri.EscapeDataString(keyword)}&pn={pn}&rn={limit}&uid=38668888&vipver=1&show_copyright_off=1&newver=1&ft=music&cluster=0&strategy=0&encoding=utf8&rformat=json&vermerge=1";
        
        var resp = await _http.GetStringAsync(url);
        
        // 酷我返回的是 JSONP 格式，需要提取 JSON 部分
        var json = ExtractJson(resp);
        if (string.IsNullOrEmpty(json))
            return new SearchResult();

        var doc = System.Text.Json.JsonDocument.Parse(json);
        var root = doc.RootElement;

        var songs = new List<SongInfo>();
        if (root.TryGetProperty("abslist", out var abslist))
        {
            foreach (var item in abslist.EnumerateArray())
            {
                var rid = item.GetProperty("MUSICRID").GetString() ?? "";
                var songIdStr = rid.Replace("MUSIC_", "");
                if (!long.TryParse(songIdStr, out var songId)) continue;

                var durationStr = item.GetProperty("DURATION").GetString() ?? "0";
                double durationSec = 0;
                double.TryParse(durationStr, NumberStyles.Any, CultureInfo.InvariantCulture, out durationSec);

                songs.Add(new SongInfo
                {
                    SongId = songId,
                    SongName = item.GetProperty("SONGNAME").GetString() ?? "",
                    ArtistName = item.GetProperty("ARTIST").GetString() ?? "",
                    AlbumName = item.GetProperty("ALBUM").GetString() ?? "",
                    DurationMs = (long)(durationSec * 1000),
                });
            }
        }

        var total = 0;
        if (root.TryGetProperty("TOTAL", out var totalEl))
            int.TryParse(totalEl.GetString(), out total);

        return new SearchResult
        {
            Songs = songs,
            TotalCount = total,
            Page = page,
            PageSize = limit,
        };
    }

    private static string ExtractJson(string jsonp)
    {
        // 酷我返回格式: callback({...}) 或直接 {...}
        var match = Regex.Match(jsonp, @"[{(].*", RegexOptions.Singleline);
        return match.Success ? match.Value : jsonp;
    }

    // ========== 获取播放链接 ==========

    public async Task<string?> GetSongUrlAsync(long songId, string quality = "128k")
    {
        var qualityMap = new Dictionary<string, string>
        {
            ["128k"] = "128kmp3",
            ["320k"] = "320kmp3",
            ["flac"] = "2000kflac",
            ["hires"] = "4000kflac",
        };
        var extMap = new Dictionary<string, string>
        {
            ["128k"] = "mp3",
            ["320k"] = "mp3",
            ["flac"] = "flac",
            ["hires"] = "flac",
        };

        if (!qualityMap.ContainsKey(quality)) quality = "128k";
        var br = qualityMap[quality];
        var fmt = extMap[quality];

        var source = "38668888";
        var paramStr = $"user=359307055300426&source={source}&type=convert_url_with_sign&br={br}&format={fmt}&sig=0&rid={songId}&network=WIFI&f=web";
        var url = $"https://mobi.kuwo.cn/mobi.s?{paramStr}";

        try
        {
            var resp = await _http.GetStringAsync(url);
            var doc = System.Text.Json.JsonDocument.Parse(resp);
            var root = doc.RootElement;

            if (root.GetProperty("code").GetInt32() != 200)
                return null;

            var data = root.GetProperty("data");
            var musicUrl = data.GetProperty("url").GetString();
            return musicUrl?.Split('?')[0];
        }
        catch
        {
            return null;
        }
    }

    // ========== 获取歌曲信息 ==========

    public async Task<SongInfo?> GetSongInfoAsync(long songId)
    {
        var url = $"https://musicpay.kuwo.cn/music.pay?ver=MUSIC_9.1.1.2_BCS2&src=mbox&op=query&signver=new&action=play&ids={songId}&accttype=1&appuid=38668888";
        
        try
        {
            var resp = await _http.GetStringAsync(url);
            var doc = System.Text.Json.JsonDocument.Parse(resp);
            var root = doc.RootElement;
            var song = root.GetProperty("songs")[0];

            var picUrl = await GetCoverUrl(songId, song.GetProperty("albumid").GetString());

            return new SongInfo
            {
                SongId = songId,
                SongName = song.GetProperty("name").GetString() ?? "",
                ArtistName = song.GetProperty("artist").GetString() ?? "",
                AlbumName = song.GetProperty("album").GetString() ?? "",
                DurationMs = (long)(double.Parse(song.GetProperty("duration").GetString() ?? "0") * 1000),
                CoverUrl = picUrl,
            };
        }
        catch
        {
            return null;
        }
    }

    private async Task<string?> GetCoverUrl(long songId, string? albumId)
    {
        try
        {
            var resp = await _http.GetStringAsync($"https://artistpicserver.kuwo.cn/pic.web?corp=kuwo&type=rid_pic&pictype=500&size=500&rid={songId}");
            if (resp != "NO_PIC") return resp;
        }
        catch { }

        if (!string.IsNullOrEmpty(albumId))
        {
            try
            {
                var resp = await _http.GetStringAsync($"https://searchlist.kuwo.cn/r.s?stype=albuminfo&albumid={albumId}&show_copyright_off=1&alflac=1&vipver=1&sortby=1&newver=1&mobi=1");
                var doc = System.Text.Json.JsonDocument.Parse(resp);
                return doc.RootElement.GetProperty("hts_img").GetString();
            }
            catch { }
        }

        return null;
    }

    // ========== 获取歌词 ==========

    public async Task<LyricData?> GetLyricAsync(long songId)
    {
        try
        {
            // 尝试获取 lyricx（带时间轴）
            var params1 = BuildKuwoParams(songId, true);
            var url = $"https://newlyric.kuwo.cn/newlyric.lrc?{params1}";
            
            var respBytes = await _http.GetByteArrayAsync(url);
            var lrcText = DecodeKuwoLyric(respBytes, true);

            if (string.IsNullOrEmpty(lrcText))
            {
                // 回退到普通歌词
                var params2 = BuildKuwoParams(songId, false);
                url = $"https://newlyric.kuwo.cn/newlyric.lrc?{params2}";
                respBytes = await _http.GetByteArrayAsync(url);
                lrcText = DecodeKuwoLyric(respBytes, false);
            }

            if (string.IsNullOrEmpty(lrcText))
                return null;

            return ParseKuwoLyric(lrcText);
        }
        catch
        {
            return null;
        }
    }

    private string BuildKuwoParams(long musicId, bool isGetLyricx)
    {
        var raw = $"user=12345,web,web,web&requester=localhost&req=1&rid=MUSIC_{musicId}";
        if (isGetLyricx) raw += "&lrcx=1";

        var buf = Encoding.UTF8.GetBytes(raw);
        var output = new byte[buf.Length];
        for (int i = 0; i < buf.Length; i++)
            output[i] = (byte)(BufKey[i % BufKey.Length] ^ buf[i]);

        return Convert.ToBase64String(output);
    }

    private string DecodeKuwoLyric(byte[] data, bool isLyricx)
    {
        var text = Encoding.ASCII.GetString(data);
        if (!text.StartsWith("tp=content"))
            return "";

        var sep = text.IndexOf("\r\n\r\n");
        if (sep == -1) return "";

        var compressed = data[(sep + 4)..];
        string lrcData;
        try
        {
            using var ms = new MemoryStream(compressed);
            using var zlib = new DeflateStream(ms, CompressionMode.Decompress);
            using var reader = new StreamReader(zlib, Encoding.GetEncoding("gb18030"));
            lrcData = reader.ReadToEnd();
        }
        catch
        {
            return "";
        }

        if (!isLyricx) return lrcData;

        try
        {
            var base64Bytes = Convert.FromBase64String(lrcData.Trim());
            var output = new byte[base64Bytes.Length];
            for (int i = 0; i < base64Bytes.Length; i++)
                output[i] = (byte)(BufKey[i % BufKey.Length] ^ base64Bytes[i]);

            return Encoding.GetEncoding("gb18030").GetString(output);
        }
        catch
        {
            return "";
        }
    }

    private LyricData? ParseKuwoLyric(string lrcText)
    {
        var result = new LyricData();
        var lines = lrcText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        var timeRegex = new Regex(@"^\[(\d{2}):(\d{2})\.(\d{2,3})\]");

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

            // 跳过纯标签行
            if (string.IsNullOrEmpty(text) || text.StartsWith("<"))
                continue;

            // 移除时间标签内的内容
            text = Regex.Replace(text, @"<\d+,\d+(?:,\d+)?>", "").Trim();
            if (string.IsNullOrEmpty(text)) continue;

            result.Lyrics.Add(new LyricLine { TimeMs = timeMs, Text = text });
        }

        return result.Lyrics.Count > 0 ? result : null;
    }

    public void Dispose() => _http.Dispose();
}
