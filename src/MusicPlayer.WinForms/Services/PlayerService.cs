using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using LibVLCSharp.Shared;
using MusicPlayer.WinForms.Abstractions;

namespace MusicPlayer.WinForms.Services;

/// <summary>
/// VLC 播放器服务 — 负责音频播放全生命周期。
/// 
/// 核心策略：优先 VLC 直接网络流播放，失败时自动降级为下载后再播放。
/// </summary>
public sealed class PlayerService : IPlayerService
{
    private readonly string _tempDir;
    private LibVLC? _libVlc;
    private MediaPlayer? _player;
    private string? _currentTempFile;
    private CancellationTokenSource? _downloadCts;
    private PlaybackState _state = PlaybackState.Stopped;
    private int _volume = 80;

    public PlaybackState State
    {
        get => _state;
        private set
        {
            if (_state != value)
            {
                _state = value;
                StateChanged?.Invoke(value);
            }
        }
    }

    public bool IsReady => _player != null;

    public long PositionMs
    {
        get { try { return _player?.Time ?? 0; } catch { return 0; } }
    }

    public long LengthMs
    {
        get { try { return _player?.Length ?? 0; } catch { return 0; } }
    }

    public int Volume
    {
        get => _volume;
        set
        {
            _volume = value < 0 ? 0 : (value > 100 ? 100 : value);
            if (_player != null) _player.Volume = _volume;
        }
    }

    public event Action<PlaybackState>? StateChanged;
    public event Action? PlaybackEnded;
    public event Action<string>? PlaybackFailed;
    public event Action<double>? Buffering;

    public PlayerService()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "MusicPlayerCache");
        Directory.CreateDirectory(_tempDir);
    }

    public void Initialize()
    {
        var args = new[]
        {
            "--no-video",
            "--no-xlib",
            "--quiet",
            "--aout=mmdevice",
            "--network-caching=5000",
            "--file-caching=5000",
            "--no-drop-late-frames",
            "--audio-filter=scaletempo",
            "--no-plugins-cache",
            "--http-reconnect",
            "--http-user-agent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36",
        };

        _libVlc = new LibVLC(args);
        _player = new MediaPlayer(_libVlc);

        _player.EndReached += OnEndReached;
        _player.Stopped += (_, _) =>
        {
            if (State != PlaybackState.Buffering)
                State = PlaybackState.Stopped;
        };
        _player.Playing += (_, _) => State = PlaybackState.Playing;
        _player.Paused += (_, _) => State = PlaybackState.Paused;
        _player.Buffering += (_, args) =>
        {
            State = PlaybackState.Buffering;
            Buffering?.Invoke(args.Cache);
        };
    }

    /// <summary>播放音频 — 优先网络流，失败时降级为下载后播放</summary>
    public async Task<bool> PlayAsync(string audioUrl, long songId)
    {
        Stop();
        if (_player == null || _libVlc == null) return false;

        // 尝试直接流式播放
        if (await TryStreamPlayAsync(audioUrl))
            return true;

        // 降级：下载到临时文件后播放
        return await TryDownloadPlayAsync(audioUrl, songId);
    }

    private async Task<bool> TryStreamPlayAsync(string audioUrl)
    {
        try
        {
            State = PlaybackState.Buffering;
            using var media = new Media(_libVlc, audioUrl, FromType.FromLocation);
            _player!.Media = media;

            if (!_player.Play())
            {
                State = PlaybackState.Stopped;
                return false;
            }

            // 等待缓冲启动
            await Task.Delay(200);
            return true;
        }
        catch
        {
            State = PlaybackState.Stopped;
            return false;
        }
    }

    private async Task<bool> TryDownloadPlayAsync(string audioUrl, long songId)
    {
        var tempFile = Path.Combine(_tempDir, $"play_{songId}_{Guid.NewGuid():N}.mp3");
        _currentTempFile = tempFile;

        try
        {
            _downloadCts = new CancellationTokenSource();
            var token = _downloadCts.Token;

            // 开始后台下载
            var downloadTask = DownloadAsync(audioUrl, tempFile, token);

            // 等待至少 64KB 数据写入
            var fi = new FileInfo(tempFile);
            var waited = 0;
            while (waited < 100)
            {
                if (token.IsCancellationRequested) return false;
                fi.Refresh();
                if (fi.Exists && fi.Length > 65536) break;
                await Task.Delay(500, token);
                waited++;
            }

            if (!File.Exists(tempFile) || new FileInfo(tempFile).Length < 1024)
                return false;

            State = PlaybackState.Buffering;
            using var media = new Media(_libVlc, tempFile);
            _player!.Media = media;

            if (!_player.Play())
            {
                CleanupTempFile(tempFile);
                State = PlaybackState.Stopped;
                return false;
            }

            State = PlaybackState.Playing;
            return true;
        }
        catch
        {
            CleanupTempFile(tempFile);
            State = PlaybackState.Stopped;
            return false;
        }
    }

    private async Task DownloadAsync(string url, string destPath, CancellationToken token)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
            using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();
            using var src = await response.Content.ReadAsStreamAsync();
            using var dst = File.Create(destPath);
            await src.CopyToAsync(dst, 81920, token);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            try { File.WriteAllText(destPath + ".err", ex.ToString()); } catch { }
        }
    }

    public void Pause()
    {
        if (_player == null) return;
        _player.Pause();
    }

    public void Resume()
    {
        if (_player == null) return;
        _player.Play();
    }

    public void Stop()
    {
        _downloadCts?.Cancel();
        _downloadCts = null;

        if (_player != null)
        {
            _player.Stop();
            if (_player.Media != null)
            {
                _player.Media.Dispose();
                _player.Media = null;
            }
        }

        State = PlaybackState.Stopped;
        CleanupTempFile(_currentTempFile);
        _currentTempFile = null;
    }

    public void SeekTo(int seconds)
    {
        try { _player?.SeekTo(TimeSpan.FromSeconds(seconds)); } catch { }
    }

    private void OnEndReached(object? sender, EventArgs e)
    {
        State = PlaybackState.Stopped;
        if (LengthMs < 1000)
        {
            PlaybackFailed?.Invoke($"媒体加载失败（长度={LengthMs}ms）");
            return;
        }
        PlaybackEnded?.Invoke();
    }

    private void CleanupTempFile(string? path)
    {
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            if (File.Exists(path)) File.Delete(path);
            var errFile = path + ".err";
            if (File.Exists(errFile)) File.Delete(errFile);
        }
        catch { }
    }

    public void Dispose()
    {
        Stop();
        _player?.Dispose();
        _libVlc?.Dispose();
    }
}
