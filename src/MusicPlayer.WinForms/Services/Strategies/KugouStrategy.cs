using System.Text.Json;

namespace MusicPlayer.WinForms.Services.Strategies;

/// <summary>
/// 酷狗平台策略：使用 "hash" 字段作为标识符。
/// </summary>
public sealed class KugouStrategy : IPlatformStrategy
    {
        public bool SupportsLyrics => true;
    public string PlatformCode => "kg";
    public string PlatformName => "酷狗音乐";
    
    public string? ExtractId(JsonElement item)
    {
        if (item.TryGetProperty("hash", out var hashEl))
            return hashEl.GetString();
        return null;
    }
    
    public void ExtractExtra(JsonElement item, ref ExtraParams extra) { }
}
