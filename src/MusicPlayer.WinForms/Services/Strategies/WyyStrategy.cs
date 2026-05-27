using System.Text.Json;

namespace MusicPlayer.WinForms.Services.Strategies;

public sealed class WyyStrategy : IPlatformStrategy
{
    public string PlatformCode => "wyy";
    public string PlatformName => "网易云音乐";
    public bool SupportsLyrics => true;

    public string? ExtractId(JsonElement item)
    {
        if (!item.TryGetProperty("id", out var idEl)) return null;
        if (idEl.ValueKind == JsonValueKind.String) return idEl.GetString();
        if (idEl.ValueKind == JsonValueKind.Number) return idEl.GetInt64().ToString();
        return null;
    }

    public void ExtractExtra(JsonElement item, ref ExtraParams extra) { }
}
