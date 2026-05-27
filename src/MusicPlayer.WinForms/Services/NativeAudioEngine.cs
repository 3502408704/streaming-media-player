using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using NAudio.Wave;
using NAudio.Wasapi;

namespace MusicPlayer.WinForms.Services
{
    /// <summary>
    /// 原生音频引擎 — 基于 NAudio + WASAPI 共享模式。
    /// 和浏览器使用完全相同的 Windows 音频管道。
    /// </summary>
    public sealed class NativeAudioEngine : IDisposable
    {
        private readonly string _tempDir;
        private WasapiOut? _wasapiOut;
        private MediaFoundationReader? _reader;
        private string? _currentFile;
        private CancellationTokenSource? _downloadCts;
        private Abstractions.PlaybackState _state = Abstractions.PlaybackState.Stopped;
        private readonly HttpClient _http;

        public Abstractions.PlaybackState State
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

        public bool IsInitialized => true;
        public bool IsPlaying => _wasapiOut?.PlaybackState == NAudio.Wave.PlaybackState.Playing;

        public long PositionMs
        {
            get
            {
                try { return _reader != null ? (long)(_reader.CurrentTime.TotalMilliseconds) : 0; }
                catch { return 0; }
            }
        }

        public long LengthMs
        {
            get
            {
                try { return _reader != null ? (long)(_reader.TotalTime.TotalMilliseconds) : 0; }
                catch { return 0; }
            }
        }

        public int Volume { get => 100; set { } }

        public event Action<Abstractions.PlaybackState>? StateChanged;
        public event Action? EndReached;
        public event Action<string>? Error;
        public event Action<double>? Buffering;

        public NativeAudioEngine()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "MusicPlayerCache");
            Directory.CreateDirectory(_tempDir);
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            _http.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
        }

        public void Initialize() { }

        public async Task<bool> PlayAsync(string uri)
        {
            Stop();
            State = Abstractions.PlaybackState.Buffering;
            Buffering?.Invoke(0);

            var tempFile = Path.Combine(_tempDir, $"play_{Guid.NewGuid():N}.tmp");
            _currentFile = tempFile;

            try
            {
                _downloadCts = new CancellationTokenSource();
                await DownloadAsync(uri, tempFile, _downloadCts.Token);

                if (!File.Exists(tempFile) || new FileInfo(tempFile).Length < 1024)
                {
                    State = Abstractions.PlaybackState.Stopped;
                    Error?.Invoke("download failed");
                    return false;
                }

                _reader = new MediaFoundationReader(tempFile);
                _wasapiOut = new WasapiOut();
                _wasapiOut.Init(_reader);
                _wasapiOut.PlaybackStopped += OnPlaybackStopped;
                _wasapiOut.Play();

                State = Abstractions.PlaybackState.Playing;
                return true;
            }
            catch (Exception ex)
            {
                Cleanup();
                State = Abstractions.PlaybackState.Stopped;
                Error?.Invoke(ex.Message);
                return false;
            }
        }

        private async Task DownloadAsync(string url, string destPath, CancellationToken token)
        {
            using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();
            using var src = await response.Content.ReadAsStreamAsync();
            using var dst = File.Create(destPath);
            await src.CopyToAsync(dst, 81920, token);
        }

        private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
        {
            State = Abstractions.PlaybackState.Stopped;
            if (e.Exception != null)
                Error?.Invoke(e.Exception.Message);
            else
                EndReached?.Invoke();
        }

        public void Pause()
        {
            if (_wasapiOut?.PlaybackState == NAudio.Wave.PlaybackState.Playing)
                _wasapiOut.Pause();
        }

        public void Resume()
        {
            if (_wasapiOut?.PlaybackState == NAudio.Wave.PlaybackState.Paused)
                _wasapiOut.Play();
        }

        public void Stop()
        {
            _downloadCts?.Cancel();
            if (_wasapiOut != null)
            {
                _wasapiOut.PlaybackStopped -= OnPlaybackStopped;
                _wasapiOut.Stop();
                _wasapiOut.Dispose();
                _wasapiOut = null;
            }
            if (_reader != null)
            {
                _reader.Dispose();
                _reader = null;
            }
            Cleanup();
            State = Abstractions.PlaybackState.Stopped;
        }

        public void SeekTo(int seconds)
        {
            try { if (_reader != null) _reader.CurrentTime = TimeSpan.FromSeconds(seconds); }
            catch { }
        }

        private void Cleanup()
        {
            if (_currentFile != null)
            {
                try { if (File.Exists(_currentFile)) File.Delete(_currentFile); }
                catch { }
                _currentFile = null;
            }
        }

        public void Dispose()
        {
            Stop();
            _http.Dispose();
        }
    }
}

