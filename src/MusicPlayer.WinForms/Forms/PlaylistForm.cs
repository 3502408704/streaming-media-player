using System;
using System.Linq;
using System.Windows.Forms;
using MusicPlayer.WinForms.Abstractions;
using MusicPlayer.WinForms.Models;
using MusicPlayer.WinForms.Services;

namespace MusicPlayer.WinForms.Forms;

internal sealed class PlaylistForm : Form
{
    private readonly IPlaylistManager _playlistManager;
    private readonly MusicSourceManager _sourceManager;
    private readonly ListBox _lstPlaylists;
    private readonly ListView _lstSongs;
    private readonly Button _btnNew;
    private readonly Button _btnDelete;
    private readonly Button _btnPlay;
    private Playlist? _currentPlaylist;

    public SongInfo? SelectedSong { get; private set; }

    public PlaylistForm(IPlaylistManager playlistManager, MusicSourceManager sourceManager)
    {
        _playlistManager = playlistManager;
        _sourceManager = sourceManager;

        Text = "播放列表管理";
        Size = new System.Drawing.Size(700, 500);
        StartPosition = FormStartPosition.CenterParent;
        AccessibleName = "播放列表管理";

        // 左侧面板 - 歌单列表
        var leftPanel = new Panel
        {
            Location = new System.Drawing.Point(12, 12),
            Size = new System.Drawing.Size(200, 400),
        };

        var lblPlaylists = new Label { Text = "歌单", Location = new System.Drawing.Point(0, 0), Size = new System.Drawing.Size(200, 20) };
        _lstPlaylists = new ListBox
        {
            Location = new System.Drawing.Point(0, 22),
            Size = new System.Drawing.Size(200, 340),
            AccessibleName = "歌单列表",
        };
        _lstPlaylists.SelectedIndexChanged += OnPlaylistSelected;

        _btnNew = new Button { Text = "新建", Location = new System.Drawing.Point(0, 365), Size = new System.Drawing.Size(95, 25), AccessibleName = "新建歌单" };
        _btnNew.Click += (_, _) => NewPlaylist();

        _btnDelete = new Button { Text = "删除", Location = new System.Drawing.Point(105, 365), Size = new System.Drawing.Size(95, 25), AccessibleName = "删除歌单" };
        _btnDelete.Click += (_, _) => DeletePlaylist();

        leftPanel.Controls.Add(lblPlaylists);
        leftPanel.Controls.Add(_lstPlaylists);
        leftPanel.Controls.Add(_btnNew);
        leftPanel.Controls.Add(_btnDelete);

        // 右侧面板 - 歌曲列表
        var rightPanel = new Panel
        {
            Location = new System.Drawing.Point(220, 12),
            Size = new System.Drawing.Size(460, 400),
        };

        var lblSongs = new Label { Text = "歌曲", Location = new System.Drawing.Point(0, 0), Size = new System.Drawing.Size(460, 20) };
        _lstSongs = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            Location = new System.Drawing.Point(0, 22),
            Size = new System.Drawing.Size(460, 340),
            AccessibleName = "歌曲列表",
        };
        _lstSongs.Columns.Add("歌曲名", 200);
        _lstSongs.Columns.Add("歌手", 120);
        _lstSongs.Columns.Add("时长", 60);
        _lstSongs.DoubleClick += (_, _) => PlaySelected();

        _btnPlay = new Button { Text = "播放", Location = new System.Drawing.Point(0, 365), Size = new System.Drawing.Size(95, 25), AccessibleName = "播放选中歌曲" };
        _btnPlay.Click += (_, _) => PlaySelected();

        var btnClose = new Button { Text = "关闭", Location = new System.Drawing.Point(365, 365), Size = new System.Drawing.Size(95, 25), DialogResult = DialogResult.Cancel };

        rightPanel.Controls.Add(lblSongs);
        rightPanel.Controls.Add(_lstSongs);
        rightPanel.Controls.Add(_btnPlay);
        rightPanel.Controls.Add(btnClose);

        Controls.Add(leftPanel);
        Controls.Add(rightPanel);

        LoadPlaylists();
    }

    private void LoadPlaylists()
    {
        _lstPlaylists.Items.Clear();
        foreach (var pl in _playlistManager.Playlists)
            _lstPlaylists.Items.Add(pl);
        _lstPlaylists.DisplayMember = "Name";
    }

    private void OnPlaylistSelected(object? sender, EventArgs e)
    {
        if (_lstPlaylists.SelectedItem is not Playlist playlist)
        {
            _lstSongs.Items.Clear();
            return;
        }

        _currentPlaylist = playlist;
        _lstSongs.Items.Clear();
        foreach (var song in playlist.Songs)
        {
            var item = new ListViewItem(song.SongName);
            item.SubItems.Add(song.ArtistName);
            item.SubItems.Add(song.DurationFormatted);
            item.Tag = song;
            _lstSongs.Items.Add(item);
        }
    }

    private void NewPlaylist()
    {
        using var dlg = new Form();
        dlg.Text = "新建歌单";
        dlg.Size = new System.Drawing.Size(350, 150);
        dlg.StartPosition = FormStartPosition.CenterParent;
        dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
        dlg.MaximizeBox = false;
        dlg.MinimizeBox = false;

        var lbl = new System.Windows.Forms.Label();
        lbl.Text = "请输入歌单名称：";
        lbl.Location = new System.Drawing.Point(12, 15);
        lbl.Size = new System.Drawing.Size(300, 20);

        var txt = new System.Windows.Forms.TextBox();
        txt.Text = "我的歌单";
        txt.Location = new System.Drawing.Point(12, 40);
        txt.Size = new System.Drawing.Size(300, 23);
        txt.SelectAll();

        var btnOk = new System.Windows.Forms.Button();
        btnOk.Text = "确定";
        btnOk.DialogResult = DialogResult.OK;
        btnOk.Location = new System.Drawing.Point(150, 75);
        btnOk.Size = new System.Drawing.Size(75, 25);

        var btnCancel = new System.Windows.Forms.Button();
        btnCancel.Text = "取消";
        btnCancel.DialogResult = DialogResult.Cancel;
        btnCancel.Location = new System.Drawing.Point(235, 75);
        btnCancel.Size = new System.Drawing.Size(75, 25);

        dlg.Controls.Add(lbl);
        dlg.Controls.Add(txt);
        dlg.Controls.Add(btnOk);
        dlg.Controls.Add(btnCancel);
        dlg.AcceptButton = btnOk;
        dlg.CancelButton = btnCancel;

        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            var name = txt.Text.Trim();
            if (!string.IsNullOrWhiteSpace(name))
            {
                _playlistManager.CreatePlaylist(name);
                LoadPlaylists();
                _lstPlaylists.SelectedIndex = _lstPlaylists.Items.Count - 1;
            }
        }
    }

    private void DeletePlaylist()
    {
        if (_lstPlaylists.SelectedItem is not Playlist playlist) return;
        if (MessageBox.Show($"确定删除歌单「{playlist.Name}」吗？", "确认删除",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            _playlistManager.DeletePlaylist(playlist.Id);
            LoadPlaylists();
        }
    }

    private void PlaySelected()
    {
        if (_lstSongs.SelectedItems.Count == 0) return;
        SelectedSong = _lstSongs.SelectedItems[0].Tag as SongInfo;
        if (SelectedSong != null)
            DialogResult = DialogResult.OK;
    }
}
