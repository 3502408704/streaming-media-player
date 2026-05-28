namespace MusicPlayer.WinForms.Forms;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    // 经典菜单（.NET 4.8 原生支持）
    private System.Windows.Forms.MainMenu mainMenu;
    private System.Windows.Forms.MenuItem menuFile;
    private System.Windows.Forms.MenuItem menuFileOpenFile;
    private System.Windows.Forms.MenuItem menuFilePlaylist;
    private System.Windows.Forms.MenuItem menuFileSep1;
    private System.Windows.Forms.MenuItem menuFileExit;

    private System.Windows.Forms.MenuItem menuPlayback;
    private System.Windows.Forms.MenuItem menuPlayPlayPause;
    private System.Windows.Forms.MenuItem menuPlayStop;
    private System.Windows.Forms.MenuItem menuPlaySep1;
    private System.Windows.Forms.MenuItem menuPlayNext;
    private System.Windows.Forms.MenuItem menuPlayPrev;
    private System.Windows.Forms.MenuItem menuPlaySep2;
    private System.Windows.Forms.MenuItem menuPlayLyrics;
    private System.Windows.Forms.MenuItem menuPlayDownload;
    private System.Windows.Forms.MenuItem menuPlayCopyUrl;
    private System.Windows.Forms.MenuItem menuPlaySpeakLyric;
    private System.Windows.Forms.MenuItem menuPlayLyricOffset;

    private System.Windows.Forms.MenuItem menuTools;
    private System.Windows.Forms.MenuItem menuToolsDlManager;
    private System.Windows.Forms.MenuItem menuToolsSep1;
    private System.Windows.Forms.MenuItem menuToolsSettings;

    private System.Windows.Forms.MenuItem menuHelp;
    private System.Windows.Forms.MenuItem menuHelpShortcuts;
    private System.Windows.Forms.MenuItem menuHelpSep1;
    private System.Windows.Forms.MenuItem menuHelpAbout;

    // 搜索面板
    private System.Windows.Forms.Panel topPanel;
    private System.Windows.Forms.ComboBox cboSource;
    private System.Windows.Forms.TextBox txtSearch;
    private System.Windows.Forms.Button btnSearch;
    private System.Windows.Forms.Label lblRegion;
    private System.Windows.Forms.ComboBox cboRegion;

    // 歌曲列表
    private System.Windows.Forms.ListView lstSongs;
    private System.Windows.Forms.ColumnHeader colTitle;
    private System.Windows.Forms.ColumnHeader colArtist;
    private System.Windows.Forms.ColumnHeader colAlbum;
    private System.Windows.Forms.ColumnHeader colDuration;

    // 状态栏（经典）
    private System.Windows.Forms.StatusBar statusBar;
    private System.Windows.Forms.StatusBarPanel sbpStatus;

    // 右键菜单（经典）
    private System.Windows.Forms.ContextMenu ctxMenu;
    private System.Windows.Forms.MenuItem ctxPlay;
    private System.Windows.Forms.MenuItem ctxDownload;
    private System.Windows.Forms.MenuItem ctxSep1;
    private System.Windows.Forms.MenuItem ctxLyrics;
    private System.Windows.Forms.MenuItem ctxCopyUrl;
    private System.Windows.Forms.MenuItem ctxSpeakLyric;

    // 定时器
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

        // ======== 经典菜单 ========
        mainMenu = new System.Windows.Forms.MainMenu(components);

        menuFile = new System.Windows.Forms.MenuItem(); menuFile.Text = "文件(&F)";
        menuFileOpenFile = new System.Windows.Forms.MenuItem(); menuFileOpenFile.Text = "打开文件(&O)...";
        menuFilePlaylist = new System.Windows.Forms.MenuItem(); menuFilePlaylist.Text = "播放列表(&P)...";
        menuFileSep1 = new System.Windows.Forms.MenuItem(); menuFileSep1.Text = "-";
        menuFileExit = new System.Windows.Forms.MenuItem(); menuFileExit.Text = "退出(&X)";

        menuFile.MenuItems.AddRange(new System.Windows.Forms.MenuItem[] {
            menuFileOpenFile, menuFilePlaylist, menuFileSep1, menuFileExit
        });

        menuPlayback = new System.Windows.Forms.MenuItem(); menuPlayback.Text = "播放(&P)";
        menuPlayPlayPause = new System.Windows.Forms.MenuItem(); menuPlayPlayPause.Text = "播放/暂停(&P)";
        menuPlayStop = new System.Windows.Forms.MenuItem(); menuPlayStop.Text = "停止(&S)";
        menuPlaySep1 = new System.Windows.Forms.MenuItem(); menuPlaySep1.Text = "-";
        menuPlayNext = new System.Windows.Forms.MenuItem(); menuPlayNext.Text = "下一首(&N)";
        menuPlayPrev = new System.Windows.Forms.MenuItem(); menuPlayPrev.Text = "上一首(&R)";
        menuPlaySep2 = new System.Windows.Forms.MenuItem(); menuPlaySep2.Text = "-";
        menuPlayLyrics = new System.Windows.Forms.MenuItem(); menuPlayLyrics.Text = "歌词(&L)";
        menuPlayDownload = new System.Windows.Forms.MenuItem(); menuPlayDownload.Text = "下载(&D)";
        menuPlayCopyUrl = new System.Windows.Forms.MenuItem(); menuPlayCopyUrl.Text = "复制播放地址(&C)";
        menuPlaySpeakLyric = new System.Windows.Forms.MenuItem(); menuPlaySpeakLyric.Text = "朗读歌词: 关(&S)"; menuPlaySpeakLyric.RadioCheck = true;
        menuPlayLyricOffset = new System.Windows.Forms.MenuItem(); menuPlayLyricOffset.Text = "歌词偏移(&O)...";

        menuPlayback.MenuItems.AddRange(new System.Windows.Forms.MenuItem[] {
            menuPlayPlayPause, menuPlayStop, menuPlaySep1,
            menuPlayNext, menuPlayPrev, menuPlaySep2,
            menuPlayLyrics, menuPlaySpeakLyric, menuPlayLyricOffset, menuPlayDownload
        });

        menuTools = new System.Windows.Forms.MenuItem(); menuTools.Text = "工具(&T)";
        menuToolsDlManager = new System.Windows.Forms.MenuItem(); menuToolsDlManager.Text = "下载管理(&M)...";
        menuToolsSep1 = new System.Windows.Forms.MenuItem(); menuToolsSep1.Text = "-";
        menuToolsSettings = new System.Windows.Forms.MenuItem(); menuToolsSettings.Text = "设置(&S)...";

        menuTools.MenuItems.AddRange(new System.Windows.Forms.MenuItem[] {
            menuToolsDlManager, menuToolsSep1, menuToolsSettings
        });

        menuHelp = new System.Windows.Forms.MenuItem(); menuHelp.Text = "帮助(&H)";
        menuHelpShortcuts = new System.Windows.Forms.MenuItem(); menuHelpShortcuts.Text = "快捷键(&K)...";
        menuHelpSep1 = new System.Windows.Forms.MenuItem(); menuHelpSep1.Text = "-";
        menuHelpAbout = new System.Windows.Forms.MenuItem(); menuHelpAbout.Text = "关于(&A)...";

        menuHelp.MenuItems.AddRange(new System.Windows.Forms.MenuItem[] {
            menuHelpShortcuts, menuHelpSep1, menuHelpAbout
        });

        mainMenu.MenuItems.AddRange(new System.Windows.Forms.MenuItem[] {
            menuFile, menuPlayback, menuTools, menuHelp
        });

        // ======== 右键菜单（经典） ========
        ctxMenu = new System.Windows.Forms.ContextMenu();

        ctxPlay = new System.Windows.Forms.MenuItem(); ctxPlay.Text = "播放(&P)";
        ctxDownload = new System.Windows.Forms.MenuItem(); ctxDownload.Text = "下载(&D)";
        ctxSep1 = new System.Windows.Forms.MenuItem(); ctxSep1.Text = "-";
        ctxLyrics = new System.Windows.Forms.MenuItem(); ctxLyrics.Text = "歌词(&L)";
        ctxCopyUrl = new System.Windows.Forms.MenuItem(); ctxCopyUrl.Text = "复制播放地址(&C)";
        ctxSpeakLyric = new System.Windows.Forms.MenuItem(); ctxSpeakLyric.Text = "朗读歌词: 关(&S)"; ctxSpeakLyric.RadioCheck = true;

        ctxMenu.MenuItems.AddRange(new System.Windows.Forms.MenuItem[] {
            ctxPlay, ctxDownload, ctxSep1, ctxLyrics, ctxSpeakLyric, ctxCopyUrl
        });

        // ======== 搜索面板 ========
        topPanel = new System.Windows.Forms.Panel();
        topPanel.TabStop = false;
        topPanel.TabIndex = 10;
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

        lblRegion = new System.Windows.Forms.Label();
        lblRegion.AutoSize = true;
        lblRegion.Text = "地区:";
        lblRegion.Location = new System.Drawing.Point(500, 10);
        lblRegion.Visible = false;
        lblRegion.TabStop = false;

        cboRegion = new System.Windows.Forms.ComboBox();
        cboRegion.TabIndex = 4;
        cboRegion.AccessibleName = "地区";
        cboRegion.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        cboRegion.Location = new System.Drawing.Point(544, 8);
        cboRegion.Size = new System.Drawing.Size(90, 23);
        cboRegion.Visible = false;
        cboRegion.Items.AddRange(new object[] { "cn (中国)", "us (美国)", "jp (日本)" });
        cboRegion.SelectedIndex = 0;

        topPanel.Controls.AddRange(new System.Windows.Forms.Control[] {
            cboSource, txtSearch, btnSearch, lblRegion, cboRegion
        });

        // ======== 歌曲列表 ========
        lstSongs = new System.Windows.Forms.ListView();
        lstSongs.TabIndex = 4;
        lstSongs.AccessibleName = "搜索结果";
        lstSongs.View = System.Windows.Forms.View.Details;
        lstSongs.FullRowSelect = true;
        lstSongs.HideSelection = false;
        lstSongs.MultiSelect = false;
        lstSongs.ContextMenu = ctxMenu;
        lstSongs.Dock = System.Windows.Forms.DockStyle.Fill;

        colTitle = new System.Windows.Forms.ColumnHeader(); colTitle.Text = "歌曲名"; colTitle.Width = 250;
        colArtist = new System.Windows.Forms.ColumnHeader(); colArtist.Text = "歌手"; colArtist.Width = 150;
        colAlbum = new System.Windows.Forms.ColumnHeader(); colAlbum.Text = "专辑"; colAlbum.Width = 180;
        colDuration = new System.Windows.Forms.ColumnHeader(); colDuration.Text = "时长"; colDuration.Width = 60;

        lstSongs.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            colTitle, colArtist, colAlbum, colDuration
        });

        // ======== 状态栏（经典） ========
        statusBar = new System.Windows.Forms.StatusBar();
        statusBar.TabIndex = 20;
        statusBar.AccessibleName = "状态";
        statusBar.ShowPanels = true;

        sbpStatus = new System.Windows.Forms.StatusBarPanel();
        sbpStatus.Text = "就绪";
        sbpStatus.AutoSize = System.Windows.Forms.StatusBarPanelAutoSize.Spring;

        statusBar.Panels.AddRange(new System.Windows.Forms.StatusBarPanel[] { sbpStatus });

        // ======== 定时器 ========
        timerProgress = new System.Windows.Forms.Timer(components);
        timerProgress.Interval = 500;

        // ======== 主窗体 ========
        this.AccessibleName = "音乐播放器";
        this.Menu = mainMenu;
        this.KeyPreview = true;
        this.Text = "音乐播放器";
        this.Size = new System.Drawing.Size(900, 600);
        this.MinimumSize = new System.Drawing.Size(500, 350);
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;

        this.Controls.AddRange(new System.Windows.Forms.Control[] {
            lstSongs, topPanel, statusBar
        });
    }
}





