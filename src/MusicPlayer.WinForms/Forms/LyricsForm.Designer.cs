namespace MusicPlayer.WinForms.Forms;

partial class LyricsForm
{
    private System.ComponentModel.IContainer components = null;
    private System.Windows.Forms.TextBox txtLyrics;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        txtLyrics = new System.Windows.Forms.TextBox();
        this.SuspendLayout();

        txtLyrics.Dock = DockStyle.Fill;
        txtLyrics.Multiline = true;
        txtLyrics.ReadOnly = true;
        txtLyrics.ScrollBars = ScrollBars.Vertical;
        txtLyrics.WordWrap = false;
        txtLyrics.TabIndex = 0;
        txtLyrics.AccessibleName = "歌词";
        txtLyrics.Font = new System.Drawing.Font("微软雅黑", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point);
        txtLyrics.BackColor = System.Drawing.Color.White;
        txtLyrics.ForeColor = System.Drawing.Color.Black;

        this.AccessibleName = "歌词窗口";
        this.Text = "歌词";
        this.Size = new System.Drawing.Size(500, 600);
        this.MinimumSize = new System.Drawing.Size(300, 300);
        this.StartPosition = FormStartPosition.Manual;
        this.Controls.Add(txtLyrics);
        this.ResumeLayout(false);
        this.PerformLayout();
    }
}
