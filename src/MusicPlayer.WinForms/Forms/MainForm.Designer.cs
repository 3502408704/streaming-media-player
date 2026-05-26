namespace MusicPlayer.WinForms.Forms;

partial class MainForm
{
    private System.Windows.Forms.MenuStrip mainMenu;
        private System.ComponentModel.IContainer components = null;





    private System.Windows.Forms.Panel topPanel;
    private System.Windows.Forms.TextBox txtSearch;
    private System.Windows.Forms.Button btnSearch;
    private System.Windows.Forms.ComboBox cboSource;
    private System.Windows.Forms.ListView lstSongs;
    private System.Windows.Forms.ColumnHeader colIndex;
    private System.Windows.Forms.ColumnHeader colTitle;
    private System.Windows.Forms.ColumnHeader colArtist;
    private System.Windows.Forms.ColumnHeader colAlbum;
    private System.Windows.Forms.ColumnHeader colDuration;
    internal System.Windows.Forms.StatusStrip statusStrip;
    internal System.Windows.Forms.ToolStripStatusLabel lblStatus;
    internal System.Windows.Forms.Button btnPlay;
    internal System.Windows.Forms.Button btnStop;
    internal System.Windows.Forms.Button btnDownload;
    internal System.Windows.Forms.TrackBar trkProgress;
    internal System.Windows.Forms.Timer timerProgress;

    

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();

                mainMenu = new System.Windows.Forms.MenuStrip();
        mainMenu.AccessibleName = "菜单";
        // 菜单在 MainForm.SetupMenu() 中动态构建

        // ======== StatusStrip ========
        statusStrip = new System.Windows.Forms.StatusStrip();
        statusStrip.AccessibleName = "状态栏";

        // ======== 顶部搜索面板 ========
        topPanel = new System.Windows.Forms.Panel();
        topPanel.TabStop = false;
        topPanel.AccessibleName = "搜索区域";
        topPanel.Dock = DockStyle.Top;
        topPanel.Height = 45;

        cboSource = new System.Windows.Forms.ComboBox();
        cboSource.Items.AddRange(new object[] { "网易云音乐" });
        cboSource.SelectedIndex = 0;
        cboSource.TabIndex = 0;
        cboSource.AccessibleName = "数据源";
        cboSource.Location = new System.Drawing.Point(12, 12);
        cboSource.Size = new System.Drawing.Size(110, 23);
        cboSource.DropDownStyle = ComboBoxStyle.DropDownList;

        txtSearch = new System.Windows.Forms.TextBox();
        txtSearch.TabIndex = 1;
        txtSearch.AccessibleName = "搜索";
        txtSearch.Location = new System.Drawing.Point(128, 12);
        txtSearch.Size = new System.Drawing.Size(280, 23);

        btnSearch = new System.Windows.Forms.Button();
        btnSearch.Text = "搜索(&S)";
        btnSearch.TabIndex = 2;
        btnSearch.AccessibleName = "搜索";
        btnSearch.Location = new System.Drawing.Point(414, 11);
        btnSearch.Size = new System.Drawing.Size(75, 23);

        topPanel.Controls.Add(cboSource);
        topPanel.Controls.Add(txtSearch);
        topPanel.Controls.Add(btnSearch);

        // ======== 播放控制面板 ========
        var playPanel = new System.Windows.Forms.Panel();
        playPanel.TabStop = false;
        playPanel.AccessibleName = "播放控制";
        playPanel.Dock = DockStyle.Bottom;
        playPanel.Height = 45;

        btnPlay = new System.Windows.Forms.Button();
        btnPlay.Text = "▶ 播放";
        btnPlay.TabIndex = 4;
        btnPlay.AccessibleName = "播放";
        btnPlay.Location = new System.Drawing.Point(12, 8);
        btnPlay.Size = new System.Drawing.Size(80, 28);

        btnStop = new System.Windows.Forms.Button();
        btnStop.Text = "■ 停止";
        btnStop.TabIndex = 5;
        btnStop.AccessibleName = "停止";
        btnStop.Location = new System.Drawing.Point(98, 8);
        btnStop.Size = new System.Drawing.Size(70, 28);

        btnDownload = new System.Windows.Forms.Button();
        btnDownload.Text = "⬇ 下载";
        btnDownload.TabIndex = 6;
        btnDownload.AccessibleName = "下载";
        btnDownload.Location = new System.Drawing.Point(174, 8);
        btnDownload.Size = new System.Drawing.Size(70, 28);

        trkProgress = new System.Windows.Forms.TrackBar();
        trkProgress.Minimum = 0;
        trkProgress.Maximum = 100;
        trkProgress.Value = 0;
        trkProgress.TabIndex = 7;
        trkProgress.AccessibleName = "播放进度";
        trkProgress.TickStyle = TickStyle.None;
        trkProgress.Location = new System.Drawing.Point(260, 10);
        trkProgress.Size = new System.Drawing.Size(400, 30);

        playPanel.Controls.Add(btnPlay);
        playPanel.Controls.Add(btnStop);
        playPanel.Controls.Add(btnDownload);
        playPanel.Controls.Add(trkProgress);

        // ======== 歌曲列表 ========
        lstSongs = new System.Windows.Forms.ListView();
        lstSongs.View = View.Details;
        lstSongs.FullRowSelect = true;
        lstSongs.HideSelection = false;
        lstSongs.MultiSelect = false;
        lstSongs.TabIndex = 3;
        lstSongs.AccessibleName = "歌曲列表";

        colIndex = new ColumnHeader();
        colIndex.Text = "#";
        colIndex.Width = 30;

        colTitle = new ColumnHeader();
        colTitle.Text = "歌曲名";
        colTitle.Width = 250;

        colArtist = new ColumnHeader();
        colArtist.Text = "歌手";
        colArtist.Width = 150;

        colAlbum = new ColumnHeader();
        colAlbum.Text = "专辑";
        colAlbum.Width = 180;

        colDuration = new ColumnHeader();
        colDuration.Text = "时长";
        colDuration.Width = 60;

        lstSongs.Columns.Add(colIndex);
        lstSongs.Columns.Add(colTitle);
        lstSongs.Columns.Add(colArtist);
        lstSongs.Columns.Add(colAlbum);
        lstSongs.Columns.Add(colDuration);

        // ======== Timer ========
        timerProgress = new System.Windows.Forms.Timer(components);
        timerProgress.Interval = 500;

        // ======== MainForm ========
        this.AccessibleName = "播放器";
        this.KeyPreview = true;


        this.Controls.Add(mainMenu);
        this.MainMenuStrip = mainMenu;
        this.Controls.Add(lstSongs);
        this.Controls.Add(topPanel);
        this.Controls.Add(playPanel);
        this.Controls.Add(statusStrip);

        lstSongs.Dock = DockStyle.Fill;
        statusStrip.Dock = DockStyle.Bottom;

        this.Text = "音乐播放器";
        this.Size = new System.Drawing.Size(900, 650);
        this.MinimumSize = new System.Drawing.Size(600, 450);
        this.StartPosition = FormStartPosition.CenterScreen;

        cboSource.TabIndex = 0;
        txtSearch.TabIndex = 1;
        btnSearch.TabIndex = 2;
        lstSongs.TabIndex = 3;
        btnPlay.TabIndex = 4;
        btnStop.TabIndex = 5;
        btnDownload.TabIndex = 6;
        trkProgress.TabIndex = 7;
    }
}
