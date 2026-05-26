using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MusicPlayer.WinForms.Abstractions;
using MusicPlayer.WinForms.Controls;
using MusicPlayer.WinForms.Models;
using MusicPlayer.WinForms.Services;

namespace MusicPlayer.WinForms.Forms;

public partial class MainForm : Form
{
    private readonly IPlayerService _player;
    private readonly MusicSourceManager _sourceManager;
    private readonly SettingsService _settings;
    private readonly ShortcutManager _shortcuts;
    private readonly PlaylistManager _playlistManager;
    private IMusicSource? _currentSource;
    private List<SongInfo> _currentSongs = new();
    private SongInfo? _currentSong;
    private LyricsForm? _lyricsForm;
    private LyricData? _currentLyric;
    private List<string> _recentPlays = new();
    private bool _isUserDraggingProgress;
    private VolumeControl _volumeControl = default!;

    public MainForm()
    {
        _settings = new SettingsService();
        _shortcuts = new ShortcutManager();
        _player = new PlayerService();
        _sourceManager = new MusicSourceManager();
        _playlistManager = new PlaylistManager();

        InitializeComponent();

        _player.StateChanged += OnPlayerStateChanged;
        _player.PlaybackEnded += OnPlaybackEnded;
        _player.PlaybackFailed += OnPlaybackFailed;
        _player.Initialize();
        _player.Volume = _settings.PlaybackQuality == "0" ? 0 : 80;

        SetupSourceCombo();
        SetupVolumeControl();
        SetupEventHandlers();
        SetupMenu();

        this.Load += (_, _) => txtSearch.Focus();
    }

    private void SetupSourceCombo()
    {
        cboSource.Items.Clear();
        foreach (var src in _sourceManager.GetSourceList())
            cboSource.Items.Add($"{src.Value} ({src.Key})");
        cboSource.SelectedIndex = 0;
        UpdateCurrentSource();
    }

    private void SetupVolumeControl()
    {
        statusStrip.Items.Clear();

        var statusLabel = new ToolStripStatusLabel("就绪") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        statusStrip.Items.Add(statusLabel);
        lblStatus = statusLabel;

        _volumeControl = new VolumeControl { Volume = 80 };
        var host = new ToolStripControlHost(_volumeControl) { Alignment = ToolStripItemAlignment.Right };
        statusStrip.Items.Add(host);

        _volumeControl.VolumeChanged += (_, vol) =>
        {
            _player.Volume = vol;
            statusLabel.Text = $"音量: {vol}%";
        };
    }

