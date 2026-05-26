namespace MusicPlayer.WinForms.Abstractions;

/// <summary>
/// 全局唯一的歌曲标识符，替代原有的 FakeID 方案。
/// 由平台代码 + 平台原始 ID 组合而成，保证跨会话唯一性。
/// </summary>
public readonly record struct SongIdentifier(string Platform, string OriginalId)
{
    public override string ToString() => $"{Platform}:{OriginalId}";
    
    public static SongIdentifier FromString(string s)
    {
        var parts = s.Split(new char[] { ':' }, 2);
        return parts.Length == 2 ? new SongIdentifier(parts[0], parts[1]) : default;
    }
}
