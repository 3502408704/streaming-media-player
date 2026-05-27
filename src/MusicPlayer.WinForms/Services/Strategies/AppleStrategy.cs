using System.Text.Json;

namespace MusicPlayer.WinForms.Services.Strategies;

public sealed class AppleStrategy : IPlatformStrategy
{
    public string PlatformCode => "apple";
    public string PlatformName => "Apple Music";
    public bool SupportsLyrics => false;

    public string? ExtractId(JsonElement item)
    {
        if (!item.TryGetProperty("id", out var idEl)) return null;
        if (idEl.ValueKind == JsonValueKind.String) return idEl.GetString();
        if (idEl.ValueKind == JsonValueKind.Number) return idEl.GetInt64().ToString();
        return null;
    }

    public void ExtractExtra(JsonElement item, ref ExtraParams extra)
    {
        if (item.TryGetProperty("directUrl", out var urlEl) && urlEl.ValueKind == JsonValueKind.String)
            extra.DirectUrl = urlEl.GetString();
    }
}
