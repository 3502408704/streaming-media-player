using MusicPlayer.WinForms.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using MusicPlayer.WinForms.Abstractions;
using MusicPlayer.WinForms.Controls;
using MusicPlayer.WinForms.Models;
using System.Net.Http;

using System.Text.Json;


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
    private string? _currentPlayUrl;
    private LyricsForm? _lyricsForm;
    private LyricData? _currentLyric;
    private List<string> _recentPlays = new();
    private readonly Controls.LyricAnnouncer _announcer;
    private int _lyricOffsetMs;

    private Dictionary<string, PlatformCapability> _capabilities = new();

    private readonly HttpClient _capHttp = new() { Timeout = TimeSpan.FromSeconds(5) };

    public MainForm()
    {
        _settings = new SettingsService();
        _player = new PlayerService();
        _sourceManager = new MusicSourceManager();
        _shortcuts = new ShortcutManager();
        _playlistManager = new PlaylistManager();

        InitializeComponent();

        _announcer = new Controls.LyricAnnouncer();
        this.Controls.Add(_announcer);
        _lyricOffsetMs = 0;

        _player.StateChanged += OnPlayerStateChanged;
        _player.PlaybackEnded += OnPlaybackEnded;
        _player.PlaybackFailed += OnPlaybackFailed;
        _player.Initialize();
        _player.Volume = 100; // 固定100%

        LoadSources();
        WireEvents();

        this.Load += (_, _) => txtSearch.Focus();
    }

    // ======== 初始化 ========

    private void LoadSources()
    {
        cboSource.Items.Clear();
        foreach (var src in _sourceManager.GetSourceList())
            cboSource.Items.Add($"{src.Value} ({src.Key})");
        if (cboSource.Items.Count > 0)
            cboSource.SelectedIndex = 0;
        UpdateSourceLabel();
    }

    private async void UpdateSourceLabel()
    {
        var code = cboSource.SelectedItem?.ToString()?.Split(' ').LastOrDefault()?.Trim('(', ')');
        _currentSource = code != null ? _sourceManager.GetSource(code) : null;

        // 重置地区控件
        lblRegion.Visible = false;
        cboRegion.Visible = false;

        if (_currentSource != null && _currentSource is ApiProxyService)
        {
            await LoadCapability(_currentSource.Code);
        }
    }

    private async Task LoadCapability(string code)
    {
        if (_capabilities.TryGetValue(code, out var cap))
        {
            ApplyCapability(cap);
            return;
        }

        try
        {
            var json = await _capHttp.GetStringAsync("http://localhost:8910/api/music/platforms");
            var list = System.Text.Json.JsonSerializer.Deserialize<PlatformListResponse>(json);
            if (list?.Data != null)
            {
                foreach (var p in list.Data)
                    _capabilities[p.Code] = p;

                if (_capabilities.TryGetValue(code, out var newCap))
                    ApplyCapability(newCap);
            }
        }
        catch
        {
            // 服务端未启动时静默fallback
        }
    }

    private void ApplyCapability(PlatformCapability cap)
    {
        // 地区切换
        if (cap.SupportsRegion)
        {
            lblRegion.Visible = true;
            cboRegion.Visible = true;
            if (_currentSource is ApiProxyService proxy)
            {
                proxy.CurrentRegion = cboRegion.SelectedIndex switch { 0 => "cn", 1 => "us", 2 => "jp", _ => "cn" };
            }
        }

        // 歌词菜单
        var hasLyric = cap.SupportsLyric;
        menuPlayLyrics.Enabled = hasLyric && _currentSong != null;
        if (ctxLyrics != null) ctxLyrics.Enabled = hasLyric && _currentSong != null;
    }

    private void WireEvents()
    {
        // 搜索
        txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; btnSearch.PerformClick(); }
        };
        btnSearch.Click += async (_, _) => await DoSearch();
        cboSource.SelectedIndexChanged += (_, _) => UpdateSourceLabel();
        cboRegion.SelectedIndexChanged += (_, _) =>
        {
            if (_currentSource is ApiProxyService proxy)
            {
                proxy.CurrentRegion = cboRegion.SelectedIndex switch { 0 => "cn", 1 => "us", 2 => "jp", _ => "cn" };
            }
        };

        // 列表交互
        lstSongs.DoubleClick += async (_, _) => await StartPlayback();
        lstSongs.Click += (_, e) =>
        {
            if (lstSongs.SelectedIndices.Count > 0 && _currentSong == null)
                SetStatus("双击或按 Enter 播放");
        };
        lstSongs.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                _ = StartPlayback();
            }
            else if (e.KeyCode == Keys.Space)
            {
                e.SuppressKeyPress = true;
                _ = TogglePlayPause();
            }
        };

        // 菜单事件
        menuFileOpenFile.Click += (_, _) => OpenLocalFile();
        menuFilePlaylist.Click += async (_, _) => await ShowPlaylistForm();
        menuFileExit.Click += (_, _) =>
        {
            StopPlayback();
            _player.Dispose();
            Application.Exit();
        };

        menuPlayPlayPause.Click += async (_, _) => await TogglePlayPause();
        menuPlayStop.Click += (_, _) => StopPlayback();
        menuPlayNext.Click += async (_, _) => await PlayNext();
        menuPlayPrev.Click += async (_, _) => await PlayPrev();
        menuPlayLyrics.Click += async (_, _) => await ShowLyrics();
        menuPlayDownload.Click += async (_, _) => await DownloadCurrentSong();
          menuPlayCopyUrl.Click += (_, _) => CopyCurrentUrl();
          ctxCopyUrl.Click += (_, _) => CopyCurrentUrl();

        menuToolsDlManager.Click += (_, _) => ShowDownloadManager();
        menuToolsSettings.Click += (_, _) => ShowSettingsForm();


        menuHelpAbout.Click += (_, _) => ShowAboutForm();

        // 右键菜单
        ctxPlay.Click += async (_, _) => await StartPlayback();
        ctxDownload.Click += async (_, _) => await DownloadCurrentSong();
        ctxLyrics.Click += async (_, _) => await ShowLyrics();

        // 进度定时器
        timerProgress.Tick += (_, _) => UpdateMenuState();
        // 全局快捷键
        this.KeyDown += (_, e) =>
        {
            if (e.Control)
            {
                switch (e.KeyCode)
                {
                    case Keys.Left:
                        if (_player.IsReady) _player.SeekTo(System.Math.Max(0, (int)(_player.PositionMs / 1000) - 5));
                        e.SuppressKeyPress = true;
                        break;
                    case Keys.Right:
                        if (_player.IsReady) _player.SeekTo(System.Math.Min((int)(_player.LengthMs / 1000), (int)(_player.PositionMs / 1000) + 5));
                        e.SuppressKeyPress = true;
                        break;
                    case Keys.Up:
                        _player.Volume = System.Math.Min(100, _player.Volume + 5);
                        SetStatus($"音量: {_player.Volume}%");
                        e.SuppressKeyPress = true;
                        break;
                    case Keys.Down:
                        _player.Volume = System.Math.Max(0, _player.Volume - 5);
                        SetStatus($"音量: {_player.Volume}%");
                        e.SuppressKeyPress = true;
                        break;
                }
            }
            else if (e.Alt && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                _ = ShowLyrics();
            }
            else if (e.KeyCode == Keys.Space)
            {
                e.SuppressKeyPress = true;
                _ = TogglePlayPause();
            }
        };
            }

    // ======== 菜单状态同步 ========

    private void UpdateMenuState()
    {
        var state = _player.State;
        menuPlayPlayPause.Text = state == PlaybackState.Playing ? "暂停(&P)" : "播放(&P)";
        menuPlayStop.Enabled = state != PlaybackState.Stopped;
        menuPlayNext.Enabled = _currentSong != null;
        menuPlayPrev.Enabled = _currentSong != null;

        // 更新标题
        if (state == PlaybackState.Playing && _currentSong != null)
            this.Text = $"♪ {_currentSong.SongName} - {_currentSong.ArtistName}";
        else if (state == PlaybackState.Stopped)
            this.Text = "音乐播放器";
    }

    private void SetStatus(string text) => sbpStatus.Text = text;

    // ======== 搜索 ========

    private SongInfo? GetSelectedSong()
    {
        if (lstSongs.SelectedIndices.Count == 0) return null;
        var idx = lstSongs.SelectedIndices[0];
        return idx >= 0 && idx < _currentSongs.Count ? _currentSongs[idx] : null;
    }

    private async System.Threading.Tasks.Task DoSearch()
    {
        var keyword = txtSearch.Text.Trim();
        if (string.IsNullOrEmpty(keyword) || _currentSource == null) return;

        btnSearch.Enabled = false;
        lstSongs.BeginUpdate();
        lstSongs.Items.Clear();
        lstSongs.EndUpdate();
        _currentSongs.Clear();
        SetStatus("搜索中...");
        SoundEffects.PlaySearch();

        try
        {
            var result = await _currentSource.SearchAsync(keyword, 1, 30);
            if (!result.IsSuccess)
            {
                SetStatus($"搜索失败: {result.ErrorMessage}");
                return;
            }

            _currentSongs = result.Songs;
            lstSongs.BeginUpdate();
            foreach (var song in result.Songs)
            {
                var item = new ListViewItem(song.SongName);
                item.SubItems.Add(song.ArtistName);
                item.SubItems.Add(song.AlbumName ?? "");
                item.SubItems.Add(song.DurationFormatted);
                lstSongs.Items.Add(item);
            }
            lstSongs.EndUpdate();

            SetStatus($"找到 {result.Songs.Count} 首歌曲 ({_currentSource.Name})");
              if (result.Songs.Count > 0)
              {
                  lstSongs.Items[0].Selected = true;
                  lstSongs.Focus();
              }
        }
        catch (Exception ex)
        {
            SetStatus($"搜索异常: {ex.Message}");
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
            SetStatus("请先搜索并选择一首歌曲");
            return;
        }

        if (_currentSong != null && ReferenceEquals(song, _currentSong))
        {
            if (_player.State == PlaybackState.Playing)
            {
                _player.Pause();
                return;
            }
            if (_player.State == PlaybackState.Paused)
            {
                _player.Resume();
                return;
            }
        }

        SetStatus($"正在获取链接: {song.SongName}");
        SoundEffects.PlayPlay();

        try
        {
            var source = _sourceManager.GetSource(song.Platform);
            if (source == null) { SetStatus($"无法找到平台: {song.Platform}"); return; }

            var url = await source.GetSongUrlAsync(song, _settings.PlaybackQuality);
            if (string.IsNullOrEmpty(url)) { SetStatus($"无法获取播放链接: {song.SongName}"); return; }

            _currentSong = song;
            _currentPlayUrl = url;
              var success = await _player.PlayAsync(url, song.SongId);
            if (success)
            {
                SetStatus($"正在播放: {song.SongName} - {song.ArtistName}");
                timerProgress.Start();

                var historyEntry = $"{song.SongName} - {song.ArtistName}";
                _recentPlays.Remove(historyEntry);
                _recentPlays.Insert(0, historyEntry);
                if (_recentPlays.Count > 50) _recentPlays.RemoveRange(50, _recentPlays.Count - 50);

                _currentLyric = null;
                _ = LoadLyricAsync(song);
            }
        }
        catch (Exception ex)
        {
            SetStatus($"播放失败: {ex.Message}");
        }
    }

    private void StopPlayback()
    {
        _player.Stop();
        _currentSong = null;
        _currentLyric = null;
        timerProgress.Stop();
        SetStatus("已停止");
        this.Text = "音乐播放器";
    }

    private async System.Threading.Tasks.Task TogglePlayPause()
    {
        if (_currentSong == null)
        {
            var song = GetSelectedSong();
            if (song != null)
                await StartPlayback();
            else
                SetStatus("请先搜索并选择一首歌曲");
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

    private async System.Threading.Tasks.Task PlayNext()
    {
        var idx = _currentSong != null ? _currentSongs.IndexOf(_currentSong) : -1;
        if (idx < 0 || idx >= _currentSongs.Count - 1) return;

        lstSongs.SelectedIndices.Clear();
        lstSongs.SelectedIndices.Add(idx + 1);
        lstSongs.EnsureVisible(idx + 1);
        SoundEffects.PlayNext();
        await StartPlayback();
    }

    private async System.Threading.Tasks.Task PlayPrev()
    {
        var idx = _currentSong != null ? _currentSongs.IndexOf(_currentSong) : -1;
        if (idx <= 0 || idx >= _currentSongs.Count) return;

        lstSongs.SelectedIndices.Clear();
        lstSongs.SelectedIndices.Add(idx - 1);
        lstSongs.EnsureVisible(idx - 1);
        SoundEffects.PlayPrev();
        await StartPlayback();
    }

    private void OnPlayerStateChanged(PlaybackState state)
    {
        if (InvokeRequired) { BeginInvoke(() => OnPlayerStateChanged(state)); return; }
        UpdateMenuState();

        if (state == PlaybackState.Buffering)
            SetStatus("缓冲中...");
    }

    private void OnPlaybackEnded()
    {
        if (InvokeRequired) { BeginInvoke(OnPlaybackEnded); return; }
        timerProgress.Stop();
        SoundEffects.PlayNext();
        _ = PlayNext();
    }

    private void OnPlaybackFailed(string error)
    {
        if (InvokeRequired) { BeginInvoke(() => OnPlaybackFailed(error)); return; }
        SetStatus($"播放失败: {error}");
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
                        text = string.Join("\n", lyric.Lyrics.Select(l =>
                        {
                            var trans = transLines.TryGetValue(l.TimeMs, out var t) ? $"  [{t}]" : "";
                            return $"{l.Text}{trans}";
                        }));
                    }
                    _lyricsForm.SetLyrics(song.SongName, text);
                }
            }
        }
        catch { }
    }

    private async System.Threading.Tasks.Task ShowLyrics()
    {
        if (_currentSong == null) { SetStatus("请先播放一首歌曲"); return; }

        if (_lyricsForm == null || _lyricsForm.IsDisposed)
        {
            _lyricsForm = new LyricsForm();
            _lyricsForm.OnSpeakRequested += () => AnnounceLyric();
            _lyricsForm.OnOffsetChanged += (offset) => SetLyricOffset(offset);
            _lyricsForm.FormClosed += (_, _) => _lyricsForm = null;
            _lyricsForm.Show(this);
        }
        _lyricsForm.Activate();

        if (_currentLyric == null)
            await LoadLyricAsync(_currentSong);

        if (_lyricsForm != null && !_lyricsForm.IsDisposed)
            _lyricsForm.SetOffset(_lyricOffsetMs);
    }

    // ======== 歌词朗读 ========

    private void AnnounceLyric()
    {
        if (_currentLyric == null || _currentLyric.Lyrics.Count == 0) return;
        var pos = _player.PositionMs + _lyricOffsetMs;
        Models.LyricLine? current = null;
        foreach (var line in _currentLyric.Lyrics)
        {
            if (line.TimeMs <= pos) current = line;
            else break;
        }
        if (current != null && !string.IsNullOrEmpty(current.Text))
            _announcer.Announce(current.Text);
    }

    private void SetLyricOffset(int offsetMs)
    {
        _lyricOffsetMs = offsetMs;
        SetStatus($"歌词偏移: {offsetMs}ms");
    }

    // ======== 下载 ========

    private async System.Threading.Tasks.Task DownloadCurrentSong()
    {
        var song = GetSelectedSong();
        if (song == null) { SetStatus("请先选择一首歌曲"); return; }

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
            if (source == null) { SetStatus($"无法找到平台: {song.Platform}"); return; }

            var url = await source.GetSongUrlAsync(song, _settings.DownloadQuality);
            if (string.IsNullOrEmpty(url)) { SetStatus("无法获取下载链接"); return; }

            using var downloadForm = new DownloadForm();
            downloadForm.Show(this);
            await downloadForm.StartDownloadAsync(url, dlg.FileName, song.SongName);
        }
        catch (Exception ex)
        {
            SetStatus($"下载失败: {ex.Message}");
        }
    }

    private void ShowDownloadManager()
    {
        using var form = new DownloadManagerForm();
        form.ShowDialog(this);
    }

        // ======== 复制播放地址 ========

      private void CopyCurrentUrl()
      {
          if (string.IsNullOrEmpty(_currentPlayUrl))
          {
              SetStatus("没有正在播放的歌曲");
              return;
          }
          try
          {
              System.Windows.Forms.Clipboard.SetText(_currentPlayUrl);
              SetStatus("播放地址已复制到剪贴板");
          }
          catch (Exception ex)
          {
              SetStatus("复制失败: " + ex.Message);
          }
      }

    // ======== 本地文件 ========
  
      private void OpenLocalFile()
      {
          using var dlg = new OpenFileDialog
        {
            Title = "选择本地音频文件",
            Filter = "音频文件 (*.mp3;*.wav;*.flac;*.ogg)|*.mp3;*.wav;*.flac;*.ogg|所有文件 (*.*)|*.*",
            Multiselect = false,
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        var filePath = dlg.FileName;
        var fileName = System.IO.Path.GetFileNameWithoutExtension(filePath);

        _ = _player.PlayAsync(filePath, fileName.GetHashCode());
        _currentSong = new SongInfo
        {
            SongName = fileName,
            ArtistName = "本地文件",
            Platform = "local",
            PlatformId = filePath,
        };
        SetStatus($"正在播放: {fileName}");
        this.Text = $"♪ {fileName}";
    }

    // ======== 对话框 ========

    private async System.Threading.Tasks.Task ShowPlaylistForm()
    {
        using var form = new PlaylistForm(_playlistManager, _sourceManager);
        if (form.ShowDialog(this) == DialogResult.OK && form.SelectedSong != null)
        {
            _currentSongs = new List<SongInfo> { form.SelectedSong };
            lstSongs.BeginUpdate();
            lstSongs.Items.Clear();
            var item = new ListViewItem(form.SelectedSong.SongName);
            item.SubItems.Add(form.SelectedSong.ArtistName);
            item.SubItems.Add(form.SelectedSong.AlbumName ?? "");
            item.SubItems.Add(form.SelectedSong.DurationFormatted);
            lstSongs.Items.Add(item);
            lstSongs.EndUpdate();
            lstSongs.SelectedIndices.Clear();
            lstSongs.SelectedIndices.Add(0);
            await StartPlayback();
        }
    }

    private void ShowSettingsForm()
    {
        using var form = new SettingsForm(_settings, _shortcuts);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _settings.Save();
            SetStatus("设置已保存");
        }
    }


    private void ShowAboutForm()
    {
        using var form = new AboutForm();
        form.ShowDialog(this);
    }
}




