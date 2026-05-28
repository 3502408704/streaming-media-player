using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Services;

/// <summary>
/// 统一的 LRC 歌词解析器，替代原有的重复实现。
/// 支持标准 LRC 格式和翻译歌词（tlyric）。
/// </summary>
public static class LrcParser
{
    private static readonly Regex TimeRegex = new(@"^\[(\d{2}):(\d{2})[:\.]?(\d{0,3})\]");
    
    /// <summary>
    /// 解析 LRC 歌词文本，可选包含翻译歌词。
    /// </summary>
    public static LyricData? Parse(string lrcText, string? translationText)
    {
        if (string.IsNullOrWhiteSpace(lrcText))
            return null;
            
        var result = new LyricData();
        result.Lyrics = ParseLines(lrcText);
        
        if (!string.IsNullOrEmpty(translationText))
            result.Translation = ParseLines(translationText);
        
        return result.Lyrics.Count > 0 ? result : null;
    }
    
    /// <summary>
    /// 解析单段歌词文本为时间戳化的歌词行列表。
    /// </summary>
    public static List<LyricLine> ParseLines(string text)
    {
        var result = new List<LyricLine>();
        var lines = text.Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        
        foreach (var line in lines)
        {
            var match = TimeRegex.Match(line.Trim());
            if (!match.Success) continue;
            
            var min = int.Parse(match.Groups[1].Value);
            var sec = int.Parse(match.Groups[2].Value);
            var msStr = match.Groups[3].Value.PadRight(3, '0');
            var ms = int.Parse(msStr.Substring(0, 3));
            var timeMs = min * 60000.0 + sec * 1000.0 + ms;
            var lyricText = line.Substring(match.Length).Trim();
            
            if (!string.IsNullOrEmpty(lyricText))
                result.Add(new LyricLine { TimeMs = timeMs, Text = lyricText });
        }
        
        return result;
    }
}



