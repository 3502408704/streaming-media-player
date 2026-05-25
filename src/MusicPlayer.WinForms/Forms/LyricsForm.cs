using System.Windows.Forms;

namespace MusicPlayer.WinForms.Forms;

public partial class LyricsForm : Form
{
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
}
