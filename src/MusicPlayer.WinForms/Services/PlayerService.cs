using System;
using System.Threading.Tasks;
using MusicPlayer.WinForms.Abstractions;

namespace MusicPlayer.WinForms.Services
{
    public sealed class PlayerService : IPlayerService
    {
        private BassAudioEngine? _engine;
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

                public void ApplyAudioConfig(SettingsService settings)
        {
            if (_engine != null)
                _engine.SetAsioDriver(settings.AudioOutputDriver == "asio" ? settings.AsioDriverName : null);
        }

        public void Initialize()
        {
            if (_engine != null)
            {
                DetachEngineEvents();
                try { _engine.Dispose(); } catch { }
                _engine = null;
            }

            _engine = new BassAudioEngine();
            _engine.StateChanged += OnEngineStateChanged;
            _engine.EndReached += OnEngineEnd;
            _engine.Error += OnEngineError;
            _engine.Buffering += OnEngineBuffering;
            _engine.Initialize();
        }

        private void DetachEngineEvents()
        {
            if (_engine == null) return;
            _engine.StateChanged -= OnEngineStateChanged;
            _engine.EndReached -= OnEngineEnd;
            _engine.Error -= OnEngineError;
            _engine.Buffering -= OnEngineBuffering;
        }

        private void OnEngineStateChanged(PlaybackState s) => StateChanged?.Invoke(s);
        private void OnEngineEnd() => PlaybackEnded?.Invoke();
        private void OnEngineError(string e) => PlaybackFailed?.Invoke(e);
        private void OnEngineBuffering(double p) => Buffering?.Invoke(p);

        public async Task<bool> PlayAsync(string audioUrl, long songId)
        {
            if (_engine == null)
                throw new InvalidOperationException("PlayerService not initialized");
            return await Task.Run(() => _engine.Play(audioUrl));
        }

        public void Pause() => _engine?.Pause();
        public void Resume() => _engine?.Resume();
        public void Stop() => _engine?.Stop();
        public void SeekTo(int seconds) => _engine?.SeekTo(seconds);

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            DetachEngineEvents();
            if (_engine != null)
            {
                try { _engine.Dispose(); } catch { }
                _engine = null;
            }
        }
    }
}

