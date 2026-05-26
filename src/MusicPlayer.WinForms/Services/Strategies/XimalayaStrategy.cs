using System.Text.Json;

namespace MusicPlayer.WinForms.Services.Strategies;

/// <summary>
/// 喜马拉雅平台策略：使用 "id" 字段，音频直链在 "url" 字段中，不支持歌词。
/// </summary>
public sealed class XimalayaStrategy : IPlatformStrategy
{
    public string PlatformCode => "xmla";
    public string PlatformName => "喜马拉雅";
    public bool SupportsLyrics => false;
    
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
        if (item.TryGetProperty("url", out var urlEl) && urlEl.ValueKind == JsonValueKind.String)
            extra.DirectUrl = urlEl.GetString();
    }
}
