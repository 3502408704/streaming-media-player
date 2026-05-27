using System;
using System.Windows.Forms;

namespace MusicPlayer.WinForms.Forms;

public partial class LyricsForm : Form
{
    public event Action? OnSpeakRequested;
    public event Action<int>? OnOffsetChanged;

    public LyricsForm()
    {
        InitializeComponent();
    }

    public void SetLyrics(string songName, string lyricsText)
    {
        this.Text = $"歌词 - {songName}";
        txtLyrics.Text = lyricsText;
        txtLyrics.SelectionStart = 0;
        txtLyrics.SelectionLength = 0;
    }

    public void SetOffset(int offsetMs)
    {
        trkOffset.Value = Math.Max(trkOffset.Minimum, Math.Min(trkOffset.Maximum, offsetMs));
        lblOffset.Text = $"偏移: {offsetMs}ms";
    }

    private void BtnSpeak_Click(object? sender, EventArgs e)
    {
        OnSpeakRequested?.Invoke();
    }

    private void TrkOffset_Scroll(object? sender, EventArgs e)
    {
        lblOffset.Text = $"偏移: {trkOffset.Value}ms";
        OnOffsetChanged?.Invoke(trkOffset.Value);
    }
}
