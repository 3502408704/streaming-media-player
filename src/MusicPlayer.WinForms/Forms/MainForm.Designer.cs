namespace MusicPlayer.WinForms.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;
    private System.Windows.Forms.MenuStrip mainMenu;
    private System.Windows.Forms.ToolStripMenuItem menuFile;
    private System.Windows.Forms.ToolStripMenuItem menuFileExit;
    private System.Windows.Forms.ToolStripMenuItem menuHelp;
    private System.Windows.Forms.ToolStripMenuItem menuHelpAbout;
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
    private System.Windows.Forms.StatusStrip statusStrip;
    private System.Windows.Forms.ToolStripStatusLabel lblStatus;
    private System.Windows.Forms.Panel playerPanel;
    private System.Windows.Forms.Button btnPlay;
    private System.Windows.Forms.Button btnPause;
    private System.Windows.Forms.Button btnStop;
    private System.Windows.Forms.Button btnDownload;
    private System.Windows.Forms.TrackBar trackProgress;
    private System.Windows.Forms.Label lblTime;
    private System.Windows.Forms.Label lblSongInfo;
    private System.Windows.Forms.Panel lyricPanel;
    private System.Windows.Forms.ListBox lstLyric;
    private System.Windows.Forms.Timer timerProgress;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        
        // MenuStrip — MainMenu/MenuItem 在 .NET 8 中已移除，使用 MenuStrip
        mainMenu = new System.Windows.Forms.MenuStrip();
        mainMenu.AccessibleName = "菜单";
        
        menuFile = new System.Windows.Forms.ToolStripMenuItem();
        menuFile.Text = "文件(&F)";
        
        menuFileExit = new System.Windows.Forms.ToolStripMenuItem();
        menuFileExit.Text = "退出(&X)";
        menuFileExit.Click += MenuFileExit_Click;
        
        menuFile.DropDownItems.Add(menuFileExit);
        
        menuHelp = new System.Windows.Forms.ToolStripMenuItem();
        menuHelp.Text = "帮助(&H)";
        
        menuHelpAbout = new System.Windows.Forms.ToolStripMenuItem();
        menuHelpAbout.Text = "关于(&A)";
        menuHelpAbout.Click += MenuHelpAbout_Click;
        
        menuHelp.DropDownItems.Add(menuHelpAbout);
        
        mainMenu.Items.Add(menuFile);
        mainMenu.Items.Add(menuHelp);
        
        // StatusStrip
        statusStrip = new System.Windows.Forms.StatusStrip();
        lblStatus = new System.Windows.Forms.ToolStripStatusLabel();
        lblStatus.Text = "就绪";
        lblStatus.AccessibleName = "状态";
        statusStrip.Items.Add(lblStatus);

        // 顶部搜索面板
        topPanel = new System.Windows.Forms.Panel();
        topPanel.TabStop = false;
        topPanel.AccessibleName = "搜索区域";
        
        cboSource = new System.Windows.Forms.ComboBox();
        cboSource.Items.AddRange(new object[] { "网易云音乐" });
        cboSource.SelectedIndex = 0;
        cboSource.TabIndex = 0;
        cboSource.AccessibleName = "数据源";
        cboSource.Location = new System.Drawing.Point(12, 12);
        cboSource.Size = new System.Drawing.Size(100, 23);
        cboSource.DropDownStyle = ComboBoxStyle.DropDownList;
        
        txtSearch = new System.Windows.Forms.TextBox();
        txtSearch.TabIndex = 1;
        txtSearch.AccessibleName = "搜索";
        txtSearch.Location = new System.Drawing.Point(118, 12);
        txtSearch.Size = new System.Drawing.Size(300, 23);
        
        btnSearch = new System.Windows.Forms.Button();
        btnSearch.Text = "搜索(&S)";
        btnSearch.TabIndex = 2;
        btnSearch.AccessibleName = "搜索";
        btnSearch.Location = new System.Drawing.Point(424, 11);
        btnSearch.Size = new System.Drawing.Size(75, 23);
        btnSearch.Click += BtnSearch_Click;
        
        topPanel.Controls.Add(cboSource);
        topPanel.Controls.Add(txtSearch);
        topPanel.Controls.Add(btnSearch);
        topPanel.Dock = DockStyle.Top;
        topPanel.Height = 45;

        // 歌曲列表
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
        
        lstSongs.DoubleClick += LstSongs_DoubleClick;
        lstSongs.KeyDown += LstSongs_KeyDown;
        
        // 播放控制面板
        playerPanel = new System.Windows.Forms.Panel();
        playerPanel.TabStop = false;
        playerPanel.AccessibleName = "播放控制";
        playerPanel.Dock = DockStyle.Bottom;
        playerPanel.Height = 80;
        
        btnPlay = new System.Windows.Forms.Button();
        btnPlay.Text = "▶ 播放";
        btnPlay.TabIndex = 10;
        btnPlay.AccessibleName = "播放";
        btnPlay.Location = new System.Drawing.Point(12, 10);
        btnPlay.Size = new System.Drawing.Size(80, 30);
        btnPlay.Click += BtnPlay_Click;
        
        btnPause = new System.Windows.Forms.Button();
        btnPause.Text = "⏸ 暂停";
        btnPause.TabIndex = 11;
        btnPause.AccessibleName = "暂停";
        btnPause.Location = new System.Drawing.Point(98, 10);
        btnPause.Size = new System.Drawing.Size(80, 30);
        btnPause.Enabled = false;
        btnPause.Click += BtnPause_Click;
        
        btnStop = new System.Windows.Forms.Button();
        btnStop.Text = "■ 停止";
        btnStop.TabIndex = 12;
        btnStop.AccessibleName = "停止";
        btnStop.Location = new System.Drawing.Point(184, 10);
        btnStop.Size = new System.Drawing.Size(80, 30);
        btnStop.Enabled = false;
        btnStop.Click += BtnStop_Click;
        
        btnDownload = new System.Windows.Forms.Button();
        btnDownload.Text = "⬇ 下载";
        btnDownload.TabIndex = 13;
        btnDownload.AccessibleName = "下载选中歌曲";
        btnDownload.Location = new System.Drawing.Point(270, 10);
        btnDownload.Size = new System.Drawing.Size(80, 30);
        btnDownload.Click += BtnDownload_Click;
        
        lblSongInfo = new System.Windows.Forms.Label();
        lblSongInfo.Text = "未选择歌曲";
        lblSongInfo.AutoSize = false;
        lblSongInfo.Location = new System.Drawing.Point(12, 45);
        lblSongInfo.Size = new System.Drawing.Size(400, 16);
        lblSongInfo.AccessibleName = "当前歌曲信息";
        lblSongInfo.TabStop = false;
        
        trackProgress = new System.Windows.Forms.TrackBar();
        trackProgress.TabIndex = 14;
        trackProgress.AccessibleName = "播放进度";
        trackProgress.Location = new System.Drawing.Point(360, 14);
        trackProgress.Size = new System.Drawing.Size(400, 45);
        trackProgress.TickStyle = TickStyle.None;
        trackProgress.ValueChanged += TrackProgress_ValueChanged;
        
        lblTime = new System.Windows.Forms.Label();
        lblTime.Text = "00:00 / 00:00";
        lblTime.AutoSize = false;
        lblTime.Location = new System.Drawing.Point(770, 14);
        lblTime.Size = new System.Drawing.Size(100, 20);
        lblTime.TextAlign = ContentAlignment.MiddleLeft;
        lblTime.AccessibleName = "播放时间";
        lblTime.TabStop = false;
        
        playerPanel.Controls.Add(btnPlay);
        playerPanel.Controls.Add(btnPause);
        playerPanel.Controls.Add(btnStop);
        playerPanel.Controls.Add(btnDownload);
        playerPanel.Controls.Add(lblSongInfo);
        playerPanel.Controls.Add(trackProgress);
        playerPanel.Controls.Add(lblTime);
        
        // 歌词面板
        lyricPanel = new System.Windows.Forms.Panel();
        lyricPanel.TabStop = false;
        lyricPanel.AccessibleName = "歌词区域";
        
        lstLyric = new System.Windows.Forms.ListBox();
        lstLyric.TabIndex = 20;
        lstLyric.AccessibleName = "歌词";
        lstLyric.Dock = DockStyle.Fill;
        lstLyric.IntegralHeight = false;
        lstLyric.SelectionMode = SelectionMode.One;
        
        lyricPanel.Controls.Add(lstLyric);
        lyricPanel.Dock = DockStyle.Right;
        lyricPanel.Width = 300;
        
        // Progress Timer
        timerProgress = new System.Windows.Forms.Timer(components);
        timerProgress.Interval = 500;
        timerProgress.Tick += TimerProgress_Tick;
        
        // MainForm
        this.AccessibleName = "播放器";
        this.MainMenuStrip = mainMenu;
        this.Controls.Add(mainMenu);
        this.Controls.Add(lstSongs);
        this.Controls.Add(lyricPanel);
        this.Controls.Add(topPanel);
        this.Controls.Add(statusStrip);
        this.Controls.Add(playerPanel);
        
        topPanel.Dock = DockStyle.Top;
        lstSongs.Dock = DockStyle.Fill;
        playerPanel.Dock = DockStyle.Bottom;
        lyricPanel.Dock = DockStyle.Right;
        statusStrip.Dock = DockStyle.Bottom;
        
        topPanel.SendToBack();
        lstSongs.BringToFront();
        
        this.Text = "音乐播放器";
        this.Size = new System.Drawing.Size(1200, 700);
        this.MinimumSize = new System.Drawing.Size(900, 500);
        
        cboSource.TabIndex = 0;
        txtSearch.TabIndex = 1;
        btnSearch.TabIndex = 2;
        lstSongs.TabIndex = 3;
        btnPlay.TabIndex = 10;
        btnPause.TabIndex = 11;
        btnStop.TabIndex = 12;
        btnDownload.TabIndex = 13;
        trackProgress.TabIndex = 14;
        lstLyric.TabIndex = 20;
    }
}
