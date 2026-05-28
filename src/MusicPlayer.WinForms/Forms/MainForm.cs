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
    private bool _isReadingLyrics;
    private int _lastAnnouncedLyricIndex = -1;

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
        _isReadingLyrics = false;

        _player.StateChanged += OnPlayerStateChanged;
        _player.PlaybackEnded += OnPlaybackEnded;
        _player.PlaybackFailed += OnPlaybackFailed;
        _player.Initialize();
        _player.Volume = 100;
        // 引擎初始化后应用音频输出配置（ASIO 驱动名等）
        var psPlayer = (PlayerService)_player;
        psPlayer.ApplyAudioConfig(_settings);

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

        lblRegion.Visible = false;
        cboRegion.Visible = false;

        if (_currentSource != null && _currentSource is ApiProxyService)
        {
            await LoadCapability(_currentSource.Code);
        }

        UpdateLyricsMenuState();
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
        }
    }

    private void ApplyCapability(PlatformCapability cap)
    {
        if (cap.SupportsRegion)
        {
            lblRegion.Visible = true;
            cboRegion.Visible = true;
            if (_currentSource is ApiProxyService proxy)
            {
                proxy.CurrentRegion = cboRegion.SelectedIndex switch { 0 => "cn", 1 => "us", 2 => "jp", _ => "cn" };
            }
        }

        UpdateLyricsMenuState();
    }

    private void UpdateLyricsMenuState()
    {
        // 根据策略判断是否支持歌词—策略的 SupportsLyrics 是权威来源
        bool supportsLyrics = false;
        if (_currentSource is ApiProxyService proxy)
            supportsLyrics = proxy.Strategy.SupportsLyrics;
        else if (_currentSource != null)
            supportsLyrics = true;

        menuPlayLyrics.Enabled = supportsLyrics && GetSelectedOrCurrentSong() != null;
        if (ctxLyrics != null) ctxLyrics.Enabled = supportsLyrics && GetSelectedOrCurrentSong() != null;
        // 朗读歌词是设置开关，始终可用
        menuPlaySpeakLyric.Enabled = supportsLyrics;
        if (ctxSpeakLyric != null) ctxSpeakLyric.Enabled = supportsLyrics;
    }

    private SongInfo? GetSelectedOrCurrentSong()
    {
        return GetSelectedSong() ?? _currentSong;
    }

    private void WireEvents()
    {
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

        lstSongs.DoubleClick += async (_, _) => await StartPlayback();
        lstSongs.Click += (_, e) =>
        {
            if (lstSongs.SelectedIndices.Count > 0 && _currentSong == null)
                SetStatus("双击或按 Enter 播放");
            UpdateLyricsMenuState();
        };
        lstSongs.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                _ = StartPlayback();
            }
        };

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
        menuPlaySpeakLyric.Click += (_, _) => ToggleLyricReading();
        menuPlayLyricOffset.Click += (_, _) => ShowLyricOffsetDialog();
        menuPlayDownload.Click += async (_, _) => await DownloadCurrentSong();
          menuPlayCopyUrl.Click += (_, _) => CopyCurrentUrl();
          ctxCopyUrl.Click += (_, _) => CopyCurrentUrl();

        menuToolsDlManager.Click += (_, _) => ShowDownloadManager();
        menuToolsSettings.Click += (_, _) => ShowSettingsForm();


        menuHelpAbout.Click += (_, _) => ShowAboutForm();

        ctxPlay.Click += async (_, _) => await StartPlayback();
        ctxDownload.Click += async (_, _) => await DownloadCurrentSong();
        ctxLyrics.Click += async (_, _) => await ShowLyrics();
        ctxSpeakLyric.Click += (_, _) => ToggleLyricReading();

        timerProgress.Tick += (_, _) => OnTimerTick();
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
        UpdateLyricsMenuState();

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
                  UpdateLyricsMenuState();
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
            _player.Stop();
            if (_isReadingLyrics)
                ResetLyricReading();
            _currentSong = null;
            _currentLyric = null;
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
                _lastAnnouncedLyricIndex = -1;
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
        _lastAnnouncedLyricIndex = -1;
        timerProgress.Stop();
        if (_isReadingLyrics)
            ResetLyricReading();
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
        _lastAnnouncedLyricIndex = -1;
        if (_isReadingLyrics)
            ResetLyricReading();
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
                    _lyricsForm.SetLyrics(song.SongName, lyric);
                }
            }
        }
        catch { }
    }

    private async System.Threading.Tasks.Task ShowLyrics()
    {
        var song = GetSelectedOrCurrentSong();
        if (song == null) { SetStatus("请先搜索并选择一首歌曲"); return; }

        // Load lyrics on demand for the target song
        if (_currentLyric == null || (_currentSong != null && !ReferenceEquals(song, _currentSong)))
        {
            _currentLyric = null;
            await LoadLyricAsync(song);
        }

        if (_currentLyric == null)
        {
            SetStatus("该歌曲没有歌词");
            return;
        }

        if (_lyricsForm == null || _lyricsForm.IsDisposed)
        {
            _lyricsForm = new LyricsForm();
            _lyricsForm.FormClosed += (_, _) => _lyricsForm = null;
            _lyricsForm.Show(this);
        }
        _lyricsForm.Activate();

        _lyricsForm.SetLyrics(song.SongName, _currentLyric);

    }

    // ======== 歌词朗读（按时间轴自动推进） ========

    private void ToggleLyricReading()
    {
        if (_isReadingLyrics)
        {
            StopLyricReading();
            SetStatus("歌词朗读已关闭");
            return;
        }

        // 开启朗读：立即设置标志，播放时定时器会自动按时间轴推进
        _isReadingLyrics = true;
        _lastAnnouncedLyricIndex = -1;
        menuPlaySpeakLyric.Text = "朗读歌词: 开(&S)"; menuPlaySpeakLyric.Checked = true;
        if (ctxSpeakLyric != null) { ctxSpeakLyric.Text = "朗读歌词: 开(&S)"; ctxSpeakLyric.Checked = true; }
        SetStatus("歌词朗读已开启");

        // 如果正在播放且有歌词，立即重置索引以便下一句开始朗读
        if (_currentLyric != null && _currentSong != null && _player.State == PlaybackState.Playing)
        {
            _lastAnnouncedLyricIndex = -1;
        }
    }



    private void ResetLyricReading()
    {
        // 仅重置朗读索引和静音，不改变开关状态
        _lastAnnouncedLyricIndex = -1;
        _announcer.Silence();
    }

    private void StopLyricReading()
    {
        _isReadingLyrics = false;
        menuPlaySpeakLyric.Text = "朗读歌词: 关(&S)"; menuPlaySpeakLyric.Checked = false;
        if (ctxSpeakLyric != null) { ctxSpeakLyric.Text = "朗读歌词: 关(&S)"; ctxSpeakLyric.Checked = false; }
        _announcer.Silence();
    }

    private void OnTimerTick()
    {
        UpdateMenuState();

        if (_isReadingLyrics && _currentLyric != null && _player.State == PlaybackState.Playing)
        {
            var pos = _player.PositionMs - _lyricOffsetMs;
            var lyrics = _currentLyric.Lyrics;

            // Find the latest lyric line whose timestamp is <= current position
            int currentIndex = -1;
            for (int i = lyrics.Count - 1; i >= 0; i--)
            {
                if (lyrics[i].TimeMs <= pos)
                {
                    currentIndex = i;
                    break;
                }
            }

            // Announce if we found a new lyric line
            if (currentIndex >= 0 && currentIndex > _lastAnnouncedLyricIndex)
            {
                _lastAnnouncedLyricIndex = currentIndex;
                var line = lyrics[currentIndex];
                if (!string.IsNullOrEmpty(line.Text) && !Models.LyricData.IsProductionCredit(line.Text))
                {
                    _announcer.Announce(line.Text);
                }
            }
        }
    }

    private void ShowLyricOffsetDialog()
    {
        using var form = new System.Windows.Forms.Form
        {
            Text = "歌词偏移设置",
            Size = new System.Drawing.Size(350, 200),
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent,
        };
        form.AccessibleName = "歌词偏移设置";

        var lbl = new System.Windows.Forms.Label
        {
            Text = "歌词偏移值（毫秒）：\r\n负数(-)为提前    正数(+)为延后",
            Location = new System.Drawing.Point(15, 15),
            Size = new System.Drawing.Size(300, 40),
            TabStop = false,
        };

        var currentVal = _lyricOffsetMs;
        var txt = new System.Windows.Forms.TextBox
        {
            Text = currentVal.ToString(),
            Location = new System.Drawing.Point(15, 65),
            Size = new System.Drawing.Size(200, 23),
            AccessibleName = "偏移值",
        };

        System.Windows.Forms.Button btnOk = new()
        {
            Text = "确定(&O)",
            Location = new System.Drawing.Point(15, 105),
            Size = new System.Drawing.Size(80, 25),
            AccessibleName = "确定",
        };
        btnOk.Click += (_, _) =>
        {
            if (int.TryParse(txt.Text, out var val))
            {
                val = System.Math.Max(-10000, System.Math.Min(10000, val));
                _lyricOffsetMs = val;
                SetStatus($"歌词偏移: {val}ms");
                form.DialogResult = System.Windows.Forms.DialogResult.OK;
                form.Close();
            }
            else
            {
                System.Windows.Forms.MessageBox.Show("请输入有效的整数（毫秒）", "输入错误",
                    System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Warning);
            }
        };

        System.Windows.Forms.Button btnCancel = new()
        {
            Text = "取消(&C)",
            Location = new System.Drawing.Point(105, 105),
            Size = new System.Drawing.Size(80, 25),
            AccessibleName = "取消",
        };
        btnCancel.Click += (_, _) => form.Close();

        form.AcceptButton = btnOk;
        form.CancelButton = btnCancel;
        form.Controls.Add(lbl);
        form.Controls.Add(txt);
        form.Controls.Add(btnOk);
        form.Controls.Add(btnCancel);

        form.ShowDialog(this);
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
            _settings.Save();
            // 应用音频输出配置（ASIO 驱动等热切换）
            var psPlayer = (PlayerService)_player;
            psPlayer.ApplyAudioConfig(_settings);
        }
    }


    private void ShowAboutForm()
    {
        using var form = new AboutForm();
        form.ShowDialog(this);
    }
}






















