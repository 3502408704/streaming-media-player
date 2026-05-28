using System;
using ManagedBass;
using ManagedBass.Asio;
using BassPlayState = ManagedBass.PlaybackState;
using System.IO;
using MusicPlayer.WinForms.Abstractions;

namespace MusicPlayer.WinForms.Services
{
    public sealed class BassAudioEngine : IDisposable
    {
        private int _stream;
        private Abstractions.PlaybackState _state = Abstractions.PlaybackState.Stopped;
        private float _volumeLevel = 1.0f;
        private bool _initialized;
        private bool _disposed;
        private bool _asioEnabled;
        private bool _asioMode;
        private string? _asioDriverName;
        public Abstractions.PlaybackState State
        {
            get => _state;
            private set { if (_state != value) { _state = value; StateChanged?.Invoke(value); } }
        }

        public bool IsInitialized => _initialized;
        public bool IsPlaying => _state == Abstractions.PlaybackState.Playing;

        public long PositionMs
        {
            get { if (_stream == 0) return 0; return (long)(Bass.ChannelBytes2Seconds(_stream, Bass.ChannelGetPosition(_stream, PositionFlags.Bytes)) * 1000); }
        }

        public long LengthMs
        {
            get { if (_stream == 0) return 0; return (long)(Bass.ChannelBytes2Seconds(_stream, Bass.ChannelGetLength(_stream, PositionFlags.Bytes)) * 1000); }
        }

        public int Volume
        {
            get => (int)(_volumeLevel * 100);
            set { _volumeLevel = Math.Max(0, Math.Min(1.0f, value / 100.0f)); }
        }

        public event Action<Abstractions.PlaybackState>? StateChanged;
        public event Action? EndReached;
        public event Action<string>? Error;
        public event Action<double>? Buffering;

        public void Initialize()
        {
            if (_initialized) return;
            if (!Bass.Init(-1, 44100, DeviceInitFlags.Default, IntPtr.Zero))
                throw new InvalidOperationException($"BASS init failed: {Bass.LastError}");
            Bass.PluginLoad("bassflac.dll");
            Bass.PluginLoad("bassopus.dll");
            Bass.PluginLoad("basswv.dll");
            Bass.PluginLoad("bassmix.dll");
            _initialized = true;
        }

            public bool Play(string uri)
        {

            if (!_initialized) throw new InvalidOperationException("BassAudioEngine not initialized");
            Stop();
            State = Abstractions.PlaybackState.Buffering;
            Buffering?.Invoke(0);

                        System.Diagnostics.Debug.WriteLine($"BASS Play: _asioDriverName='{_asioDriverName ?? "(null)"}'");
            _asioMode = !string.IsNullOrEmpty(_asioDriverName);

            if (_asioMode)
            {
                // === ASIO 模式：BASS 只解码 → 输出走 ASIO ===
                _stream = Bass.CreateStream(uri, 0, BassFlags.Decode | BassFlags.AutoFree, null, IntPtr.Zero);
                if (_stream == 0) { State = Abstractions.PlaybackState.Stopped; Error?.Invoke($"BASS stream error: {Bass.LastError}"); return false; }

                if (!InitAsioForStream())
                {
                    Bass.StreamFree(_stream); _stream = 0;
                    State = Abstractions.PlaybackState.Stopped;
                    Error?.Invoke("ASIO init failed");
                    return false;
                }
            }
            else
            {
                // === WASAPI 模式：BASS 正常解码+播放 ===
                _stream = Bass.CreateStream(uri, 0, BassFlags.AutoFree, null, IntPtr.Zero);
                if (_stream == 0) { State = Abstractions.PlaybackState.Stopped; Error?.Invoke($"BASS stream error: {Bass.LastError}"); return false; }
                // Bass.ChannelSetAttribute(_stream, ChannelAttribute.Volume, _volumeLevel);  // 硬件音量，不软件调
                if (!Bass.ChannelPlay(_stream, true)) { Bass.StreamFree(_stream); _stream = 0; State = Abstractions.PlaybackState.Stopped; Error?.Invoke($"BASS play error: {Bass.LastError}"); return false; }
            }

            Bass.ChannelSetSync(_stream, SyncFlags.End, 0, EndSyncProcedure, IntPtr.Zero);
            State = Abstractions.PlaybackState.Playing;
            return true;
        }

