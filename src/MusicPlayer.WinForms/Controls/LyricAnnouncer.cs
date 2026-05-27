using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using System.Speech.Synthesis;

namespace MusicPlayer.WinForms.Controls;

internal sealed class LyricAnnouncer : Label
{
    private IntPtr _ctx = IntPtr.Zero;
    private IntPtr _backend = IntPtr.Zero;
    private bool _ready;

    public LyricAnnouncer()
    {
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
            _ctx = Native.prism_init(ref cfg);
            if (_ctx == IntPtr.Zero) return;

            // 先试 create_best（正常时最优）
            try { _backend = Native.prism_registry_create_best(_ctx); } catch { }

            // 如果 create_best 抛异常了（delay-load 导致），逐个试已知后端
            if (_backend == IntPtr.Zero)
            {
                string[] names = { "NVDA", "OneCore", "SAPI", "UIA" };
                foreach (var n in names)
                {
                    try
                    {
                        var id = Native.prism_registry_id(_ctx, Encoding.UTF8.GetBytes(n + "\0"));
                        if (id != 0)
                        {
                            _backend = Native.prism_registry_create(_ctx, id);
                            if (_backend != IntPtr.Zero) break;
                        }
                    }
                    catch { }
                }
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

        if (_ready)
        {
            try
            {
                var utf8 = Encoding.UTF8.GetBytes(text + "\0");
                Native.prism_backend_speak(_backend, utf8, true);
                return;
            }
            catch { _ready = false; }
        }

        try
        {
            using var synth = new SpeechSynthesizer();
            synth.SpeakAsync(text);
        }
        catch { }
    }

    public void Silence() { Text = ""; }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_backend != IntPtr.Zero) Native.prism_backend_free(_backend);
            if (_ctx != IntPtr.Zero) Native.prism_shutdown(_ctx);
        }
        base.Dispose(disposing);
    }

    private static class Native
    {
        private const string Dll = "prism.dll";
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern ulong prism_config_init();
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr prism_init(ref ulong cfg);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void prism_shutdown(IntPtr ctx);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern ulong prism_registry_id(IntPtr ctx, byte[] name);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr prism_registry_create(IntPtr ctx, ulong id);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr prism_registry_create_best(IntPtr ctx);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern void prism_backend_free(IntPtr backend);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        public static extern int prism_backend_speak(IntPtr backend, byte[] text, [MarshalAs(UnmanagedType.Bool)] bool interrupt);
    }
}
