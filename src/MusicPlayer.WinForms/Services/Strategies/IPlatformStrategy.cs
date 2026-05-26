using System.Text.Json;

namespace MusicPlayer.WinForms.Services.Strategies;

/// <summary>
/// 平台特定的JSON解析策略，用于处理各音乐平台API返回数据的差异。
/// </summary>
public struct ExtraParams
{
    public string? Mid;
    public string? MediaMid;
    public string? Cid;
    public string? ContentId;
    public string? DirectUrl;
}

public interface IPlatformStrategy
{
    string PlatformCode { get; }
    string PlatformName { get; }
    bool SupportsLyrics => true;
    
    /// <summary>从搜索结果项中提取平台原始ID</summary>
    string? ExtractId(JsonElement item);
    
    /// <summary>提取播放链接需要的额外参数</summary>
    void ExtractExtra(JsonElement item, ref ExtraParams extra);
}
