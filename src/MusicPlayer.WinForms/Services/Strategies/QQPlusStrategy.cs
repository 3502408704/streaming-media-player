using System.Text.Json;

namespace MusicPlayer.WinForms.Services.Strategies;

public sealed class QQPlusStrategy : IPlatformStrategy
{
    public string PlatformCode => "qq_plus";
    public string PlatformName => "QQ音乐增强版";
    public bool SupportsLyrics => false;

    public string? ExtractId(JsonElement item)
    {
        if (item.TryGetProperty("mid", out var midEl) && midEl.ValueKind == JsonValueKind.String)
            return midEl.GetString();
        if (!item.TryGetProperty("id", out var idEl)) return null;
        if (idEl.ValueKind == JsonValueKind.String) return idEl.GetString();
        if (idEl.ValueKind == JsonValueKind.Number) return idEl.GetInt64().ToString();
        return null;
    }

    public void ExtractExtra(JsonElement item, ref ExtraParams extra)
    {
        if (item.TryGetProperty("mid", out var midEl) && midEl.ValueKind == JsonValueKind.String)
            extra.Mid = midEl.GetString();
    }
}
