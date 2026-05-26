namespace MusicPlayer.WinForms.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    // 菜单
    private System.Windows.Forms.MenuStrip menuStrip;
    private System.Windows.Forms.ToolStripMenuItem menuFile;
    private System.Windows.Forms.ToolStripMenuItem menuFileOpenFile;
    private System.Windows.Forms.ToolStripMenuItem menuFilePlaylist;
    private System.Windows.Forms.ToolStripMenuItem menuFileExit;
    private System.Windows.Forms.ToolStripMenuItem menuPlayback;
    private System.Windows.Forms.ToolStripMenuItem menuPlayPlayPause;
    private System.Windows.Forms.ToolStripMenuItem menuPlayStop;
    private System.Windows.Forms.ToolStripMenuItem menuPlayNext;
    private System.Windows.Forms.ToolStripMenuItem menuPlayPrev;
    private System.Windows.Forms.ToolStripMenuItem menuPlayLyrics;
    private System.Windows.Forms.ToolStripMenuItem menuPlayDownload;
    private System.Windows.Forms.ToolStripMenuItem menuTools;
    private System.Windows.Forms.ToolStripMenuItem menuToolsDlManager;
    private System.Windows.Forms.ToolStripMenuItem menuToolsSettings;
    private System.Windows.Forms.ToolStripMenuItem menuHelp;
    private System.Windows.Forms.ToolStripMenuItem menuHelpShortcuts;
    private System.Windows.Forms.ToolStripMenuItem menuHelpAbout;

    // 搜索面板
    private System.Windows.Forms.Panel topPanel;
    private System.Windows.Forms.ComboBox cboSource;
    private System.Windows.Forms.TextBox txtSearch;
    private System.Windows.Forms.Button btnSearch;

    // 歌曲列表
    private System.Windows.Forms.ListView lstSongs;
    private System.Windows.Forms.ColumnHeader colTitle;
    private System.Windows.Forms.ColumnHeader colArtist;
    private System.Windows.Forms.ColumnHeader colAlbum;
    private System.Windows.Forms.ColumnHeader colDuration;

    // 状态栏
    private System.Windows.Forms.StatusStrip statusStrip;
    private System.Windows.Forms.ToolStripStatusLabel lblStatus;

    // 右键菜单
    private System.Windows.Forms.ContextMenuStrip ctxMenu;
    private System.Windows.Forms.ToolStripMenuItem ctxPlay;
    private System.Windows.Forms.ToolStripMenuItem ctxDownload;
    private System.Windows.Forms.ToolStripMenuItem ctxLyrics;

    // 进度定时器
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

        // ======== 菜单 (MenuStrip) ========
        // .NET 8.0 不支持经典 MainMenu，使用 MenuStrip 作为唯一可行方案
        menuStrip = new System.Windows.Forms.MenuStrip();
        menuStrip.TabIndex = 0;

        menuFile = new System.Windows.Forms.ToolStripMenuItem();
        menuFile.Text = "文件(&F)";
        menuFileOpenFile = new System.Windows.Forms.ToolStripMenuItem();
        menuFileOpenFile.Text = "打开文件(&O)...";
        menuFilePlaylist = new System.Windows.Forms.ToolStripMenuItem();
        menuFilePlaylist.Text = "播放列表(&P)...";
        menuFileExit = new System.Windows.Forms.ToolStripMenuItem();
        menuFileExit.Text = "退出(&X)";

        menuFile.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            menuFileOpenFile, menuFilePlaylist,
            new System.Windows.Forms.ToolStripSeparator(),
            menuFileExit
        });

        menuPlayback = new System.Windows.Forms.ToolStripMenuItem();
        menuPlayback.Text = "播放(&P)";
        menuPlayPlayPause = new System.Windows.Forms.ToolStripMenuItem();
        menuPlayPlayPause.Text = "播放/暂停(&P)";
        menuPlayStop = new System.Windows.Forms.ToolStripMenuItem();
        menuPlayStop.Text = "停止(&S)";
        menuPlayNext = new System.Windows.Forms.ToolStripMenuItem();
        menuPlayNext.Text = "下一首(&N)";
        menuPlayPrev = new System.Windows.Forms.ToolStripMenuItem();
        menuPlayPrev.Text = "上一首(&R)";
        menuPlayLyrics = new System.Windows.Forms.ToolStripMenuItem();
        menuPlayLyrics.Text = "歌词(&L)";
        menuPlayDownload = new System.Windows.Forms.ToolStripMenuItem();
        menuPlayDownload.Text = "下载(&D)";

        menuPlayback.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            menuPlayPlayPause, menuPlayStop,
            new System.Windows.Forms.ToolStripSeparator(),
            menuPlayNext, menuPlayPrev,
            new System.Windows.Forms.ToolStripSeparator(),
            menuPlayLyrics, menuPlayDownload
        });

        menuTools = new System.Windows.Forms.ToolStripMenuItem();
        menuTools.Text = "工具(&T)";
        menuToolsDlManager = new System.Windows.Forms.ToolStripMenuItem();
        menuToolsDlManager.Text = "下载管理(&M)...";
        menuToolsSettings = new System.Windows.Forms.ToolStripMenuItem();
        menuToolsSettings.Text = "设置(&S)...";

        menuTools.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            menuToolsDlManager,
            new System.Windows.Forms.ToolStripSeparator(),
            menuToolsSettings
        });

        menuHelp = new System.Windows.Forms.ToolStripMenuItem();
        menuHelp.Text = "帮助(&H)";
        menuHelpShortcuts = new System.Windows.Forms.ToolStripMenuItem();
        menuHelpShortcuts.Text = "快捷键(&K)...";
        menuHelpAbout = new System.Windows.Forms.ToolStripMenuItem();
        menuHelpAbout.Text = "关于(&A)...";

        menuHelp.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            menuHelpShortcuts,
            new System.Windows.Forms.ToolStripSeparator(),
            menuHelpAbout
        });

        menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            menuFile, menuPlayback, menuTools, menuHelp
        });

        // ======== 右键菜单 ========
        ctxMenu = new System.Windows.Forms.ContextMenuStrip();

        ctxPlay = new System.Windows.Forms.ToolStripMenuItem();
        ctxPlay.Text = "播放(&P)";
        ctxDownload = new System.Windows.Forms.ToolStripMenuItem();
        ctxDownload.Text = "下载(&D)";
        ctxLyrics = new System.Windows.Forms.ToolStripMenuItem();
        ctxLyrics.Text = "歌词(&L)";

        ctxMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            ctxPlay, ctxDownload,
            new System.Windows.Forms.ToolStripSeparator(),
            ctxLyrics
        });

        // ======== 顶部搜索面板 ========
        topPanel = new System.Windows.Forms.Panel();
        topPanel.TabStop = false;
        topPanel.Dock = System.Windows.Forms.DockStyle.Top;
        topPanel.Height = 40;

        cboSource = new System.Windows.Forms.ComboBox();
        cboSource.TabIndex = 1;
        cboSource.AccessibleName = "数据源";
        cboSource.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        cboSource.Location = new System.Drawing.Point(12, 8);
        cboSource.Size = new System.Drawing.Size(110, 23);

        txtSearch = new System.Windows.Forms.TextBox();
        txtSearch.TabIndex = 2;
        txtSearch.AccessibleName = "搜索";
        txtSearch.Location = new System.Drawing.Point(128, 8);
        txtSearch.Size = new System.Drawing.Size(280, 23);

        btnSearch = new System.Windows.Forms.Button();
        btnSearch.TabIndex = 3;
        btnSearch.Text = "搜索(&S)";
        btnSearch.Location = new System.Drawing.Point(414, 7);
        btnSearch.Size = new System.Drawing.Size(75, 23);
        // btnSearch 的 Text 属性 "搜索(&S)" 已包含语义，不需再设 AccessibleName
        // 避免屏幕阅读器重复朗读

        topPanel.Controls.AddRange(new System.Windows.Forms.Control[] {
            cboSource, txtSearch, btnSearch
        });

        // ======== 歌曲列表 ========
        lstSongs = new System.Windows.Forms.ListView();
        lstSongs.TabIndex = 4;
        lstSongs.AccessibleName = "搜索结果";
        lstSongs.View = System.Windows.Forms.View.Details;
        lstSongs.FullRowSelect = true;
        lstSongs.HideSelection = false;
        lstSongs.MultiSelect = false;
        lstSongs.ContextMenuStrip = ctxMenu;
        lstSongs.Dock = System.Windows.Forms.DockStyle.Fill;

        colTitle = new System.Windows.Forms.ColumnHeader();
        colTitle.Text = "歌曲名";
        colTitle.Width = 250;

        colArtist = new System.Windows.Forms.ColumnHeader();
        colArtist.Text = "歌手";
        colArtist.Width = 150;

        colAlbum = new System.Windows.Forms.ColumnHeader();
        colAlbum.Text = "专辑";
        colAlbum.Width = 180;

        colDuration = new System.Windows.Forms.ColumnHeader();
        colDuration.Text = "时长";
        colDuration.Width = 60;

        lstSongs.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            colTitle, colArtist, colAlbum, colDuration
        });

        // ======== 状态栏 ========
        statusStrip = new System.Windows.Forms.StatusStrip();
        statusStrip.TabIndex = 10;
        statusStrip.AccessibleName = "状态";

        lblStatus = new System.Windows.Forms.ToolStripStatusLabel();
        lblStatus.Text = "就绪";
        lblStatus.Spring = true;
        lblStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

        statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            lblStatus
        });

        // ======== 定时器 ========
        timerProgress = new System.Windows.Forms.Timer(components);
        timerProgress.Interval = 500;

        // ======== 主窗体 ========
        this.AccessibleName = "音乐播放器";
        this.MainMenuStrip = menuStrip;
        this.KeyPreview = true;
        this.Text = "音乐播放器";
        this.Size = new System.Drawing.Size(900, 600);
        this.MinimumSize = new System.Drawing.Size(500, 350);
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;

        this.Controls.AddRange(new System.Windows.Forms.Control[] {
            menuStrip, lstSongs, topPanel, statusStrip
        });
    }
}
