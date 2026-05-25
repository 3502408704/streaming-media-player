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

    private void MenuFileExit_Click(object? sender, EventArgs e)
    {
        StopPlayback();
        Application.Exit();
    }

    private void MenuHelpAbout_Click(object? sender, EventArgs e)
    {
        MessageBox.Show(
            "音乐播放器 v1.0\n基于 WinForms 原生框架构建\n支持网易云音乐搜索、播放、下载",
            "关于",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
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
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"搜索失败: {ex.Message}";
            MessageBox.Show($"搜索出错: {ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnSearch.Enabled = true;
            txtSearch.Focus();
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
        if (e.KeyCode == Keys.Enter && lstSongs.SelectedItems.Count > 0)
        {
            e.Handled = true;
            StartPlayback();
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

        _currentSong = song;
        lblSongInfo.Text = $"{song.SongName} - {song.ArtistName}";

        StopPlayback();
        
        lblStatus.Text = "获取播放地址...";
        
        try
        {
            var url = await _musicService.GetSongUrl(song.SongId, "320k");
            if (string.IsNullOrEmpty(url))
            {
                lblStatus.Text = "获取播放地址失败（可能需要登录 Cookie）";
                return;
            }

            var lyric = await _musicService.GetLyric(song.SongId);
            PopulateLyric(lyric);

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

            btnPlay.Enabled = false;
            btnPause.Enabled = true;
            btnStop.Enabled = true;

            trackProgress.Minimum = 0;
            trackProgress.Maximum = (int)_audioReader.TotalTime.TotalSeconds;
            trackProgress.Value = 0;
            timerProgress.Start();
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"播放失败: {ex.Message}";
        }
    }

    private void StopPlayback()
    {
        timerProgress.Stop();
        _isPlaying = false;
        
        _waveOut?.Stop();
        _waveOut?.Dispose();
        _waveOut = null;
        
        _audioReader?.Dispose();
        _audioReader = null;

        if (_tempFile != null && File.Exists(_tempFile))
        {
            try { File.Delete(_tempFile); } catch { }
            _tempFile = null;
        }

        btnPlay.Enabled = true;
        btnPause.Enabled = false;
        btnStop.Enabled = false;
        
        trackProgress.Value = 0;
        lblTime.Text = "00:00 / 00:00";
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

    // ========== 控制按钮 ==========

    private void BtnPlay_Click(object? sender, EventArgs e)
    {
        if (_currentSong == null)
        {
            if (GetSelectedSong() != null)
                StartPlayback();
            else
                lblStatus.Text = "请先搜索并选择一首歌曲";
            return;
        }

        if (_audioReader != null && _waveOut != null && !_isPlaying)
        {
            _waveOut.Play();
            _isPlaying = true;
            btnPlay.Enabled = false;
            btnPause.Enabled = true;
            btnStop.Enabled = true;
            timerProgress.Start();
            lblStatus.Text = $"继续播放: {_currentSong.SongName}";
        }
    }

    private void BtnPause_Click(object? sender, EventArgs e)
    {
        if (_waveOut != null && _isPlaying)
        {
            _waveOut.Pause();
            _isPlaying = false;
            btnPlay.Enabled = true;
            btnPause.Enabled = false;
            timerProgress.Stop();
            lblStatus.Text = $"已暂停: {_currentSong?.SongName}";
        }
    }

    private void BtnStop_Click(object? sender, EventArgs e)
    {
        StopPlayback();
        lblStatus.Text = "已停止";
    }

    // ========== 进度条 ==========

    private void TimerProgress_Tick(object? sender, EventArgs e)
    {
        if (_audioReader == null) return;

        var seconds = (int)_audioReader.CurrentTime.TotalSeconds;
        if (seconds <= trackProgress.Maximum && seconds >= 0)
            trackProgress.Value = seconds;
        UpdateTimeLabel(_audioReader.CurrentTime, _audioReader.TotalTime);
    }

    private void TrackProgress_ValueChanged(object? sender, EventArgs e)
    {
        if (_audioReader != null && timerProgress.Enabled == false)
        {
            var pos = TimeSpan.FromSeconds(trackProgress.Value);
            UpdateTimeLabel(pos, _audioReader.TotalTime);
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Left && _audioReader != null)
        {
            var newVal = Math.Max(0, trackProgress.Value - 5);
            trackProgress.Value = newVal;
            SeekTo(newVal);
            return true;
        }
        if (keyData == Keys.Right && _audioReader != null)
        {
            var newVal = Math.Min(trackProgress.Maximum, trackProgress.Value + 5);
            trackProgress.Value = newVal;
            SeekTo(newVal);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void SeekTo(int seconds)
    {
        if (_audioReader == null) return;
        _audioReader.CurrentTime = TimeSpan.FromSeconds(seconds);
    }

    private void UpdateTimeLabel(TimeSpan current, TimeSpan total)
    {
        lblTime.Text = $"{current:mm\\:ss} / {total:mm\\:ss}";
    }

    // ========== 歌词 ==========

    private void PopulateLyric(LyricData? lyric)
    {
        lstLyric.BeginUpdate();
        lstLyric.Items.Clear();

        if (lyric == null || lyric.Lyrics.Count == 0)
        {
            lstLyric.Items.Add("暂无歌词");
            lstLyric.EndUpdate();
            return;
        }

        foreach (var line in lyric.Lyrics)
        {
            var text = line.Text;
            if (lyric.HasTranslation)
            {
                var trans = lyric.Translation!.FirstOrDefault(t => Math.Abs(t.TimeMs - line.TimeMs) < 100);
                if (trans != null)
                    text += $"  /  {trans.Text}";
            }
            lstLyric.Items.Add(text);
        }

        lstLyric.EndUpdate();
    }

    // ========== 下载 ==========

    private async void BtnDownload_Click(object? sender, EventArgs e)
    {
        var song = GetSelectedSong();
        if (song == null)
        {
            lblStatus.Text = "请先选择要下载的歌曲";
            return;
        }

        btnDownload.Enabled = false;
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
        finally
        {
            btnDownload.Enabled = true;
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        StopPlayback();
        _musicService.Dispose();
        base.OnFormClosing(e);
    }
}
