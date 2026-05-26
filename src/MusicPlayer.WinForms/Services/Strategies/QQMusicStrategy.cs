using System.Text.Json;

namespace MusicPlayer.WinForms.Services.Strategies;

/// <summary>
/// QQ音乐平台策略：使用 "id" 字段，需要 "mid" 和 "media_mid" 额外参数。
/// </summary>
public sealed class QQMusicStrategy : IPlatformStrategy
    {
        public bool SupportsLyrics => true;
    public string PlatformCode => "qq";
    public string PlatformName => "QQ音乐";
    
    public string? ExtractId(JsonElement item)
    {
        if (!item.TryGetProperty("id", out var idEl)) return null;
        
        if (idEl.ValueKind == JsonValueKind.String)
            return idEl.GetString();
        if (idEl.ValueKind == JsonValueKind.Number)
            return idEl.GetInt64().ToString();
            
        return null;
    }
    
    public void ExtractExtra(JsonElement item, ref ExtraParams extra)
    {
        if (item.TryGetProperty("mid", out var midEl))
        {
            extra.Mid = midEl.ValueKind == JsonValueKind.String 
                ? midEl.GetString() 
                : midEl.GetInt64().ToString();
        }
        
        if (item.TryGetProperty("media_mid", out var mediaMidEl))
        {
            extra.MediaMid = mediaMidEl.ValueKind == JsonValueKind.String 
                ? mediaMidEl.GetString() 
                : mediaMidEl.GetInt64().ToString();
        }
    }
}
