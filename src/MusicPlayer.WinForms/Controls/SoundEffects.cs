using System;
using System.Media;
using System.Reflection;

namespace MusicPlayer.WinForms.Controls;

/// <summary>自定义音效，使用嵌入的 WAV 资源文件播放。</summary>
internal static class SoundEffects
{
    private static SoundPlayer? _search;
    private static SoundPlayer? _play;
    private static SoundPlayer? _next;
    private static SoundPlayer? _prev;
    private static SoundPlayer? _download;

    static SoundEffects()
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            _search = LoadSound(asm, "MusicPlayer.WinForms.Resources.search.wav");
            _play = LoadSound(asm, "MusicPlayer.WinForms.Resources.play.wav");
            _next = LoadSound(asm, "MusicPlayer.WinForms.Resources.next.wav");
            _prev = LoadSound(asm, "MusicPlayer.WinForms.Resources.prev.wav");
            _download = LoadSound(asm, "MusicPlayer.WinForms.Resources.download.wav");
        }
        catch
        {
            // 无音效不影响功能
        }
    }

    private static SoundPlayer? LoadSound(Assembly asm, string resourceName)
    {
        try
        {
            var stream = asm.GetManifestResourceStream(resourceName);
            return stream != null ? new SoundPlayer(stream) : null;
        }
        catch
        {
            return null;
        }
    }

    public static void PlaySearch() => SafePlay(_search);
    public static void PlayPlay() => SafePlay(_play);
    public static void PlayNext() => SafePlay(_next);
    public static void PlayPrev() => SafePlay(_prev);
    public static void PlayDownload() => SafePlay(_download);

    private static void SafePlay(SoundPlayer? player)
    {
        try { player?.Play(); } catch { }
    }
}
