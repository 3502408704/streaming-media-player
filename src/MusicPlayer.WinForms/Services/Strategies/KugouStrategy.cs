using System.Text.Json;

namespace MusicPlayer.WinForms.Services.Strategies;

/// <summary>
/// 酷狗平台策略：使用 "id" 字段作为标识符。
/// </summary>
public sealed class KugouStrategy : IPlatformStrategy
{
    public string PlatformCode => "kg";
    public string PlatformName => "酷狗音乐";
    public bool SupportsLyrics => false;

    public string? ExtractId(JsonElement item)
    {
        if (!item.TryGetProperty("id", out var idEl)) return null;
        if (idEl.ValueKind == JsonValueKind.String) return idEl.GetString();
        if (idEl.ValueKind == JsonValueKind.Number) return idEl.GetInt64().ToString();
        return null;
    }

    public void ExtractExtra(JsonElement item, ref ExtraParams extra) { }
}
