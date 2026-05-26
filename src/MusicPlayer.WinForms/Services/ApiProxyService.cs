using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using MusicPlayer.WinForms.Abstractions;
using MusicPlayer.WinForms.Models;
using MusicPlayer.WinForms.Services.Strategies;

namespace MusicPlayer.WinForms.Services;

/// <summary>
/// 统一 API 代理服务，通过远程 API 代理接入 6 个音乐平台。
/// 使用 IPlatformStrategy 策略模式处理各平台的 JSON 差异。
/// </summary>
public sealed class ApiProxyService : IMusicSource, IDisposable
{
    private readonly HttpClient _http;
    private readonly IPlatformStrategy _strategy;
    private const string BaseUrl = "http://47.112.221.5:12000/music/api.php";

    public string Name => _strategy.PlatformName;
    public string Code => _strategy.PlatformCode;

    public ApiProxyService(IPlatformStrategy strategy)
    {
        _strategy = strategy;
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
        };
        _http = new HttpClient(handler);
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
        _http.Timeout = TimeSpan.FromSeconds(15);
    }

    public async Task<SearchResult> SearchAsync(string keyword, int page = 1, int limit = 30)
    {
        var url = $"{BaseUrl}?action=search&platform={_strategy.PlatformCode}&keyword={Uri.EscapeDataString(keyword)}&page={page}&limit={limit}";

        try
        {
            var resp = await _http.GetStringAsync(url);
            var doc = JsonDocument.Parse(resp);
            var root = doc.RootElement;

            if (!IsSuccess(root))
            {
                var err = root.TryGetProperty("error", out var e) ? e.GetString() : "未知错误";
                return new SearchResult { ErrorMessage = err };
            }

            if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                return new SearchResult();

            var songs = new List<SongInfo>();
            foreach (var item in data.EnumerateArray())
            {
                var song = ParseSongItem(item);
                if (song != null)
                    songs.Add(song);
            }

            return new SearchResult
            {
                Songs = songs,
                TotalCount = songs.Count,
                Page = page,
                PageSize = limit,
            };
        }
        catch (Exception ex)
        {
            return new SearchResult { ErrorMessage = ex.Message };
        }
    }

    private bool IsSuccess(JsonElement root)
    {
        if (!root.TryGetProperty("success", out var success)) return false;
        if (success.ValueKind == JsonValueKind.True) return true;
        if (success.ValueKind == JsonValueKind.String && success.GetString() == "true") return true;
        return false;
    }

    private SongInfo? ParseSongItem(JsonElement item)
    {
        var origId = _strategy.ExtractId(item);
        if (string.IsNullOrEmpty(origId)) return null;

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
        var picUrl = item.TryGetProperty("pic", out var pic) && pic.ValueKind == JsonValueKind.String ? pic.GetString() : null;

        return new SongInfo
        {
            SongId = 0,
            Platform = _strategy.PlatformCode,
            PlatformId = origId,
            SongName = songName,
            ArtistName = singer,
            AlbumName = album,
            DurationMs = durationSec * 1000L,
            CoverUrl = picUrl,
        };
    }

    public async Task<string?> GetSongUrlAsync(SongInfo song, string quality = "128")
    {
        if (string.IsNullOrEmpty(song.PlatformId)) return null;

        var platform = song.Platform;
        var origId = song.PlatformId;

        try
        {
            var qnVal = quality.TrimEnd('k');
            var url = $"{BaseUrl}?action=url&platform={platform}&id={origId}&qn={qnVal}";

            if (platform == "qq" || platform == "mg")
            {
                url = $"{BaseUrl}?action=stream&platform={platform}&id={origId}&qn={quality}";
                return url;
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

    public async Task<SongInfo?> GetSongInfoAsync(SongIdentifier identifier)
    {
        await Task.CompletedTask;
        return new SongInfo
        {
            Platform = identifier.Platform,
            PlatformId = identifier.OriginalId,
        };
    }

    public async Task<LyricData?> GetLyricAsync(SongIdentifier identifier)
    {
        if (!_strategy.SupportsLyrics) return null;

        try
        {
            var url = $"{BaseUrl}?action=lyric&platform={identifier.Platform}&id={identifier.OriginalId}";

            var resp = await _http.GetStringAsync(url);
            var doc = JsonDocument.Parse(resp);
            var root = doc.RootElement;

            if (!root.TryGetProperty("success", out var success) || !success.GetBoolean())
                return null;
            if (!root.TryGetProperty("data", out var data))
                return null;

            var lrcText = data.TryGetProperty("lyric", out var lrc) ? lrc.GetString() : null;
            var tlyricText = data.TryGetProperty("tlyric", out var tlrc) ? tlrc.GetString() : null;

            if (string.IsNullOrEmpty(lrcText)) return null;

            return LrcParser.Parse(lrcText, tlyricText);
        }
        catch
        {
            return null;
        }
    }

    public void Dispose() => _http.Dispose();
}
