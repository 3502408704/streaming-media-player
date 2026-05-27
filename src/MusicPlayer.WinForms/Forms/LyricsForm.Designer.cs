namespace MusicPlayer.WinForms.Forms;

partial class LyricsForm
{
    private System.ComponentModel.IContainer components = null;
    private System.Windows.Forms.TextBox txtLyrics;
    private System.Windows.Forms.Button btnSpeak;
    private System.Windows.Forms.TrackBar trkOffset;
    private System.Windows.Forms.Label lblOffset;
    private System.Windows.Forms.FlowLayoutPanel pnlControls;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        txtLyrics = new System.Windows.Forms.TextBox();
        pnlControls = new System.Windows.Forms.FlowLayoutPanel();
        btnSpeak = new System.Windows.Forms.Button();
        lblOffset = new System.Windows.Forms.Label();
        trkOffset = new System.Windows.Forms.TrackBar();
        ((System.ComponentModel.ISupportInitialize)(trkOffset)).BeginInit();
        pnlControls.SuspendLayout();
        this.SuspendLayout();

        // txtLyrics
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

        // pnlControls
        pnlControls.Dock = DockStyle.Bottom;
        pnlControls.Height = 35;
        pnlControls.FlowDirection = FlowDirection.LeftToRight;
        pnlControls.Padding = new System.Windows.Forms.Padding(5);
        pnlControls.AccessibleName = "歌词控制栏";

        // btnSpeak
        btnSpeak.Text = "🔊 朗读";
        btnSpeak.AutoSize = true;
        btnSpeak.TabIndex = 1;
        btnSpeak.AccessibleName = "朗读当前歌词";
        btnSpeak.Click += BtnSpeak_Click;
        btnSpeak.Margin = new System.Windows.Forms.Padding(0, 0, 10, 0);

        // lblOffset
        lblOffset.Text = "偏移: 0ms";
        lblOffset.AutoSize = true;
        lblOffset.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        lblOffset.Margin = new System.Windows.Forms.Padding(0, 5, 5, 0);

        // trkOffset
        trkOffset.Minimum = -5000;
        trkOffset.Maximum = 5000;
        trkOffset.TickFrequency = 500;
        trkOffset.Value = 0;
        trkOffset.Width = 250;
        trkOffset.Height = 30;
        trkOffset.TabIndex = 2;
        trkOffset.AccessibleName = "歌词偏移调节";
        trkOffset.AccessibleDescription = "调节歌词显示偏移，单位毫秒";
        trkOffset.Scroll += TrkOffset_Scroll;

        // Layout
        pnlControls.Controls.Add(btnSpeak);
        pnlControls.Controls.Add(lblOffset);
        pnlControls.Controls.Add(trkOffset);

        // LyricsForm
        this.AccessibleName = "歌词窗口";
        this.Text = "歌词";
        this.Size = new System.Drawing.Size(500, 660);
        this.MinimumSize = new System.Drawing.Size(300, 300);
        this.StartPosition = FormStartPosition.Manual;
        this.Controls.Add(txtLyrics);
        this.Controls.Add(pnlControls);

        ((System.ComponentModel.ISupportInitialize)(trkOffset)).EndInit();
        pnlControls.ResumeLayout(false);
        pnlControls.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();
    }
}
