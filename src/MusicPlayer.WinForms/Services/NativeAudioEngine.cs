using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using NAudio.Wave;

namespace MusicPlayer.WinForms.Services
{
    public sealed class NativeAudioEngine : IDisposable
    {
        private readonly string _tempDir;
        private WaveOutEvent? _waveOut;
        private MediaFoundationReader? _reader;
        private string? _currentFile;
        private CancellationTokenSource? _downloadCts;
        private Abstractions.PlaybackState _state = Abstractions.PlaybackState.Stopped;
        private readonly HttpClient _http;
        private float _volumeLevel = 1.0f;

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
        public bool IsPlaying => _waveOut?.PlaybackState == PlaybackState.Playing;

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

        public int Volume
        {
            get => (int)(_volumeLevel * 100);
            set
            {
                var v = value < 0 ? 0 : (value > 100 ? 100 : value);
                _volumeLevel = v / 100.0f;
                if (_waveOut != null)
                    _waveOut.Volume = _volumeLevel;
            }
        }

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
                _waveOut = new WaveOutEvent();
                _waveOut.Volume = _volumeLevel;
                _waveOut.Init(_reader);
                _waveOut.PlaybackStopped += OnPlaybackStopped;
                _waveOut.Play();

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
            if (e.Exception != null)
            {
                State = Abstractions.PlaybackState.Stopped;
                Error?.Invoke(e.Exception.Message);
            }
            else
            {
                EndReached?.Invoke();
            }
        }

        public void Pause()
        {
            if (_waveOut?.PlaybackState == PlaybackState.Playing)
            {
                _waveOut.Pause();
                State = Abstractions.PlaybackState.Paused;
            }
        }

        public void Resume()
        {
            if (_waveOut?.PlaybackState == PlaybackState.Paused)
            {
                _waveOut.Play();
                State = Abstractions.PlaybackState.Playing;
            }
        }

        public void Stop()
        {
            _downloadCts?.Cancel();
            if (_waveOut != null)
            {
                _waveOut.PlaybackStopped -= OnPlaybackStopped;
                _waveOut.Stop();
                _waveOut.Dispose();
                _waveOut = null;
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