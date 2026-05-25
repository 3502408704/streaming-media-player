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
    private System.Windows.Forms.ContextMenuStrip songContextMenu;
    private System.Windows.Forms.ToolStripMenuItem ctxPlay;
    private System.Windows.Forms.ToolStripMenuItem ctxDownload;
    private System.Windows.Forms.ToolStripMenuItem ctxLyrics;
    private System.Windows.Forms.ToolStripSeparator ctxSep1;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        
        // MenuStrip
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

        // ContextMenuStrip
        songContextMenu = new System.Windows.Forms.ContextMenuStrip();
        songContextMenu.AccessibleName = "歌曲操作";
        
        ctxPlay = new System.Windows.Forms.ToolStripMenuItem();
        ctxPlay.Text = "播放(&P)";
        ctxPlay.Click += CtxPlay_Click;
        
        ctxDownload = new System.Windows.Forms.ToolStripMenuItem();
        ctxDownload.Text = "下载(&D)";
        ctxDownload.Click += CtxDownload_Click;
        
        ctxLyrics = new System.Windows.Forms.ToolStripMenuItem();
        ctxLyrics.Text = "查看歌词(&L)";
        ctxLyrics.Click += CtxLyrics_Click;
        
        ctxSep1 = new System.Windows.Forms.ToolStripSeparator();
        
        songContextMenu.Items.Add(ctxPlay);
        songContextMenu.Items.Add(ctxDownload);
        songContextMenu.Items.Add(ctxSep1);
        songContextMenu.Items.Add(ctxLyrics);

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
        lstSongs.ContextMenuStrip = songContextMenu;
        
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
        
        // MainForm
        this.AccessibleName = "播放器";
        this.KeyPreview = true;
        this.MainMenuStrip = mainMenu;
        this.Controls.Add(mainMenu);
        this.Controls.Add(lstSongs);
        this.Controls.Add(topPanel);
        this.Controls.Add(statusStrip);
        
        topPanel.Dock = DockStyle.Top;
        lstSongs.Dock = DockStyle.Fill;
        statusStrip.Dock = DockStyle.Bottom;
        
        topPanel.SendToBack();
        lstSongs.BringToFront();
        
        this.Text = "音乐播放器";
        this.Size = new System.Drawing.Size(900, 600);
        this.MinimumSize = new System.Drawing.Size(600, 400);
        
        cboSource.TabIndex = 0;
        txtSearch.TabIndex = 1;
        btnSearch.TabIndex = 2;
        lstSongs.TabIndex = 3;
    }
}
