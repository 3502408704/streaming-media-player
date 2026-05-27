using System;
using System.Threading.Tasks;
using MusicPlayer.WinForms.Abstractions;

namespace MusicPlayer.WinForms.Services
{
    /// <summary>
    /// 播放器服务 — 基于 NativeAudioEngine (NAudio + WASAPI 共享模式)。
    /// 
    /// 架构：
    ///   PlayerService (业务逻辑层)
    ///       └── NativeAudioEngine (NAudio → WASAPI → 声卡)
    /// 
    /// 和浏览器使用完全相同的 Windows 音频管道。
    /// </summary>
    public sealed class PlayerService : IPlayerService
    {
        private NativeAudioEngine? _engine;
        private bool _disposed;

        public PlaybackState State => _engine?.State ?? PlaybackState.Stopped;
        public bool IsReady => _engine?.IsInitialized ?? false;
        public long PositionMs => _engine?.PositionMs ?? 0;
        public long LengthMs => _engine?.LengthMs ?? 0;
        public int Volume { get => _engine?.Volume ?? 100; set { if (_engine != null) _engine.Volume = value; } }

        public event Action<PlaybackState>? StateChanged;
        public event Action? PlaybackEnded;
        public event Action<string>? PlaybackFailed;
        public event Action<double>? Buffering;

        public void Initialize()
        {
            _engine = new NativeAudioEngine();
            _engine.StateChanged += s => StateChanged?.Invoke(s);
            _engine.Buffering += p => Buffering?.Invoke(p);
            _engine.EndReached += () => PlaybackEnded?.Invoke();
            _engine.Error += e => PlaybackFailed?.Invoke(e);
            _engine.Initialize();
        }

        public async Task<bool> PlayAsync(string audioUrl, long songId)
        {
            if (_engine == null) return false;
            return await _engine.PlayAsync(audioUrl);
        }

        public void Pause() => _engine?.Pause();
        public void Resume() => _engine?.Resume();

        public void Stop()
        {
            _engine?.Stop();
        }

        public void SeekTo(int seconds) => _engine?.SeekTo(seconds);

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _engine?.Dispose();
            _engine = null;
        }
    }
}
