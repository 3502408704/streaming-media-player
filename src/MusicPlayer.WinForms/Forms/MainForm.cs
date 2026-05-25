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
    private readonly NeteaseMusicService _musicService;
    private BindingList<SongInfo> _currentSongs = new();
    private SongInfo? _currentSong;
    private NAudio.Wave.WaveOutEvent? _waveOut;
    private NAudio.Wave.Mp3FileReader? _audioReader;
    private bool _isPlaying;
    private string? _tempFile;
    private LyricsForm? _lyricsForm;
    private LyricData? _currentLyric;

    public MainForm()
    {
        _musicService = new NeteaseMusicService();
        InitializeComponent();
        
        this.Load += (_, _) => txtSearch.Focus();
        
        txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                btnSearch.PerformClick();
            }
        };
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
        // Space — 暂停/继续（全局）
        if (keyData == Keys.Space)
        {
            TogglePlayPause();
            return true;
        }
        // ← — 快退 5 秒
        if (keyData == (Keys.Control | Keys.Left) && _audioReader != null)
        {
            var newVal = Math.Max(0, trackProgressValue - 5);
            SeekTo(newVal);
            return true;
        }
        // → — 快进 5 秒
        if (keyData == (Keys.Control | Keys.Right) && _audioReader != null)
        {
            var newVal = Math.Min(_audioReader.TotalTime.TotalSeconds, trackProgressValue + 5);
            SeekTo((int)newVal);
            return true;
        }
        // ↑ — 音量增大
        if (keyData == (Keys.Control | Keys.Up) && _waveOut != null)
        {
            _waveOut.Volume = Math.Min(1.0f, _waveOut.Volume + 0.1f);
            lblStatus.Text = $"音量: {(int)(_waveOut.Volume * 100)}%";
            return true;
        }
        // ↓ — 音量减小
        if (keyData == (Keys.Control | Keys.Down) && _waveOut != null)
        {
            _waveOut.Volume = Math.Max(0f, _waveOut.Volume - 0.1f);
            lblStatus.Text = $"音量: {(int)(_waveOut.Volume * 100)}%";
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private int trackProgressValue
    {
        get => _audioReader != null ? (int)_audioReader.CurrentTime.TotalSeconds : 0;
    }

    private void TogglePlayPause()
    {
        if (_currentSong == null)
        {
            // 没有当前歌曲但有选中歌曲 → 开始播放
            var song = GetSelectedSong();
            if (song != null)
                StartPlayback();
            else
                lblStatus.Text = "请先搜索并选择一首歌曲";
            return;
        }

        if (_waveOut == null || _audioReader == null)
        {
            // 播放已结束但有当前歌曲记录 → 重新播放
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
        if (string.IsNullOrEmpty(keyword)) return;

        btnSearch.Enabled = false;
        lblStatus.Text = "搜索中...";
        lstSongs.Items.Clear();

        try
        {
            var result = await _musicService.SearchSongs(keyword);
            _currentSongs = new BindingList<SongInfo>(result.Songs);
            PopulateSongList(result.Songs);
            lblStatus.Text = $"找到 {result.TotalCount} 首歌曲";
            
            // 搜索完成后自动聚焦到歌曲列表，选中第一项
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

    // ========== 播放 — Enter / 双击 ==========

    private void LstSongs_DoubleClick(object? sender, EventArgs e)
    {
        if (lstSongs.SelectedItems.Count == 0) return;
        StartPlayback();
    }

    private void LstSongs_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && e.Control)
        {
            // Ctrl+Enter — 查看歌词
            e.SuppressKeyPress = true;
            ShowLyricsForSelected();
            return;
        }
        
        if (e.KeyCode == Keys.Enter)
        {
            // Enter — 播放/重新播放
            e.SuppressKeyPress = true;
            if (lstSongs.SelectedItems.Count > 0)
                StartPlayback();
            return;
        }
        
        if (e.KeyCode == Keys.Apps || (e.KeyCode == Keys.F10 && e.Shift))
        {
            // 上下文菜单键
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
        if (song == null) return;

        // 如果点击的是同一首歌且正在播放/暂停 → 重新播放（从头开始）
        // 如果点击的是不同的歌 → 切换播放
        bool isSameSong = _currentSong != null && _currentSong.SongId == song.SongId;
        
        // 停止当前的播放
        StopPlayback();
        
        _currentSong = song;
        lblStatus.Text = "获取播放地址...";
        
        try
        {
            var url = await _musicService.GetSongUrl(song.SongId, "320k");
            if (string.IsNullOrEmpty(url))
            {
                lblStatus.Text = "获取播放地址失败（可能需要登录 Cookie）";
                return;
            }

            // 获取歌词
            _currentLyric = await _musicService.GetLyric(song.SongId);

            lblStatus.Text = "正在缓冲...";
            
            // 下载到临时文件后播放
            _tempFile = Path.GetTempFileName() + ".mp3";
            using (var client = new HttpClient())
            {
                var data = await client.GetByteArrayAsync(url);
                await File.WriteAllBytesAsync(_tempFile, data);
            }

            PlayFromFile(_tempFile);
            lblStatus.Text = $"正在播放: {song.SongName}";
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"播放失败: {ex.Message}";
        }
    }

    private void PlayFromFile(string filePath)
    {
        try
        {
            _audioReader = new NAudio.Wave.Mp3FileReader(filePath);
            _waveOut = new NAudio.Wave.WaveOutEvent();
            _waveOut.Init(_audioReader);
            _waveOut.PlaybackStopped += (_, _) =>
            {
                Invoke(() => OnPlaybackStopped());
            };

            _waveOut.Play();
            _isPlaying = true;
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"播放失败: {ex.Message}";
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

        if (_tempFile != null && File.Exists(_tempFile))
        {
            try { File.Delete(_tempFile); } catch { }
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
        if (song == null)
        {
            lblStatus.Text = "请先选择要下载的歌曲";
            return;
        }

        lblStatus.Text = $"正在获取下载地址: {song.SongName}...";

        try
        {
            var url = await _musicService.GetSongUrl(song.SongId, "320k");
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
    }

    private void CtxLyrics_Click(object? sender, EventArgs e)
    {
        ShowLyricsForSelected();
    }

    // ========== 歌词 ==========

    private async void ShowLyricsForSelected()
    {
        var song = GetSelectedSong();
        if (song == null)
        {
            lblStatus.Text = "请先选择要查看歌词的歌曲";
            return;
        }

        lblStatus.Text = "正在获取歌词...";

        try
        {
            LyricData? lyric;
            
            // 如果当前播放的歌曲就是选中的歌，用缓存
            if (_currentSong != null && _currentSong.SongId == song.SongId && _currentLyric != null)
                lyric = _currentLyric;
            else
                lyric = await _musicService.GetLyric(song.SongId);

            if (lyric == null || lyric.Lyrics.Count == 0)
            {
                lblStatus.Text = "暂无歌词";
                MessageBox.Show("该歌曲暂无歌词", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // 构建纯文本歌词
            var textLines = lyric.Lyrics.Select(l => l.Text).ToList();
            var text = string.Join("\r\n", textLines);

            // 如果有翻译，附加在后面
            if (lyric.HasTranslation)
            {
                text += "\r\n\r\n—— 翻译 ——\r\n";
                text += string.Join("\r\n", lyric.Translation!.Select(l => l.Text));
            }

            // 创建或更新歌词窗口
            if (_lyricsForm == null || _lyricsForm.IsDisposed)
            {
                _lyricsForm = new LyricsForm();
                // 在主窗口右侧打开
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
    }

    // ========== 窗口关闭 ==========

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        StopPlayback();
        _musicService.Dispose();
        _lyricsForm?.Close();
        base.OnFormClosing(e);
    }
}
