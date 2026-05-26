using System.Text.Json;

namespace MusicPlayer.WinForms.Services.Strategies;

/// <summary>
/// 咪咕平台策略：使用 "id" 字段，需要 "cid" 和 "contentId" 额外参数。
/// </summary>
public sealed class MiguStrategy : IPlatformStrategy
    {
        public bool SupportsLyrics => true;
    public string PlatformCode => "mg";
    public string PlatformName => "咪咕音乐";
    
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
        if (item.TryGetProperty("cid", out var cidEl))
        {
            extra.Cid = cidEl.ValueKind == JsonValueKind.String 
                ? cidEl.GetString() 
                : cidEl.GetInt64().ToString();
        }
        
        if (item.TryGetProperty("contentId", out var contentIdEl))
        {
            extra.ContentId = contentIdEl.ValueKind == JsonValueKind.String 
                ? contentIdEl.GetString() 
                : contentIdEl.GetInt64().ToString();
        }
    }
}
