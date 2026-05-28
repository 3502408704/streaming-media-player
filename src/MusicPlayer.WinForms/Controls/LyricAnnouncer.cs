using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace MusicPlayer.WinForms.Controls;

internal sealed class LyricAnnouncer : Label
{
    private IntPtr _ctx = IntPtr.Zero;
    private IntPtr _backend = IntPtr.Zero;
    private bool _ready;
    private System.Speech.Synthesis.SpeechSynthesizer? _synth;

    public LyricAnnouncer()
    {
        try { _synth = new System.Speech.Synthesis.SpeechSynthesizer(); } catch { }
        Visible = true; TabStop = false; AutoSize = false;
        Size = new System.Drawing.Size(1, 1);
        Location = new System.Drawing.Point(-32000, -32000);
        AccessibleName = "歌词朗读";
        Text = "";
    }

    private void EnsurePrism()
    {
        if (_ctx != IntPtr.Zero) return;
        try
        {
            var dir = Path.GetDirectoryName(
                System.Reflection.Assembly.GetExecutingAssembly().Location) ?? ".";
            var dll = Path.Combine(dir, "prism.dll");
            if (!File.Exists(dll)) return;

            var cfg = Native.prism_config_init();
            cfg.version = 2; // PRISM_CONFIG_VERSION
            _ctx = Native.prism_init(ref cfg);
            if (_ctx == IntPtr.Zero) return;

            // 按优先级检测屏幕阅读器后端
            string[] backends = { "NVDA", "ZDSR", "OneCore", "SAPI" };
            foreach (var name in backends)
            {
                try
                {
                    var id = Native.prism_registry_id(_ctx, Encoding.UTF8.GetBytes(name + "\0"));
                    if (id != 0)
                    {
                        _backend = Native.prism_registry_create(_ctx, id);
                        if (_backend != IntPtr.Zero)
                        {
                            // 初始化后端
                            var err = Native.prism_backend_initialize(_backend);
                            if (err == PrismError.PRISM_OK)
                            {
                                _ready = true;
                                break;
                            }
                            else
                            {
                                Native.prism_backend_free(_backend);
                                _backend = IntPtr.Zero;
                            }
                        }
                    }
                }
                catch { }
            }

            _ready = _backend != IntPtr.Zero;
        }
        catch { }
    }

    public void Announce(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (InvokeRequired) { BeginInvoke(() => Announce(text)); return; }
        Text = text;

        if (!_ready)
            EnsurePrism();

        // 尝试通过 prism 朗读（走屏幕阅读器）
        if (_ready)
        {
            try
            {
                var utf8 = Encoding.UTF8.GetBytes(text + "\0");
                var err = Native.prism_backend_speak(_backend, utf8, true);
                if (err == PrismError.PRISM_OK) return;
            }
            catch { _ready = false; }
        }

        // prism 回退：直接用 SAPI TTS
        try
        {
            
            _synth.SpeakAsync(text);
        }
        catch { }
    }

    public void Silence()
    {
        Text = "";
        if (_ready && _backend != IntPtr.Zero)
        {
            try { Native.prism_backend_stop(_backend); }
            catch { }
        }
        _synth?.SpeakAsyncCancelAll();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_backend != IntPtr.Zero)
            {
                Native.prism_backend_stop(_backend);
                Native.prism_backend_free(_backend);
            }
            if (_ctx != IntPtr.Zero) Native.prism_shutdown(_ctx);
            _synth?.Dispose();
        }
        base.Dispose(disposing);
    }

    private static class Native
    {
        private const string Dll = "prism.dll";

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismConfig prism_config_init();

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr prism_init(ref PrismConfig cfg);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void prism_shutdown(IntPtr ctx);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern ulong prism_registry_id(IntPtr ctx, byte[] name);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr prism_registry_create(IntPtr ctx, ulong id);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void prism_backend_free(IntPtr backend);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError prism_backend_initialize(IntPtr backend);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError prism_backend_speak(IntPtr backend, byte[] text, [MarshalAs(UnmanagedType.Bool)] bool interrupt);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern PrismError prism_backend_stop(IntPtr backend);
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PrismConfig
    {
        public byte version;
    }

    public enum PrismError : int
    {
        PRISM_OK = 0,
        PRISM_ERROR_NOT_INITIALIZED = 1,
        PRISM_ERROR_INVALID_PARAM = 2,
        PRISM_ERROR_NOT_IMPLEMENTED = 3,
        PRISM_ERROR_NO_VOICES = 4,
        PRISM_ERROR_VOICE_NOT_FOUND = 5,
        PRISM_ERROR_SPEAK_FAILURE = 6,
        PRISM_ERROR_MEMORY_FAILURE = 7,
        PRISM_ERROR_RANGE_OUT_OF_BOUNDS = 8,
        PRISM_ERROR_INTERNAL = 9,
        PRISM_ERROR_NOT_SPEAKING = 10,
        PRISM_ERROR_NOT_PAUSED = 11,
        PRISM_ERROR_ALREADY_PAUSED = 12,
        PRISM_ERROR_INVALID_UTF8 = 13,
        PRISM_ERROR_INVALID_OPERATION = 14,
        PRISM_ERROR_ALREADY_INITIALIZED = 15,
        PRISM_ERROR_BACKEND_NOT_AVAILABLE = 16,
        PRISM_ERROR_UNKNOWN = 17,
        PRISM_ERROR_INVALID_AUDIO_FORMAT = 18,
        PRISM_ERROR_INTERNAL_BACKEND_LIMIT_EXCEEDED = 19,
        PRISM_ERROR_BACKEND_ENTERED_UNDEFINED_STATE = 20,
    }
}

