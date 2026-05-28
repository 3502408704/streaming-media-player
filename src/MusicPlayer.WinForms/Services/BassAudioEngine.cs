using System;
using System.Net.Http;
using ManagedBass;
using ManagedBass.Asio;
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

        public int Volume { get => (int)(_volumeLevel * 100); set { _volumeLevel = Math.Max(0, Math.Min(1.0f, value / 100.0f)); if (_stream != 0) Bass.ChannelSetAttribute(_stream, ChannelAttribute.Volume, _volumeLevel); } }

        public event Action<Abstractions.PlaybackState>? StateChanged;
        public event Action? EndReached;
        public event Action<string>? Error;
        public event Action<double>? Buffering;

        public void Initialize()
        {
            if (_initialized) return;
            Bass.Free();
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
            if (!_initialized) { return false; }
            Stop();
            State = Abstractions.PlaybackState.Buffering;

            _asioMode = !string.IsNullOrEmpty(_asioDriverName);
            Log($"Play: mode={(_asioMode?"ASIO":"WASAPI")} driver='{_asioDriverName??"null"}'");

            if (_asioMode)
            {
                // ASIO: BASS_ASIO_ChannelEnableBass 需要 Decode 流，但 URL 不支持 Decode
                // 方案：下载到临时文件 → CreateStream(file, Decode) → ASIO
                string? tmp = null;
                try
                {
                    tmp = Path.Combine(Path.GetTempPath(), "MP_" + Guid.NewGuid().ToString("N") + ".tmp");
                    Log($"Downloading...");
                    using var hc = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
                    hc.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
                    var resp = hc.GetAsync(uri).Result;
                    resp.EnsureSuccessStatusCode();
                    using var s = resp.Content.ReadAsStreamAsync().Result;
                    using (var d = File.OpenWrite(tmp)) { var buf = new byte[81920]; int read; while ((read = s.Read(buf, 0, buf.Length)) > 0) d.Write(buf, 0, read); };
                    _stream = Bass.CreateStream(tmp, 0L, 0L, BassFlags.Decode);
                    if (_stream == 0) { Log($"CreateStream FAILED: {Bass.LastError}"); State = Abstractions.PlaybackState.Stopped; Error?.Invoke($"BASS error: {Bass.LastError}"); return false; }
                    Log($"Stream OK: {_stream}");
                    Bass.ChannelSetAttribute(_stream, ChannelAttribute.Volume, _volumeLevel);

                    Bass.ChannelSetSync(_stream, SyncFlags.End, 0, EndSyncProcedure, IntPtr.Zero);

                    if (!InitAsio())
                    {
                        Bass.StreamFree(_stream); _stream = 0;
                        State = Abstractions.PlaybackState.Stopped;
                        Error?.Invoke("ASIO init failed");
                        return false;
                    }
                }
                finally
                {
                    if (tmp != null)
                        ThreadPool.QueueUserWorkItem(_ => { try { Thread.Sleep(5000); if (File.Exists(tmp)) File.Delete(tmp); } catch { } });
                }
            }
            else
            {
                _stream = Bass.CreateStream(uri, 0, BassFlags.Default, null, IntPtr.Zero);
                if (_stream == 0) { Log($"CreateStream FAILED: {Bass.LastError}"); State = Abstractions.PlaybackState.Stopped; Error?.Invoke($"BASS error: {Bass.LastError}"); return false; }
                Log($"Stream OK: {_stream}");
                    Bass.ChannelSetAttribute(_stream, ChannelAttribute.Volume, _volumeLevel);
                Bass.ChannelSetSync(_stream, SyncFlags.End, 0, EndSyncProcedure, IntPtr.Zero);
                if (!Bass.ChannelPlay(_stream, true)) { Log($"Play FAILED: {Bass.LastError}"); Bass.StreamFree(_stream); _stream = 0; State = Abstractions.PlaybackState.Stopped; Error?.Invoke($"BASS play error: {Bass.LastError}"); return false; }
                }

            State = Abstractions.PlaybackState.Playing;
            return true;
        }

        private bool InitAsio()
        {
            try
            {
                for (int i = 0; i < BassAsio.DeviceCount; i++)
                {
                    var info = BassAsio.GetDeviceInfo(i);
                    Log($"  Dev[{i}]: {info.Name}");
                    if (info.Name != _asioDriverName) continue;

                    if (!BassAsio.Init(i, AsioInitFlags.Thread)) { return false; }
                    if (!BassAsio.ChannelEnableBass(false, 0, _stream, true)) { Log($"  Enable FAIL err={BassAsio.LastError}"); BassAsio.Free(); return false; }
                    if (!BassAsio.Start(0, 0)) { BassAsio.Free(); return false; }
                    _asioEnabled = true;
                    return true;
                }
                Log($"  Driver '{_asioDriverName}' not found");
            }
            catch (Exception ex) { Log($"  EX: {ex.Message}"); }
            return false;
        }

        private static void Log(string m) { try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "bass_log.txt"), m + "\n"); } catch { } }

        private void EndSyncProcedure(int h, int c, int d, IntPtr u) { State = Abstractions.PlaybackState.Stopped; EndReached?.Invoke(); }

        public void Pause() { if (_asioMode && _asioEnabled) { BassAsio.Stop(); State = Abstractions.PlaybackState.Paused; } else if (!_asioMode && _stream != 0 && Bass.ChannelIsActive(_stream) == BassPlayState.Playing) { Bass.ChannelPause(_stream); State = Abstractions.PlaybackState.Paused; } }
        public void Resume() { if (_asioMode && _asioEnabled && State == Abstractions.PlaybackState.Paused) { BassAsio.Start(0, 0); State = Abstractions.PlaybackState.Playing; } else if (!_asioMode && _stream != 0 && Bass.ChannelIsActive(_stream) == BassPlayState.Paused) { Bass.ChannelPlay(_stream, false); State = Abstractions.PlaybackState.Playing; } }

        public void Stop()
        {
            if (_asioEnabled) { try { BassAsio.Stop(); BassAsio.Free(); } catch { } _asioEnabled = false; _asioMode = false; }
            if (_stream != 0) { Bass.StreamFree(_stream); _stream = 0; }
            State = Abstractions.PlaybackState.Stopped;
        }

        public void SeekTo(int seconds) { if (_stream == 0) return; try { long len = Bass.ChannelGetLength(_stream, PositionFlags.Bytes); long lenMs = LengthMs; if (len > 0 && lenMs > 0) { Bass.ChannelSetPosition(_stream, (long)(len * Math.Max(0, Math.Min(1.0, (double)seconds * 1000 / lenMs))), PositionFlags.Bytes); } else { Bass.ChannelSetPosition(_stream, Bass.ChannelSeconds2Bytes(_stream, seconds), PositionFlags.Bytes); } } catch { } }

        public void SetAsioDriver(string? n) { _asioDriverName = string.IsNullOrEmpty(n) ? null : n; }

        public void Dispose() { if (_disposed) return; _disposed = true; Stop(); if (_initialized) { Bass.Free(); _initialized = false; } }
    }
}
