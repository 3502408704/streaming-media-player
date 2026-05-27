using System;
using LibVLCSharp.Shared;
using MusicPlayer.WinForms.Abstractions;

namespace MusicPlayer.WinForms.Services
{
    /// <summary>
    /// 纯音频引擎。
    /// 
    /// 设计原则：
    /// - 不指定 --aout：让 VLC 自动选择最优音频输出（Windows 上默认 mmdevice）
    /// - 音量固定 100%：避免数字音量衰减导致的位深损失
    /// - 零滤镜：不加载任何 audio-filter
    /// - 仅解码后直出：VLC 只做解码，不做任何后处理
    /// </summary>
    public sealed class AudioEngine : IDisposable
    {
        private LibVLC? _libVlc;
        private MediaPlayer? _player;
        private PlaybackState _state = PlaybackState.Stopped;
        private int _volume = 100; // 默认100%，避免数字衰减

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

        public bool IsInitialized => _player != null;
        public bool IsPlaying => _player?.IsPlaying ?? false;
        public long PositionMs { get { try { return _player?.Time ?? 0; } catch { return 0; } } }
        public long LengthMs { get { try { return _player?.Length ?? 0; } catch { return 0; } } }

        public int Volume
        {
            get => _volume;
            set
            {
                // 强制保持100%，不让外部代码降低音量
                _volume = 100;
                if (_player != null)
                    _player.Volume = 100;
            }
        }

        public event Action<PlaybackState>? StateChanged;
        public event Action? EndReached;
        public event Action<string>? Error;
        public event Action<double>? Buffering;

        public void Initialize()
        {
            var args = new[]
            {
                "--no-video",
                "--quiet",
                "--network-caching=2000",
                "--file-caching=2000",
                "--no-plugins-cache",
                "--http-reconnect",
                "--http-user-agent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36",
            };

            _libVlc = new LibVLC(args);
            _player = new MediaPlayer(_libVlc);
            _player.Volume = 100; // 固定100%

            _player.Playing += (_, _) => State = PlaybackState.Playing;
            _player.Paused  += (_, _) => State = PlaybackState.Paused;
            _player.Stopped += (_, _) =>
            {
                if (State != PlaybackState.Buffering)
                    State = PlaybackState.Stopped;
            };
            _player.EndReached += (_, _) =>
            {
                State = PlaybackState.Stopped;
                EndReached?.Invoke();
            };
            _player.Buffering += (_, args) =>
            {
                State = PlaybackState.Buffering;
                Buffering?.Invoke(args.Cache);
            };
        }

        public bool Play(string uri)
        {
            if (_player == null || _libVlc == null)
                throw new InvalidOperationException("AudioEngine not initialized");

            Stop();
            State = PlaybackState.Buffering;

            using var media = new Media(_libVlc, uri, FromType.FromLocation);
            _player.Media = media;
            return _player.Play();
        }

        public bool PlayFile(string filePath)
        {
            if (_player == null || _libVlc == null)
                throw new InvalidOperationException("AudioEngine not initialized");

            Stop();
            State = PlaybackState.Buffering;

            using var media = new Media(_libVlc, filePath);
            _player.Media = media;
            return _player.Play();
        }

        public void Pause()
        {
            if (_player != null && _player.IsPlaying)
                _player.Pause();
        }

        public void Resume()
        {
            if (_player != null && !_player.IsPlaying)
                _player.Play();
        }

        public void Stop()
        {
            if (_player == null) return;
            _player.Stop();
            if (_player.Media != null)
            {
                _player.Media.Dispose();
                _player.Media = null;
            }
            State = PlaybackState.Stopped;
        }

        public void SeekTo(int seconds)
        {
            try { _player?.SeekTo(TimeSpan.FromSeconds(seconds)); }
            catch { }
        }

        public void Dispose()
        {
            Stop();
            _player?.Dispose();
            _libVlc?.Dispose();
        }
    }
}
