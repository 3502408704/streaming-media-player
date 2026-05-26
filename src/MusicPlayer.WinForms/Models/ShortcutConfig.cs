using System.Windows.Forms;

namespace MusicPlayer.WinForms.Models;

public class ShortcutConfig
{
    public string ActionName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public Keys DefaultKeys { get; set; }
    public Keys CurrentKeys { get; set; }
    public string Description { get; set; } = "";
    
    public static readonly ShortcutConfig[] Defaults = 
    {
        new() { ActionName = "PlayPause",  DisplayName = "播放/暂停",    DefaultKeys = Keys.Space,                CurrentKeys = Keys.Space,                Description = "切换播放/暂停状态" },
        new() { ActionName = "Search",     DisplayName = "搜索",          DefaultKeys = Keys.Enter,                CurrentKeys = Keys.Enter,                Description = "执行搜索" },
        new() { ActionName = "ShowLyrics", DisplayName = "显示歌词",      DefaultKeys = Keys.Control | Keys.L,     CurrentKeys = Keys.Control | Keys.L,     Description = "打开歌词窗口" },
        new() { ActionName = "SeekBack",   DisplayName = "快退 5秒",     DefaultKeys = Keys.Control | Keys.Left,  CurrentKeys = Keys.Control | Keys.Left,  Description = "向后跳转5秒" },
        new() { ActionName = "SeekForward",DisplayName = "快进 5秒",     DefaultKeys = Keys.Control | Keys.Right, CurrentKeys = Keys.Control | Keys.Right, Description = "向前跳转5秒" },
        new() { ActionName = "VolumeUp",   DisplayName = "音量增加",      DefaultKeys = Keys.Control | Keys.Up,    CurrentKeys = Keys.Control | Keys.Up,    Description = "音量+10" },
        new() { ActionName = "VolumeDown", DisplayName = "音量减少",      DefaultKeys = Keys.Control | Keys.Down,  CurrentKeys = Keys.Control | Keys.Down,  Description = "音量-10" },
        new() { ActionName = "Download",   DisplayName = "下载歌曲",      DefaultKeys = Keys.Control | Keys.D,     CurrentKeys = Keys.Control | Keys.D,     Description = "下载当前歌曲" },
        new() { ActionName = "OpenFile",   DisplayName = "打开文件",      DefaultKeys = Keys.Control | Keys.O,     CurrentKeys = Keys.Control | Keys.O,     Description = "打开本地音频文件" },
        new() { ActionName = "NextTrack",  DisplayName = "下一首",        DefaultKeys = Keys.Control | Keys.N,     CurrentKeys = Keys.Control | Keys.N,     Description = "下一首歌" },
        new() { ActionName = "Mute",       DisplayName = "静音",          DefaultKeys = Keys.Control | Keys.M,     CurrentKeys = Keys.Control | Keys.M,     Description = "切换静音" },
    };
    
    public static ShortcutConfig[] CreateDefaults()
    {
        return new[]
        {
            new ShortcutConfig { ActionName = "PlayPause",  DisplayName = "播放/暂停",    DefaultKeys = Keys.Space,                CurrentKeys = Keys.Space,                Description = "切换播放/暂停状态" },
            new ShortcutConfig { ActionName = "Search",     DisplayName = "搜索",          DefaultKeys = Keys.Enter,                CurrentKeys = Keys.Enter,                Description = "执行搜索" },
            new ShortcutConfig { ActionName = "ShowLyrics", DisplayName = "显示歌词",      DefaultKeys = Keys.Control | Keys.L,     CurrentKeys = Keys.Control | Keys.L,     Description = "打开歌词窗口" },
            new ShortcutConfig { ActionName = "SeekBack",   DisplayName = "快退 5秒",     DefaultKeys = Keys.Control | Keys.Left,  CurrentKeys = Keys.Control | Keys.Left,  Description = "向后跳转5秒" },
            new ShortcutConfig { ActionName = "SeekForward",DisplayName = "快进 5秒",     DefaultKeys = Keys.Control | Keys.Right, CurrentKeys = Keys.Control | Keys.Right, Description = "向前跳转5秒" },
            new ShortcutConfig { ActionName = "VolumeUp",   DisplayName = "音量增加",      DefaultKeys = Keys.Control | Keys.Up,    CurrentKeys = Keys.Control | Keys.Up,    Description = "音量+10" },
            new ShortcutConfig { ActionName = "VolumeDown", DisplayName = "音量减少",      DefaultKeys = Keys.Control | Keys.Down,  CurrentKeys = Keys.Control | Keys.Down,  Description = "音量-10" },
            new ShortcutConfig { ActionName = "Download",   DisplayName = "下载歌曲",      DefaultKeys = Keys.Control | Keys.D,     CurrentKeys = Keys.Control | Keys.D,     Description = "下载当前歌曲" },
            new ShortcutConfig { ActionName = "OpenFile",   DisplayName = "打开文件",      DefaultKeys = Keys.Control | Keys.O,     CurrentKeys = Keys.Control | Keys.O,     Description = "打开本地音频文件" },
            new ShortcutConfig { ActionName = "NextTrack",  DisplayName = "下一首",        DefaultKeys = Keys.Control | Keys.N,     CurrentKeys = Keys.Control | Keys.N,     Description = "下一首歌" },
            new ShortcutConfig { ActionName = "Mute",       DisplayName = "静音",          DefaultKeys = Keys.Control | Keys.M,     CurrentKeys = Keys.Control | Keys.M,     Description = "切换静音" },
        };
    }
}