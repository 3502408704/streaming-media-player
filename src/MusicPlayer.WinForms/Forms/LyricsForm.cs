using System;
using System.Linq;
using System.Windows.Forms;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Forms;

public partial class LyricsForm : Form
{
    public LyricsForm()
    {
        InitializeComponent();
    }

    public void SetLyrics(string songName, LyricData lyricData)
    {
        this.Text = $"歌词 - {songName}";
        this.AccessibleName = $"歌词 - {songName}";

        var hasTranslation = lyricData.HasTranslation && lyricData.Translation != null;

        var transLookup = hasTranslation
            ? lyricData.Translation!.ToDictionary(t => t.TimeMs, t => t.Text)
            : null;

        var lines = lyricData.Lyrics.Select(l =>
        {
            if (transLookup != null && transLookup.TryGetValue(l.TimeMs, out var trans) && !string.IsNullOrEmpty(trans))
                return $"{l.Text} [{trans}]";
            return l.Text;
        });

        txtLyrics.Text = string.Join("\r\n", lines);
        txtLyrics.SelectionStart = 0;
        txtLyrics.SelectionLength = 0;
    }
}