        private bool InitAsioForStream()
        {
            if (_stream == 0 || string.IsNullOrEmpty(_asioDriverName)) return false;
            try
            {
                for (int i = 0; i < BassAsio.DeviceCount; i++)
                {
                    var info = BassAsio.GetDeviceInfo(i);
                    if (info.Name == _asioDriverName)
                    {
                                                    try { System.IO.File.AppendAllText("C:\\Users\\35024\\Documents\\流媒体播放。\\bass_debug.txt", $"  Init({i})... "); } catch { }
                            if (!BassAsio.Init(i, AsioInitFlags.Thread)) { return false; }
                                                    try { System.IO.File.AppendAllText("C:\\Users\\35024\\Documents\\流媒体播放。\\bass_debug.txt", $"ChannelEnableBass... "); } catch { }
                            if (!BassAsio.ChannelEnableBass(false, 0, _stream, true)) { return false; }
                                                    try { System.IO.File.AppendAllText("C:\\Users\\35024\\Documents\\流媒体播放。\\bass_debug.txt", $"Start... "); } catch { }
                            if (!BassAsio.Start(0, 0)) { return false; }
                                                    _asioEnabled = true;
                            try { System.IO.File.AppendAllText("C:\\Users\\35024\\Documents\\流媒体播放。\\bass_debug.txt", $"OK: {info.Name}\n"); } catch { } 
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private void EndSyncProcedure(int handle, int channel, int data, IntPtr user)
        {
            State = Abstractions.PlaybackState.Stopped;
            EndReached?.Invoke();
        }

        public void Pause()
        {
            if (_asioMode && _asioEnabled) { BassAsio.Stop(); State = Abstractions.PlaybackState.Paused; }
            else if (!_asioMode && _stream != 0 && Bass.ChannelIsActive(_stream) == BassPlayState.Playing) { Bass.ChannelPause(_stream); State = Abstractions.PlaybackState.Paused; }
        }

        public void Resume()
        {
            if (_asioMode && _asioEnabled && State == Abstractions.PlaybackState.Paused) { BassAsio.Start(0, 0); State = Abstractions.PlaybackState.Playing; }
            else if (!_asioMode && _stream != 0 && Bass.ChannelIsActive(_stream) == BassPlayState.Paused) { Bass.ChannelPlay(_stream, false); State = Abstractions.PlaybackState.Playing; }
        }

        public void Stop()
        {
            if (_asioEnabled) { try { BassAsio.Stop(); BassAsio.Free(); } catch { } _asioEnabled = false; _asioMode = false; }
            if (_stream != 0) { Bass.StreamFree(_stream); _stream = 0; }
            State = Abstractions.PlaybackState.Stopped;
        }

        public void SeekTo(int seconds)
        {
            if (_stream == 0) return;
            try
            {
                long len = Bass.ChannelGetLength(_stream, PositionFlags.Bytes);
                long lenMs = LengthMs;
                if (len > 0 && lenMs > 0)
                {
                    long target = (long)(len * Math.Max(0, Math.Min(1.0, (double)seconds * 1000 / lenMs)));
                    Bass.ChannelSetPosition(_stream, target, PositionFlags.Bytes);
                }
                else
                {
                    Bass.ChannelSetPosition(_stream, Bass.ChannelSeconds2Bytes(_stream, seconds), PositionFlags.Bytes);
                }
            }
            catch { }
        }

        public void SetAsioDriver(string? driverName)
        {
            _asioDriverName = string.IsNullOrEmpty(driverName) ? null : driverName;
        }

        public void Dispose() { if (_disposed) return; _disposed = true; Stop(); if (_initialized) { Bass.Free(); _initialized = false; } }
    }
}
