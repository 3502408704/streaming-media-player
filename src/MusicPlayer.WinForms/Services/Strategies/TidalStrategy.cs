using System.Text.Json;

namespace MusicPlayer.WinForms.Services.Strategies;

/// <summary>
/// Tidal平台策略：使用 "name"+"singer" 作为复合标识，播放链接在 "proxyUrl" 字段中。
/// </summary>
public sealed class TidalStrategy : IPlatformStrategy
{
    public string PlatformCode => "tidal";
    public string PlatformName => "Tidal";
    public bool SupportsLyrics => false;

    public string? ExtractId(JsonElement item)
    {
        var name = GetStr(item, "name");
        var singer = GetStr(item, "singer");
        if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(singer))
            return name + "|" + singer;
        return null;
    }

    public void ExtractExtra(JsonElement item, ref ExtraParams extra)
    {
        var proxyUrl = GetStr(item, "proxyUrl") ?? GetStr(item, "url");
        if (!string.IsNullOrEmpty(proxyUrl))
            extra.DirectUrl = proxyUrl;
    }

    private static string? GetStr(JsonElement el, string prop)
    {
        if (el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String)
            return v.GetString();
        return null;
    }
}
