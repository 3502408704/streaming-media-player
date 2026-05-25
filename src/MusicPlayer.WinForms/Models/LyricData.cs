using System.Collections.Generic;

namespace MusicPlayer.WinForms.Models;

public class LyricLine
{
    public double TimeMs { get; set; }
    public string Text { get; set; } = "";
}

public class LyricData
{
    public List<LyricLine> Lyrics { get; set; } = new();
    public List<LyricLine>? Translation { get; set; }
    public bool HasTranslation => Translation != null && Translation.Count > 0;
}
