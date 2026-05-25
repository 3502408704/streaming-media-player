using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Windows.Forms;
using MusicPlayer.WinForms.Models;
using MusicPlayer.WinForms.Services;

namespace MusicPlayer.WinForms.Forms;

public partial class MainForm : Form
{
    private readonly MusicSourceManager _sourceManager;
    private IMusicSource? _currentSource;
    private BindingList<SongInfo> _currentSongs = new();
    private SongInfo? _currentSong;
    private NAudio.Wave.WaveOutEvent? _waveOut;
    private NAudio.Wave.Mp3FileReader? _audioReader;
    private bool _isPlaying;
    private int _playVersion;
    private string? _tempFile;
    private LyricsForm? _lyricsForm;
    private LyricData? _currentLyric;
    private string? _actualPlaySource; // 实际播放的源


    public MainForm()
    {
        _sourceManager = new MusicSourceManager();
        InitializeComponent();
        
        // 填充数据源下拉框
        cboSource.Items.Clear();
        foreach (var src in _sourceManager.GetSourceList())
            cboSource.Items.Add($"{src.Value} ({src.Key})");
        cboSource.SelectedIndex = 0;
        UpdateCurrentSource();
        
        this.Load += (_, _) => txtSearch.Focus();
        
        txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            if (lstSongs.SelectedItems.Count > 0)
            {
                var song = GetSelectedSong();
                if (song == null) return;

                // 同一首歌已加载 → 从头重播
                if (_currentSong != null && _currentSong.SongId == song.SongId && _audioReader != null)
                {
                    _audioReader.CurrentTime = TimeSpan.Zero;
                    if (!_isPlaying)
                    {
                        _waveOut?.Play();
                        _isPlaying = true;
                    }
                    lblStatus.Text = $"重新播放: {_currentSong.SongName}";
                    return;
                }

                // 不同歌曲 → 正常启动播放
                StartPlayback();
            }
            return;
        }
        };

        cboSource.SelectedIndexChanged += (_, _) => UpdateCurrentSource();
    }

    private void UpdateCurrentSource()
    {
        var code = cboSource.SelectedItem?.ToString()?.Split(' ').LastOrDefault()?.Trim('(', ')');
        _currentSource = code != null ? _sourceManager.GetSource(code) : null;
        lblStatus.Text = $"当前源: {_currentSource?.Name ?? "未知"}";
    }

    // ========== 菜单 ==========

    private void MenuFileExit_Click(object? sender, EventArgs e)
    {
        StopPlayback();
        Application.Exit();
    }

    private void MenuHelpAbout_Click(object? sender, EventArgs e)
    {
        MessageBox.Show(
            "音乐播放器 v1.0\n基于 WinForms 原生框架构建\n支持多平台音乐搜索、播放、下载\n\n快捷键:\nEnter 播放/重新播放\nCtrl+Enter 查看歌词\nSpace 暂停/继续\nCtrl+← → 快退/快进 5秒\nCtrl+↑ ↓ 音量加减",
            "关于",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    // ========== 全局键盘快捷键 ==========

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Space)
        {
            TogglePlayPause();
            return true;
        }
        if (keyData == (Keys.Control | Keys.Left) && _audioReader != null)
        {
            var newVal = Math.Max(0, (int)_audioReader.CurrentTime.TotalSeconds - 5);
            SeekTo(newVal);
            return true;
        }
        if (keyData == (Keys.Control | Keys.Right) && _audioReader != null)
        {
            var newVal = Math.Min((int)_audioReader.TotalTime.TotalSeconds, (int)_audioReader.CurrentTime.TotalSeconds + 5);
            SeekTo(newVal);
            return true;
        }
        if (keyData == (Keys.Control | Keys.Up) && _waveOut != null)
        {
            _waveOut.Volume = Math.Min(1.0f, _waveOut.Volume + 0.1f);
            lblStatus.Text = $"音量: {(int)(_waveOut.Volume * 100)}%";
            return true;
        }
        if (keyData == (Keys.Control | Keys.Down) && _waveOut != null)
        {
            _waveOut.Volume = Math.Max(0f, _waveOut.Volume - 0.1f);
            lblStatus.Text = $"音量: {(int)(_waveOut.Volume * 100)}%";
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void TogglePlayPause()
    {
        if (_currentSong == null)
        {
            var song = GetSelectedSong();
            if (song != null)
                StartPlayback();
            else
                lblStatus.Text = "请先搜索并选择一首歌曲";
            return;
        }

        if (_waveOut == null || _audioReader == null)
        {
            StartPlayback();
            return;
        }

        if (_isPlaying)
        {
            _waveOut.Pause();
            _isPlaying = false;
            lblStatus.Text = $"已暂停: {_currentSong.SongName}";
        }
        else
        {
            _waveOut.Play();
            _isPlaying = true;
            lblStatus.Text = $"正在播放: {_currentSong.SongName}";
        }
    }

    // ========== 搜索 ==========

    private async void BtnSearch_Click(object? sender, EventArgs e)
    {
        var keyword = txtSearch.Text.Trim();
        if (string.IsNullOrEmpty(keyword) || _currentSource == null) return;

        btnSearch.Enabled = false;
        lblStatus.Text = "搜索中...";
        lstSongs.Items.Clear();

        try
        {
            var result = await _currentSource.SearchAsync(keyword, 1, 30);
            _currentSongs = new BindingList<SongInfo>(result.Songs);
            PopulateSongList(result.Songs);
            lblStatus.Text = $"[{_currentSource.Name}] 找到 {result.TotalCount} 首歌曲";
            
            if (lstSongs.Items.Count > 0)
            {
                lstSongs.Items[0].Selected = true;
                lstSongs.Select();
                lstSongs.Focus();
            }
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"搜索失败: {ex.Message}";
            MessageBox.Show($"搜索出错: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnSearch.Enabled = true;
            }
    }

    private void PopulateSongList(System.Collections.Generic.List<SongInfo> songs)
    {
        lstSongs.BeginUpdate();
        lstSongs.Items.Clear();
        
        for (int i = 0; i < songs.Count; i++)
        {
            var song = songs[i];
            var item = new ListViewItem((i + 1).ToString());
            item.SubItems.Add(song.SongName);
            item.SubItems.Add(song.ArtistName);
            item.SubItems.Add(song.AlbumName ?? "");
            item.SubItems.Add(song.DurationFormatted);
            item.Tag = song;
            lstSongs.Items.Add(item);
        }
        
        lstSongs.EndUpdate();
    }

    // ========== 播放 ==========

    private void LstSongs_DoubleClick(object? sender, EventArgs e)
    {
        if (lstSongs.SelectedItems.Count == 0) return;
        StartPlayback();
    }

    private void LstSongs_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && e.Control)
        {
            e.SuppressKeyPress = true;
            ShowLyricsForSelected();
            return;
        }
        
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            if (lstSongs.SelectedItems.Count > 0)
            {
                var song = GetSelectedSong();
                if (song == null) return;

                // 同一首歌已加载 → 从头重播
                if (_currentSong != null && _currentSong.SongId == song.SongId && _audioReader != null)
                {
                    _audioReader.CurrentTime = TimeSpan.Zero;
                    if (!_isPlaying)
                    {
                        _waveOut?.Play();
                        _isPlaying = true;
                    }
                    lblStatus.Text = $"重新播放: {_currentSong.SongName}";
                    return;
                }

                // 不同歌曲 → 正常启动播放
                StartPlayback();
            }
            return;
        }
        
        if (e.KeyCode == Keys.Apps || (e.KeyCode == Keys.F10 && e.Shift))
        {
            if (lstSongs.SelectedItems.Count > 0)
            {
                var bounds = lstSongs.SelectedItems[0].Bounds;
                songContextMenu.Show(lstSongs, new System.Drawing.Point(bounds.Left, bounds.Bottom));
            }
        }
    }

    private SongInfo? GetSelectedSong()
    {
        if (lstSongs.SelectedItems.Count == 0) return null;
        return lstSongs.SelectedItems[0].Tag as SongInfo;
    }

    private async void StartPlayback()
    {
        var song = GetSelectedSong();
        if (song == null || _currentSource == null) return;

        // 每次 Enter 都停止旧播放、重新开始
        var thisVersion = ++_playVersion;


        StopPlayback();
        _currentSong = song;
        _actualPlaySource = _currentSource.Code;

        lblStatus.Text = "获取播放地址...";

        // 先尝试当前源
        var url = await TryGetUrlFromSource(_currentSource, song.SongId);
        var source = _currentSource;

        // 如果当前源失败，遍历其他源
        if (string.IsNullOrEmpty(url))
        {
            lblStatus.Text = "当前源无可用链接，正在尝试其他源...";
            
            foreach (var otherSource in _sourceManager.GetAllSources())
            {
                if (otherSource.Code == _currentSource.Code) continue;
                
                try
                {
                    var searchResult = await otherSource.SearchAsync(song.SongName + " " + song.ArtistName, 1, 5);
                    // 精确匹配
                    var match = searchResult.Songs.FirstOrDefault(s =>
                        string.Equals(s.SongName.Trim(), song.SongName.Trim(), StringComparison.OrdinalIgnoreCase) &&
                        (string.IsNullOrEmpty(song.ArtistName) ||
                         string.Equals(s.ArtistName.Trim(), song.ArtistName.Trim(), StringComparison.OrdinalIgnoreCase)));

                    if (match == null)
                    {
                        match = searchResult.Songs.FirstOrDefault(s =>
                            s.SongName.Trim().Contains(song.SongName.Trim(), StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(s.ArtistName.Trim(), song.ArtistName.Trim(), StringComparison.OrdinalIgnoreCase));
                    }

                    if (match != null)
                    {
                        url = await TryGetUrlFromSource(otherSource, match.SongId);
                        if (!string.IsNullOrEmpty(url))
                        {
                            source = otherSource;
                            _actualPlaySource = otherSource.Code;
                            break;
                        }
                    }
                }
                catch
                {
                    continue;
                }
            }
        }

        if (string.IsNullOrEmpty(url))
        {
            lblStatus.Text = "所有源均无可用播放链接（该歌曲可能需要 VIP）";
            return;
            System.Media.SystemSounds.Exclamation.Play();
        }

        // 并行获取歌词（不阻塞播放）
        var lyricTask = source.GetLyricAsync(song.SongId);
        if (source.Code != _currentSource.Code)
        {
            var mainLyricTask = _currentSource.GetLyricAsync(song.SongId);
            _currentLyric = lyricTask.IsCompleted ? lyricTask.Result : mainLyricTask.Result;
        }
        else
        {
            _currentLyric = await lyricTask;
        }

        lblStatus.Text = "正在缓冲...";
        
        try
        {
            // 流式播放：直接从 URL 播放，不下载完整文件
        // 如果已经被更新的 Enter 取代，放弃这次播放
        if (thisVersion != _playVersion) return;

            _tempFile = System.IO.Path.GetTempFileName() + ".mp3";
            using (var client = new System.Net.Http.HttpClient())
            {
                var data = await client.GetByteArrayAsync(url);
                await System.IO.File.WriteAllBytesAsync(_tempFile, data);
            }

            _audioReader = new NAudio.Wave.Mp3FileReader(_tempFile);
            _waveOut = new NAudio.Wave.WaveOutEvent();
            _waveOut.Init(_audioReader);
            _waveOut.PlaybackStopped += (_, _) =>
            {
                Invoke(() => OnPlaybackStopped());
            };

            _waveOut.Play();
            _isPlaying = true;
            
            var sourceName = _sourceManager.GetSource(_actualPlaySource ?? "")?.Name ?? "";
            lblStatus.Text = $"正在播放: {song.SongName} ({sourceName})";
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"播放失败: {ex.Message}";
            }
            finally
            {
                btnSearch.Enabled = true;
            }
    }

    private async Task<string?> TryGetUrlFromSource(IMusicSource source, long songId)
    {
        try
        {
            return await source.GetSongUrlAsync(songId, "320k");
        }
        catch
        {
            return null;
        }
    }


    private void StopPlayback()
    {
        _waveOut?.Stop();
        _waveOut?.Dispose();
        _waveOut = null;
        
        _audioReader?.Dispose();
        _audioReader = null;
        _isPlaying = false;

        if (_tempFile != null && System.IO.File.Exists(_tempFile))
        {
            try { System.IO.File.Delete(_tempFile); } catch { }
            _tempFile = null;
        }
    }

    private void OnPlaybackStopped()
    {
        if (InvokeRequired)
        {
            Invoke(() => OnPlaybackStopped());
            return;
        }
        StopPlayback();
        if (_currentSong != null)
            lblStatus.Text = $"播放结束: {_currentSong.SongName}";
    }

    private void SeekTo(int seconds)
    {
        if (_audioReader == null) return;
        _audioReader.CurrentTime = TimeSpan.FromSeconds(seconds);
        lblStatus.Text = $"定位到 {TimeSpan.FromSeconds(seconds):mm\\:ss}";
    }

    // ========== 右键菜单 ==========

    private void CtxPlay_Click(object? sender, EventArgs e)
    {
        if (lstSongs.SelectedItems.Count == 0) return;
        StartPlayback();
    }

    private async void CtxDownload_Click(object? sender, EventArgs e)
    {
        var song = GetSelectedSong();
        if (song == null || _currentSource == null)
        {
            lblStatus.Text = "请先选择要下载的歌曲";
            return;
        }

        lblStatus.Text = $"正在获取下载地址: {song.SongName}...";

        try
        {
            var url = await _currentSource.GetSongUrlAsync(song.SongId, "320k");
            if (string.IsNullOrEmpty(url))
            {
                lblStatus.Text = "获取下载地址失败";
                return;
            }

            var saveDialog = new SaveFileDialog();
            saveDialog.FileName = $"{song.SongName} - {song.ArtistName}.mp3";
            saveDialog.Filter = "MP3 文件 (*.mp3)|*.mp3";
            saveDialog.DefaultExt = "mp3";

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                lblStatus.Text = "正在下载...";
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromMinutes(5);
                var data = await client.GetByteArrayAsync(url);
                await File.WriteAllBytesAsync(saveDialog.FileName, data);
                lblStatus.Text = $"下载完成: {song.SongName}";
                MessageBox.Show($"歌曲已保存到:\n{saveDialog.FileName}", "下载完成",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                lblStatus.Text = "已取消下载";
            }
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"下载失败: {ex.Message}";
            MessageBox.Show($"下载出错: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnSearch.Enabled = true;
            }
    }

    private void CtxLyrics_Click(object? sender, EventArgs e)
    {
        ShowLyricsForSelected();
    }

    // ========== 歌词 ==========

    private async void ShowLyricsForSelected()
    {
        var song = GetSelectedSong();
        if (song == null || _currentSource == null)
        {
            lblStatus.Text = "请先选择要查看歌词的歌曲";
            return;
        }

        lblStatus.Text = "正在获取歌词...";

        try
        {
            LyricData? lyric;
            
            if (_currentSong != null && _currentSong.SongId == song.SongId && _currentLyric != null)
                lyric = _currentLyric;
            else
                lyric = await _currentSource.GetLyricAsync(song.SongId);

            if (lyric == null || lyric.Lyrics.Count == 0)
            {
                lblStatus.Text = "暂无歌词";
                MessageBox.Show("该歌曲暂无歌词", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var textLines = lyric.Lyrics.Select(l => l.Text).ToList();
            var text = string.Join("\r\n", textLines);

            if (lyric.HasTranslation)
            {
                text += "\r\n\r\n—— 翻译 ——\r\n";
                text += string.Join("\r\n", lyric.Translation!.Select(l => l.Text));
            }

            if (_lyricsForm == null || _lyricsForm.IsDisposed)
            {
                _lyricsForm = new LyricsForm();
                _lyricsForm.Location = new System.Drawing.Point(
                    this.Right + 5,
                    this.Top);
                _lyricsForm.Show(this);
            }
            else
            {
                _lyricsForm.BringToFront();
            }

            _lyricsForm.SetLyrics(song.SongName, text);
            lblStatus.Text = $"歌词: {song.SongName}";
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"获取歌词失败: {ex.Message}";
            }
            finally
            {
                btnSearch.Enabled = true;
            }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        StopPlayback();
        _sourceManager.Dispose();
        _lyricsForm?.Close();
        base.OnFormClosing(e);
    }
}
