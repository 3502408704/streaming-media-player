using System.Text.Json;

namespace MusicPlayer.WinForms.Services.Strategies;

/// <summary>
/// 默认平台策略：使用 "id" 字段作为标识，无需额外参数。
/// 适用于：网易云(wyy)、酷我(kw)、咪咕(mg - 基础字段)
/// </summary>
public sealed class DefaultStrategy : IPlatformStrategy
    {
        public bool SupportsLyrics => true;
    public string PlatformCode { get; }
    public string PlatformName { get; }
    
    public DefaultStrategy(string code, string name)
    {
        PlatformCode = code;
        PlatformName = name;
    }
    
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
        // 默认策略无需额外参数
    }
}
