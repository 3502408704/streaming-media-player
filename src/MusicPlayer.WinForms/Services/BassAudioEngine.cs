using System;
using ManagedBass;
using BassPlayState = ManagedBass.PlaybackState;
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

        public bool IsInitialized => _initialized;
        public bool IsPlaying => _stream != 0 && Bass.ChannelIsActive(_stream) == BassPlayState.Playing;

        public long PositionMs
        {
            get
            {
                if (_stream == 0) return 0;
                long pos = Bass.ChannelGetPosition(_stream, PositionFlags.Bytes);
                return (long)(Bass.ChannelBytes2Seconds(_stream, pos) * 1000);
            }
        }

        public long LengthMs
        {
            get
            {
                if (_stream == 0) return 0;
                long len = Bass.ChannelGetLength(_stream, PositionFlags.Bytes);
                return (long)(Bass.ChannelBytes2Seconds(_stream, len) * 1000);
            }
        }

        public int Volume
        {
            get => (int)(_volumeLevel * 100);
            set
            {
                _volumeLevel = Math.Max(0, Math.Min(1.0f, value / 100.0f));
                if (_stream != 0)
                    Bass.ChannelSetAttribute(_stream, ChannelAttribute.Volume, _volumeLevel);
            }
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

            _stream = Bass.CreateStream(uri, 0,
                BassFlags.StreamDownloadBlocks | BassFlags.AutoFree,
                null, IntPtr.Zero);

            if (_stream == 0)
            {
                var err = Bass.LastError;
                State = Abstractions.PlaybackState.Stopped;
                Error?.Invoke($"BASS stream error: {err}");
                return false;
            }

            Bass.ChannelSetAttribute(_stream, ChannelAttribute.Volume, _volumeLevel);
            Bass.ChannelSetSync(_stream, SyncFlags.End, 0, EndSyncProcedure, IntPtr.Zero);

            if (!Bass.ChannelPlay(_stream, true))
            {
                var err = Bass.LastError;
                Bass.StreamFree(_stream); _stream = 0;
                State = Abstractions.PlaybackState.Stopped;
                Error?.Invoke($"BASS play error: {err}");
                return false;
            }

            State = Abstractions.PlaybackState.Playing;
            return true;
        }

        public bool PlayFile(string filePath)
        {
            if (!_initialized) throw new InvalidOperationException("BassAudioEngine not initialized");
            Stop();
            State = Abstractions.PlaybackState.Buffering;

            _stream = Bass.CreateStream(filePath, 0, BassFlags.AutoFree, null);
            if (_stream == 0)
            {
                State = Abstractions.PlaybackState.Stopped;
                Error?.Invoke($"BASS file error: {Bass.LastError}");
                return false;
            }

            Bass.ChannelSetAttribute(_stream, ChannelAttribute.Volume, _volumeLevel);
            Bass.ChannelSetSync(_stream, SyncFlags.End, 0, EndSyncProcedure, IntPtr.Zero);

            if (!Bass.ChannelPlay(_stream, true))
            {
                Bass.StreamFree(_stream); _stream = 0;
                State = Abstractions.PlaybackState.Stopped;
                return false;
            }

            State = Abstractions.PlaybackState.Playing;
            return true;
        }

        private void EndSyncProcedure(int handle, int channel, int data, IntPtr user)
        {
            State = Abstractions.PlaybackState.Stopped;
            EndReached?.Invoke();
        }

        public void Pause()
        {
            if (_stream != 0 && Bass.ChannelIsActive(_stream) == BassPlayState.Playing)
            {
                Bass.ChannelPause(_stream);
                State = Abstractions.PlaybackState.Paused;
            }
        }

        public void Resume()
        {
            if (_stream != 0 && Bass.ChannelIsActive(_stream) == BassPlayState.Paused)
            {
                Bass.ChannelPlay(_stream, false);
                State = Abstractions.PlaybackState.Playing;
            }
        }

        public void Stop()
        {
            if (_stream != 0) { Bass.StreamFree(_stream); _stream = 0; }
            State = Abstractions.PlaybackState.Stopped;
        }

        public void SeekTo(int seconds)
        {
            if (_stream == 0) return;
            long pos = Bass.ChannelSeconds2Bytes(_stream, seconds);
            if (!Bass.ChannelSetPosition(_stream, pos, PositionFlags.Bytes))
                Bass.ChannelSetPosition(_stream, pos);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
            if (_initialized) { Bass.Free(); _initialized = false; }
        }
    }
}