    private void SetupEventHandlers()
    {
        txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                btnSearch.PerformClick();
            }
        };

        cboSource.SelectedIndexChanged += (_, _) => UpdateCurrentSource();
        btnSearch.Click += async (_, _) => await DoSearch();
        lstSongs.DoubleClick += async (_, _) => await StartPlayback();
        btnPlay.Click += async (_, _) => await StartPlayback();
        btnStop.Click += (_, _) => StopPlayback();
        btnDownload.Click += async (_, _) => await DownloadCurrentSong();

        trkProgress.MouseDown += (_, _) => _isUserDraggingProgress = true;
        trkProgress.MouseUp += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && _player.IsReady)
            {
                var seconds = (int)(trkProgress.Value * _player.LengthMs / 1000 / 100);
                _player.SeekTo(seconds);
            }
            _isUserDraggingProgress = false;
        };

        timerProgress.Tick += (_, _) =>
        {
            if (!_isUserDraggingProgress && _player.IsReady && _player.LengthMs > 0)
            {
                trkProgress.Value = (int)(_player.PositionMs * 100 / _player.LengthMs);
            }
        };
    }

    private void SetupMenu()
    {
        mainMenu.Items.Clear();

        var fileMenu = new ToolStripMenuItem("文件(&F)");
        var openPlaylistItem = new ToolStripMenuItem("打开播放列表(&O)..."); fileMenu.DropDownItems.Add(openPlaylistItem); openPlaylistItem.ShortcutKeys = Keys.Control | Keys.O; openPlaylistItem.Click += async (_, _) => await ShowPlaylistForm();
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add("退出(&X)", null, (_, _) =>
        {
            StopPlayback();
            _player.Dispose();
            Application.Exit();
        });

        var playMenu = new ToolStripMenuItem("播放(&P)");
        playMenu.DropDownItems.Add("播放/暂停", null, async (_, _) => await StartPlayback());
        playMenu.DropDownItems.Add("停止", null, (_, _) => StopPlayback());
        playMenu.DropDownItems.Add(new ToolStripSeparator());
        playMenu.DropDownItems.Add("下一首", null, async (_, _) => await PlayNext());
        var lyricsItem = new ToolStripMenuItem("显示歌词(&L)"); lyricsItem.ShortcutKeys = Keys.Control | Keys.L; lyricsItem.Click += async (_, _) => await ShowLyrics(); playMenu.DropDownItems.Add(lyricsItem);

        var toolMenu = new ToolStripMenuItem("工具(&T)");
        toolMenu.DropDownItems.Add("下载管理(&M)...", null, (_, _) => ShowDownloadManager());
        toolMenu.DropDownItems.Add("播放列表(&P)...", null, async (_, _) => await ShowPlaylistForm());
        toolMenu.DropDownItems.Add(new ToolStripSeparator());
        toolMenu.DropDownItems.Add("设置(&S)...", null, (_, _) => ShowSettingsForm());

        var helpMenu = new ToolStripMenuItem("帮助(&H)");
        helpMenu.DropDownItems.Add("快捷键(&K)...", null, (_, _) => ShowShortcutsHelp());
        helpMenu.DropDownItems.Add(new ToolStripSeparator());
        helpMenu.DropDownItems.Add("关于(&A)...", null, (_, _) => ShowAboutForm());

        mainMenu.Items.Add(fileMenu);
        mainMenu.Items.Add(playMenu);
        mainMenu.Items.Add(toolMenu);
        mainMenu.Items.Add(helpMenu);
    }

    // ======== 搜索 ========

    private void UpdateCurrentSource()
    {
        var code = cboSource.SelectedItem?.ToString()?.Split(' ').LastOrDefault()?.Trim('(', ')');
        _currentSource = code != null ? _sourceManager.GetSource(code) : null;
        lblStatus.Text = $"当前源: {_currentSource?.Name ?? "未知"}";
    }

    private SongInfo? GetSelectedSong()
    {
        if (lstSongs.SelectedItems.Count == 0) return null;
        var idx = lstSongs.SelectedItems[0].Index;
        return idx >= 0 && idx < _currentSongs.Count ? _currentSongs[idx] : null;
    }

    private async System.Threading.Tasks.Task DoSearch()
    {
        var keyword = txtSearch.Text.Trim();
        if (string.IsNullOrEmpty(keyword) || _currentSource == null) return;

        btnSearch.Enabled = false;
        lstSongs.Items.Clear();
        _currentSongs.Clear();
        lblStatus.Text = "搜索中...";
        SoundEffects.PlaySearch();

        try
        {
            var result = await _currentSource.SearchAsync(keyword, 1, 30);
            if (!result.IsSuccess)
            {
                lblStatus.Text = $"搜索失败: {result.ErrorMessage}";
                return;
            }

            _currentSongs = result.Songs;

            foreach (var song in result.Songs)
            {
                var item = new ListViewItem(song.SongName);
                item.SubItems.Add(song.ArtistName);
                item.SubItems.Add(song.AlbumName ?? "");
                item.SubItems.Add(song.DurationFormatted);
                lstSongs.Items.Add(item);
            }

            lblStatus.Text = $"找到 {result.Songs.Count} 首歌曲 ({_currentSource.Name})";
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"搜索异常: {ex.Message}";
        }
        finally
        {
            btnSearch.Enabled = true;
        }
    }

    // ======== 播放控制 ========

    private async System.Threading.Tasks.Task StartPlayback()
    {
        var song = GetSelectedSong();
        if (song == null)
        {
            lblStatus.Text = "请先搜索并选择一首歌曲";
            return;
        }

        // 如果点击的是同一首歌且正在播放，切换暂停
        if (_currentSong != null && ReferenceEquals(song, _currentSong) && _player.State == PlaybackState.Playing)
        {
            _player.Pause();
            btnPlay.Text = "▶ 播放";
            return;
        }

        // 点击同一首歌且暂停中，继续播放
        if (_currentSong != null && ReferenceEquals(song, _currentSong) && _player.State == PlaybackState.Paused)
        {
            _player.Resume();
            btnPlay.Text = "⏸ 暂停";
            return;
        }

        // 新歌曲，获取播放链接
        lblStatus.Text = $"正在获取链接: {song.SongName}";
        SoundEffects.PlayPlay();

        try
        {
            var source = _sourceManager.GetSource(song.Platform);
            if (source == null)
            {
                lblStatus.Text = $"无法找到平台: {song.Platform}";
                return;
            }

            var url = await source.GetSongUrlAsync(song, _settings.PlaybackQuality);
            if (string.IsNullOrEmpty(url))
            {
                lblStatus.Text = $"无法获取播放链接: {song.SongName}";
                return;
            }

            _currentSong = song;
            var success = await _player.PlayAsync(url, song.SongId);
            if (success)
            {
                btnPlay.Text = "⏸ 暂停";
                lblStatus.Text = $"正在播放: {song.SongName} - {song.ArtistName}";
                this.Text = $"♪ {song.SongName} - {song.ArtistName}";

                // 记录播放历史
                var historyEntry = $"{song.SongName} - {song.ArtistName}";
                _recentPlays.Remove(historyEntry);
                _recentPlays.Insert(0, historyEntry);
                if (_recentPlays.Count > 50) _recentPlays.RemoveRange(50, _recentPlays.Count - 50);

                // 自动获取歌词
                _currentLyric = null;
                var _ = LoadLyricAsync(song);
            }
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"播放失败: {ex.Message}";
            SoundEffects.PlayPlay();
        }
    }

    private void StopPlayback()
    {
        _player.Stop();
        _currentSong = null;
        _currentLyric = null;
        btnPlay.Text = "▶ 播放";
        trkProgress.Value = 0;
        lblStatus.Text = "已停止";
    }

    private async System.Threading.Tasks.Task PlayNext()
    {
        var idx = _currentSong != null ? _currentSongs.IndexOf(_currentSong) : -1;
        if (idx < 0 || idx >= _currentSongs.Count - 1) return;

        lstSongs.Items[idx].Selected = false;
        lstSongs.Items[idx + 1].Selected = true;
        lstSongs.EnsureVisible(idx + 1);
        SoundEffects.PlayNext();
        await StartPlayback();
    }

    private void OnPlayerStateChanged(PlaybackState state)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => OnPlayerStateChanged(state));
            return;
        }

        switch (state)
        {
            case PlaybackState.Playing:
                btnPlay.Text = "⏸ 暂停";
                timerProgress.Start();
                break;
            case PlaybackState.Paused:
                btnPlay.Text = "▶ 播放";
                break;
            case PlaybackState.Stopped:
                btnPlay.Text = "▶ 播放";
                timerProgress.Stop();
                break;
            case PlaybackState.Buffering:
                lblStatus.Text = "缓冲中...";
                break;
        }
    }

    private void OnPlaybackEnded()
    {
        if (InvokeRequired)
        {
            BeginInvoke(OnPlaybackEnded);
            return;
        }
        SoundEffects.PlayNext();
        // 自动下一首
        _ = PlayNext();
    }

    private void OnPlaybackFailed(string error)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => OnPlaybackFailed(error));
            return;
        }
        lblStatus.Text = $"播放失败: {error}";
        btnPlay.Text = "▶ 播放";
    }

    // ======== 歌词 ========

    private async System.Threading.Tasks.Task LoadLyricAsync(SongInfo song)
    {
        try
        {
            var source = _sourceManager.GetSource(song.Platform);
            if (source == null) return;

            var lyric = await source.GetLyricAsync(song.GetIdentifier());
            if (lyric != null)
            {
                _currentLyric = lyric;
                if (_lyricsForm != null && !_lyricsForm.IsDisposed)
                {
                    var text = string.Join("\n", lyric.Lyrics.Select(l => l.Text));
                    if (lyric.HasTranslation && lyric.Translation != null)
                    {
                        var transLines = lyric.Translation.ToDictionary(t => t.TimeMs, t => t.Text);
                        var combined = lyric.Lyrics.Select(l =>
                        {
                            var trans = transLines.TryGetValue(l.TimeMs, out var t) ? $"  [{t}]" : "";
                            return $"{l.Text}{trans}";
                        });
                        text = string.Join("\n", combined);
                    }
                    _lyricsForm.SetLyrics(song.SongName, text);
                }
            }
        }
        catch { }
    }

    private async System.Threading.Tasks.Task ShowLyrics()
    {
        if (_currentSong == null)
        {
            lblStatus.Text = "请先播放一首歌曲";
            return;
        }

        if (_lyricsForm == null || _lyricsForm.IsDisposed)
        {
            _lyricsForm = new LyricsForm();
            _lyricsForm.Show(this);
        }

        _lyricsForm.Activate();

        if (_currentLyric == null)
            await LoadLyricAsync(_currentSong);
    }

    // ======== 下载 ========

    private async System.Threading.Tasks.Task DownloadCurrentSong()
    {
        var song = GetSelectedSong();
        if (song == null)
        {
            lblStatus.Text = "请先选择一首歌曲";
            return;
        }

        SoundEffects.PlayDownload();

        using var dlg = new SaveFileDialog
        {
            Title = "选择保存位置",
            FileName = $"{song.SongName} - {song.ArtistName}.mp3",
            Filter = "音频文件 (*.mp3)|*.mp3|所有文件 (*.*)|*.*",
        };

        if (dlg.ShowDialog() != DialogResult.OK) return;

        try
        {
            var source = _sourceManager.GetSource(song.Platform);
            if (source == null)
            {
                lblStatus.Text = $"无法找到平台: {song.Platform}";
                return;
            }

            var url = await source.GetSongUrlAsync(song, _settings.DownloadQuality);
            if (string.IsNullOrEmpty(url))
            {
                lblStatus.Text = "无法获取下载链接";
                return;
            }

            using var downloadForm = new DownloadForm();
            downloadForm.Show(this);
            await downloadForm.StartDownloadAsync(url, dlg.FileName, song.SongName);
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"下载失败: {ex.Message}";
        }
    }

    private void ShowDownloadManager()
    {
        using var form = new DownloadManagerForm();
        form.ShowDialog(this);
    }

    // ======== 快捷键 ========

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var action = _shortcuts.MatchShortcut(keyData);
        if (action == null && keyData == Keys.Space)
            action = "PlayPause";

        switch (action)
        {
            case "PlayPause":
                _ = TogglePlayPause();
                return true;
            case "Search":
                btnSearch.PerformClick();
                return true;
            case "ShowLyrics":
                _ = ShowLyrics();
                return true;
            case "SeekBack":
                if (_player.IsReady)
                {
                    var newVal = Math.Max(0, (int)(_player.PositionMs / 1000) - 5);
                    _player.SeekTo(newVal);
                }
                return true;
            case "SeekForward":
                if (_player.IsReady)
                {
                    var newVal = Math.Min((int)(_player.LengthMs / 1000), (int)(_player.PositionMs / 1000) + 5);
                    _player.SeekTo(newVal);
                }
                return true;
            case "VolumeUp":
                _volumeControl.Volume = Math.Min(100, _volumeControl.Volume + 5);
                return true;
            case "VolumeDown":
                _volumeControl.Volume = Math.Max(0, _volumeControl.Volume - 5);
                return true;
            case "Download":
                _ = DownloadCurrentSong();
                return true;
            case "OpenFile":
                OpenLocalFile();
                return true;
            case "NextTrack":
                _ = PlayNext();
                return true;
            case "Mute":
                _volumeControl.Volume = _volumeControl.Volume > 0 ? 0 : 80;
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private async System.Threading.Tasks.Task TogglePlayPause()
    {
        if (_currentSong == null)
        {
            var song = GetSelectedSong();
            if (song != null)
                await StartPlayback();
            else
                lblStatus.Text = "请先搜索并选择一首歌曲";
        }
        else if (_player.State == PlaybackState.Playing)
        {
            _player.Pause();
        }
        else if (_player.State == PlaybackState.Paused)
        {
            _player.Resume();
        }
        else
        {
            await StartPlayback();
        }
    }

    private void OpenLocalFile()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "选择本地音频文件",
            Filter = "音频文件 (*.mp3;*.wav;*.flac;*.ogg;*.wma)|*.mp3;*.wav;*.flac;*.ogg;*.wma|所有文件 (*.*)|*.*",
            Multiselect = false,
        };

        if (dlg.ShowDialog() != DialogResult.OK) return;

        var filePath = dlg.FileName;
        var fileName = System.IO.Path.GetFileNameWithoutExtension(filePath);

        // 使用 VLC 直接播放本地文件
        _ = _player.PlayAsync(filePath, fileName.GetHashCode());

        _currentSong = new SongInfo
        {
            SongName = fileName,
            ArtistName = "本地文件",
            Platform = "local",
            PlatformId = filePath,
        };

        lblStatus.Text = $"正在播放: {fileName}";
        this.Text = $"♪ {fileName}";
    }

    // ======== 新功能窗体 ========

    private async System.Threading.Tasks.Task ShowPlaylistForm()
    {
        using var form = new PlaylistForm(_playlistManager, _sourceManager);
        if (form.ShowDialog(this) == DialogResult.OK && form.SelectedSong != null)
        {
            _currentSongs = new List<SongInfo> { form.SelectedSong };
            lstSongs.Items.Clear();
            var item = new ListViewItem(form.SelectedSong.SongName);
            item.SubItems.Add(form.SelectedSong.ArtistName);
            item.SubItems.Add(form.SelectedSong.AlbumName ?? "");
            item.SubItems.Add(form.SelectedSong.DurationFormatted);
            lstSongs.Items.Add(item);
            item.Selected = true;
            await StartPlayback();
        }
    }

    private void ShowSettingsForm()
    {
        using var form = new SettingsForm(_settings, _shortcuts);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _settings.Save();
            lblStatus.Text = "设置已保存";
        }
    }

    private void ShowShortcutsHelp()
    {
        var shortcuts = _shortcuts.GetAllConfigs();
        var lines = shortcuts.Select(s => $"{s.DisplayName}: {FormatKeys(s.CurrentKeys)}");
        var text = string.Join("\n", lines);
        MessageBox.Show(text, "快捷键一览", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowAboutForm()
    {
        using var form = new AboutForm();
        form.ShowDialog(this);
    }

    private static string FormatKeys(Keys keys)
    {
        var parts = new List<string>();
        if ((keys & Keys.Control) == Keys.Control) parts.Add("Ctrl");
        if ((keys & Keys.Alt) == Keys.Alt) parts.Add("Alt");
        if ((keys & Keys.Shift) == Keys.Shift) parts.Add("Shift");

        var key = keys & ~Keys.Control & ~Keys.Alt & ~Keys.Shift;
        parts.Add(key switch
        {
            Keys.Space => "Space",
            Keys.Enter => "Enter",
            Keys.Left => "←",
            Keys.Right => "→",
            Keys.Up => "↑",
            Keys.Down => "↓",
            _ => key.ToString(),
        });

        return string.Join("+", parts);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _player.Dispose();
            _sourceManager.Dispose();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }
}