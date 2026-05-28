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

        // txtLyrics
        txtLyrics.Dock = System.Windows.Forms.DockStyle.Fill;
        txtLyrics.Multiline = true;
        txtLyrics.ReadOnly = true;
        txtLyrics.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
        txtLyrics.WordWrap = false;
        txtLyrics.TabIndex = 0;
        txtLyrics.AccessibleName = "歌词";
        txtLyrics.Font = new System.Drawing.Font("Consolas", 10F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point);
        txtLyrics.BackColor = System.Drawing.Color.White;
        txtLyrics.ForeColor = System.Drawing.Color.Black;

        // LyricsForm
        this.AccessibleName = "歌词窗口";
        this.Text = "歌词窗口";
        this.Size = new System.Drawing.Size(560, 660);
        this.MinimumSize = new System.Drawing.Size(320, 300);
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Controls.Add(txtLyrics);

        this.ResumeLayout(false);
        this.PerformLayout();
    }
}
