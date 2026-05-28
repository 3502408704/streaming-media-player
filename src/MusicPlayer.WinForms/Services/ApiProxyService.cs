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

public sealed class ApiProxyService : IMusicSource, IDisposable
{
    private readonly HttpClient _http;
    private readonly IPlatformStrategy _strategy;
    private const string BaseUrl = "http://localhost:8910/api/music";
    

    public IPlatformStrategy Strategy => _strategy;
    public string? CurrentRegion { get; set; }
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
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("MusicPlayer/1.0");
        _http.Timeout = TimeSpan.FromSeconds(15);
    }

    public async Task<SearchResult> SearchAsync(string keyword, int page = 1, int limit = 30)
    {
        var locParam = !string.IsNullOrEmpty(CurrentRegion) ? "&loc=" + Uri.EscapeDataString(CurrentRegion) : "";
        var url = BaseUrl + "/search?p=" + _strategy.PlatformCode + "&w=" + Uri.EscapeDataString(keyword) + "&page=" + page + "&n=" + limit + locParam;

        try
        {
            var resp = await _http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(resp);
            var root = doc.RootElement;

            if (!root.TryGetProperty("success", out var success) || !success.GetBoolean())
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

            return new SearchResult { Songs = songs, TotalCount = songs.Count, Page = page, PageSize = limit };
        }
        catch (Exception ex)
        {
            return new SearchResult { ErrorMessage = ex.Message };
        }
    }

    private SongInfo? ParseSongItem(JsonElement item)
    {
        // 使用大小写不敏感方式查找所有属性
        var origId = GetStr(item, "id") ?? GetStr(item, "Id");
        if (string.IsNullOrEmpty(origId)) return null;

        var durationSec = 0;
        var durVal = GetStr(item, "duration") ?? GetStr(item, "Duration");
        if (durVal != null && int.TryParse(durVal, out var d)) durationSec = d;
        if (durVal == null && item.TryGetProperty("duration", out var de) && de.ValueKind == JsonValueKind.Number)
            durationSec = (int)Math.Round(de.GetDouble());
        if (durVal == null && item.TryGetProperty("Duration", out var dE) && dE.ValueKind == JsonValueKind.Number)
            durationSec = (int)Math.Round(dE.GetDouble());

        return new SongInfo
        {
            SongId = 0,
            Platform = _strategy.PlatformCode,
            PlatformId = origId,
            SongName = GetStr(item, "name") ?? GetStr(item, "Name") ?? "",
            ArtistName = GetStr(item, "singer") ?? GetStr(item, "Singer") ?? "",
            AlbumName = GetStr(item, "album") ?? GetStr(item, "Album") ?? "",
            DurationMs = durationSec * 1000L,
            CoverUrl = GetStr(item, "pic") ?? GetStr(item, "Pic"),
        };
    }

    private static string? GetStr(JsonElement el, string prop)
    {
        if (el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String)
            return v.GetString();
        return null;
    }

    public async Task<string?> GetSongUrlAsync(SongInfo song, string quality = "128")
    {
        if (string.IsNullOrEmpty(song.PlatformId)) return null;
        var platform = song.Platform;
        var origId = song.PlatformId;
        var locParam = !string.IsNullOrEmpty(CurrentRegion) ? "&loc=" + Uri.EscapeDataString(CurrentRegion) : "";

        try
        {
            var qnVal = quality == "999" ? "" : quality.TrimEnd('k');
            var url = BaseUrl + "/url?p=" + platform + "&id=" + Uri.EscapeDataString(origId) + "&q=" + qnVal + locParam;
            var resp = await _http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(resp);
            var root = doc.RootElement;

            if (root.TryGetProperty("url", out var urlEl) || root.TryGetProperty("Url", out urlEl))
            {
                var playUrl = urlEl.GetString();
                if (!string.IsNullOrEmpty(playUrl) && playUrl != "null" && playUrl.StartsWith("http"))
                    return playUrl;
            }
            return null;
        }
        catch { return null; }
    }

    public async Task<SongInfo?> GetSongInfoAsync(SongIdentifier identifier)
    {
        await Task.CompletedTask;
        return new SongInfo { Platform = identifier.Platform, PlatformId = identifier.OriginalId };
    }

    public async Task<LyricData?> GetLyricAsync(SongIdentifier identifier)
    {
        if (!_strategy.SupportsLyrics) return null;
        try
        {
            var url = BaseUrl + "/lyric?p=" + identifier.Platform + "&id=" + Uri.EscapeDataString(identifier.OriginalId);
            var resp = await _http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(resp);
            var root = doc.RootElement;

            if (!root.TryGetProperty("success", out var success) || !success.GetBoolean()) return null;
            if (!root.TryGetProperty("data", out var data)) return null;

            var lrcText = GetStr(data, "lyric") ?? GetStr(data, "Lyric");
            var tlyricText = GetStr(data, "tlyric") ?? GetStr(data, "TLyric");
            if (string.IsNullOrEmpty(lrcText)) return null;

            return LrcParser.Parse(lrcText, tlyricText);
        }
        catch { return null; }
    }

    public void Dispose() => _http.Dispose();
}




