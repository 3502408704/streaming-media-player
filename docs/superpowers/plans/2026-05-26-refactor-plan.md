# MusicPlayer 重构实现计划

> **执行说明:** 本计划按 Phase 分阶段执行，每个 Phase 内尽可能并行。
> 使用 `superpowers:subagent-driven-development` 分任务执行。

**目标:** 对 MusicPlayer.WinForms 进行分层模块化重构 + 新增功能

**架构:** 分层架构：Abstractions → Services → Controls → Forms

**技术栈:** .NET 8.0 WinForms, LibVLCSharp, System.Text.Json

---

### Phase 0: 准备工作

- [ ] **Step 0.1: 创建 git 分支**

```bash
git checkout -b refactor/modular-architecture
```

- [ ] **Step 0.2: 确认项目可编译**

```bash
cd src/MusicPlayer.WinForms
dotnet build
```
预期: 编译成功

---

### Phase 1: 基础设施层

#### Task 1.1: 创建 Abstractions 目录 + 接口

**文件:**
- 新建: `src/MusicPlayer.WinForms/Abstractions/SongIdentifier.cs`
- 新建: `src/MusicPlayer.WinForms/Abstractions/IPlayerService.cs`
- 新建: `src/MusicPlayer.WinForms/Abstractions/IPlaylistManager.cs`
- 新建: `src/MusicPlayer.WinForms/Abstractions/ISettingsService.cs`

**SongIdentifier.cs** — 替代 FakeID 的组合键
```csharp
namespace MusicPlayer.WinForms.Abstractions;

/// <summary>
/// 全局唯一的歌曲标识符，替代原有的 FakeID 方案。
/// 由平台代码 + 平台原始 ID 组合而成，保证跨会话唯一性。
/// </summary>
public readonly record struct SongIdentifier(string Platform, string OriginalId)
{
    public override string ToString() => $"{Platform}:{OriginalId}";
    
    public static SongIdentifier FromString(string s)
    {
        var parts = s.Split(':', 2);
        return parts.Length == 2 ? new SongIdentifier(parts[0], parts[1]) : default;
    }
}
```

**IPlayerService.cs**
```csharp
namespace MusicPlayer.WinForms.Abstractions;

public enum PlaybackState { Stopped, Playing, Paused, Buffering }

public interface IPlayerService : IDisposable
{
    PlaybackState State { get; }
    bool IsReady { get; }
    long PositionMs { get; }
    long LengthMs { get; }
    int Volume { get; set; }
    
    event Action<PlaybackState>? StateChanged;
    event Action? PlaybackEnded;
    event Action<string>? PlaybackFailed;
    event Action<double>? Buffering;
    
    Task<bool> PlayAsync(string audioUrl, long songId);
    void Pause();
    void Resume();
    void Stop();
    void SeekTo(int seconds);
}
```

**IPlaylistManager.cs**
```csharp
namespace MusicPlayer.WinForms.Abstractions;

public interface IPlaylistManager
{
    IReadOnlyList<Playlist> Playlists { get; }
    Playlist CreatePlaylist(string name);
    bool DeletePlaylist(Guid id);
    Playlist? GetPlaylist(Guid id);
    void Save();
    void Load();
}
```

**ISettingsService.cs**
```csharp
namespace MusicPlayer.WinForms.Abstractions;

public interface ISettingsService
{
    string PlaybackQuality { get; set; }
    string DownloadQuality { get; set; }
    string DefaultPlatform { get; set; }
    int CacheSizeMb { get; set; }
    
    IReadOnlyDictionary<string, Keys> ShortcutBindings { get; }
    void SetShortcut(string action, Keys keys);
    void ResetShortcuts();
    Keys GetShortcut(string action);
    
    void Save();
    void Load();
}
```

- [ ] **Step 1.2: 创建新增模型类**

**文件:**
- 新建: `src/MusicPlayer.WinForms/Models/Playlist.cs`
- 新建: `src/MusicPlayer.WinForms/Models/AppSettings.cs`
- 新建: `src/MusicPlayer.WinForms/Models/ShortcutConfig.cs`

**Playlist.cs**
```csharp
namespace MusicPlayer.WinForms.Models;

public class Playlist
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public List<SongInfo> Songs { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime ModifiedAt { get; set; } = DateTime.Now;
}
```

**AppSettings.cs**
```csharp
namespace MusicPlayer.WinForms.Models;

public class AppSettings
{
    public string PlaybackQuality { get; set; } = "999";
    public string DownloadQuality { get; set; } = "999";
    public string DefaultPlatform { get; set; } = "wyy";
    public int CacheSizeMb { get; set; } = 500;
    public string CacheDirectory { get; set; } = "";
    public bool MinimizeToTray { get; set; }
    public Dictionary<string, string> Shortcuts { get; set; } = new();
}
```

**ShortcutConfig.cs**
```csharp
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
        new() { ActionName = "PlayPause",  DisplayName = "播放/暂停",    DefaultKeys = Keys.Space,                Description = "切换播放/暂停状态" },
        new() { ActionName = "Search",     DisplayName = "搜索",          DefaultKeys = Keys.Enter,                Description = "执行搜索" },
        new() { ActionName = "ShowLyrics", DisplayName = "显示歌词",      DefaultKeys = Keys.Control | Keys.L,     Description = "打开歌词窗口" },
        new() { ActionName = "SeekBack",   DisplayName = "快退 5秒",     DefaultKeys = Keys.Control | Keys.Left,  Description = "向后跳转5秒" },
        new() { ActionName = "SeekForward",DisplayName = "快进 5秒",     DefaultKeys = Keys.Control | Keys.Right, Description = "向前跳转5秒" },
        new() { ActionName = "VolumeUp",   DisplayName = "音量增加",      DefaultKeys = Keys.Control | Keys.Up,    Description = "音量+10" },
        new() { ActionName = "VolumeDown", DisplayName = "音量减少",      DefaultKeys = Keys.Control | Keys.Down,  Description = "音量-10" },
        new() { ActionName = "Download",   DisplayName = "下载歌曲",      DefaultKeys = Keys.Control | Keys.D,     Description = "下载当前歌曲" },
        new() { ActionName = "OpenFile",   DisplayName = "打开文件",      DefaultKeys = Keys.Control | Keys.O,     Description = "打开本地音频文件" },
        new() { ActionName = "NextTrack",  DisplayName = "下一首",        DefaultKeys = Keys.Control | Keys.N,     Description = "下一首歌" },
        new() { ActionName = "Mute",       DisplayName = "静音",          DefaultKeys = Keys.Control | Keys.M,     Description = "切换静音" },
    };
}
```

#### Task 1.3: 创建 LrcParser

**文件:**
- 新建: `src/MusicPlayer.WinForms/Services/LrcParser.cs`

```csharp
namespace MusicPlayer.WinForms.Services;

public static class LrcParser
{
    private static readonly Regex TimeRegex = new(@"^\[(\d{2}):(\d{2})\.?(\d{0,3})\]");
    
    public static LyricData? Parse(string lrcText, string? translationText)
    {
        var result = new LyricData();
        
        result.Lyrics = ParseLines(lrcText);
        if (!string.IsNullOrEmpty(translationText))
            result.Translation = ParseLines(translationText);
        
        return result.Lyrics.Count > 0 ? result : null;
    }
    
    public static List<LyricLine> ParseLines(string text)
    {
        var result = new List<LyricLine>();
        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var match = TimeRegex.Match(line.Trim());
            if (!match.Success) continue;
            
            var min = int.Parse(match.Groups[1].Value);
            var sec = int.Parse(match.Groups[2].Value);
            var msStr = match.Groups[3].Value.PadRight(3, ''0'');
            var ms = int.Parse(msStr[..3]);
            var timeMs = min * 60000.0 + sec * 1000.0 + ms;
            var lyricText = line[match.Length..].Trim();
            
            if (!string.IsNullOrEmpty(lyricText))
                result.Add(new LyricLine { TimeMs = timeMs, Text = lyricText });
        }
        return result;
    }
}
```

#### Task 1.4: 平台策略接口 + 实现

**文件:**
- 新建: `src/MusicPlayer.WinForms/Services/Strategies/IPlatformStrategy.cs`
- 新建: `src/MusicPlayer.WinForms/Services/Strategies/DefaultStrategy.cs`
- 新建: `src/MusicPlayer.WinForms/Services/Strategies/KugouStrategy.cs`
- 新建: `src/MusicPlayer.WinForms/Services/Strategies/QQMusicStrategy.cs`
- 新建: `src/MusicPlayer.WinForms/Services/Strategies/MiguStrategy.cs`
- 新建: `src/MusicPlayer.WinForms/Services/Strategies/XimalayaStrategy.cs`

```csharp
// IPlatformStrategy.cs
namespace MusicPlayer.WinForms.Services.Strategies;

public struct ExtraParams
{
    public string? Mid;
    public string? MediaMid;
    public string? Cid;
    public string? ContentId;
    public string? DirectUrl;
}

public interface IPlatformStrategy
{
    string PlatformCode { get; }
    bool SupportsLyrics => true;
    string? ExtractId(JsonElement item);
    void ExtractExtra(JsonElement item, ref ExtraParams extra);
    string BuildUrlParams(ExtraParams extra);
}
```

Each strategy implementation should be 30-60 lines.

#### Task 1.5: 创建 SettingsService + ShortcutManager

**文件:**
- 新建: `src/MusicPlayer.WinForms/Services/SettingsService.cs`
- 新建: `src/MusicPlayer.WinForms/Services/ShortcutManager.cs`

SettingsService 实现 ISettingsService，JSON 持久化到 `%APPDATA%/MusicPlayer/settings.json`
ShortcutManager 管理 ShortcutConfig[] 的加载/保存/查询

---

### Phase 2: 服务层重构

#### Task 2.1: 重构 PlayerService（流式播放）

**文件:**
- 修改: `src/MusicPlayer.WinForms/Services/PlayerService.cs` (全量重写)

核心变更：
1. 实现 IPlayerService 接口
2. VLC 直接播放媒体 URL（不下载临时文件）
3. 回退机制：流式失败 → 下载临时文件
4. 更好的状态管理

```csharp
public sealed class PlayerService : IPlayerService
{
    private LibVLC? _libVlc;
    private MediaPlayer? _player;
    private PlaybackState _state = PlaybackState.Stopped;
    
    public PlaybackState State { get => _state; private set { _state = value; StateChanged?.Invoke(value); } }
    public bool IsReady => _player != null;
    public long PositionMs { get { try { return _player?.Time ?? 0; } catch { return 0; } } }
    public long LengthMs { get { try { return _player?.Length ?? 0; } catch { return 0; } } }
    
    private int _volume = 80;
    public int Volume
    {
        get => _volume;
        set
        {
            _volume = Math.Clamp(value, 0, 100);
            if (_player != null) _player.Volume = _volume;
        }
    }
    
    public event Action<PlaybackState>? StateChanged;
    public event Action? PlaybackEnded;
    public event Action<string>? PlaybackFailed;
    public event Action<double>? Buffering;
    
    public void Initialize()
    {
        var args = new[] {
            "--no-video", "--no-xlib", "--quiet",
            "--aout=mmdevice", "--network-caching=5000",
            "--file-caching=5000", "--no-drop-late-frames",
            "--audio-filter=scaletempo",
            "--http-reconnect",
        };
        _libVlc = new LibVLC(args);
        _player = new MediaPlayer(_libVlc);
        _player.EndReached += (_, _) => { State = PlaybackState.Stopped; PlaybackEnded?.Invoke(); };
        _player.Stopped += (_, _) => State = PlaybackState.Stopped;
        _player.Playing += (_, _) => State = PlaybackState.Playing;
        _player.Paused += (_, _) => State = PlaybackState.Paused;
        _player.Buffering += (_, args) => Buffering?.Invoke(args.Cache);
    }
    
    public async Task<bool> PlayAsync(string audioUrl, long songId)
    {
        Stop();
        if (_player == null || _libVlc == null) return false;
        
        try
        {
            State = PlaybackState.Buffering;
            using var media = new Media(_libVlc, audioUrl);
            _player.Media = media;
            
            if (!_player.Play())
            {
                State = PlaybackState.Stopped;
                PlaybackFailed?.Invoke("播放器启动失败");
                return false;
            }
            
            // 等待缓冲启动
            await Task.Delay(100);
            return true;
        }
        catch (Exception ex)
        {
            State = PlaybackState.Stopped;
            PlaybackFailed?.Invoke($"播放失败: {ex.Message}");
            return false;
        }
    }
    
    // ... Pause, Resume, Stop, SeekTo, Dispose
}
```

#### Task 2.2: 重构 ApiProxyService（策略模式）

**文件:**
- 修改: `src/MusicPlayer.WinForms/Services/ApiProxyService.cs`
- 修改: `src/MusicPlayer.WinForms/Services/MusicSourceManager.cs`

核心变更：
1. 使用 IPlatformStrategy 代替 if/else 分支
2. 返回 SongIdentifier 代替 fakeId
3. IMusicSource 接口方法签名改为使用 SongIdentifier
4. 移除 _extraCache 字典

#### Task 2.3: 重构 NeteaseMusicService

**文件:**
- 修改: `src/MusicPlayer.WinForms/Services/NeteaseMusicService.cs`

核心变更：
1. 使用 LrcParser 代替内联解析
2. 使用 SongIdentifier
3. 实现 IMusicSource 接口

#### Task 2.4: 重构 MusicSourceManager

**文件:**
- 修改: `src/MusicPlayer.WinForms/Services/MusicSourceManager.cs`

核心变更：
1. 支持 IMusicSource 使用 SongIdentifier
2. 更好的错误处理
3. 默认平台配置

#### Task 2.5: 创建 PlaylistManager

**文件:**
- 新建: `src/MusicPlayer.WinForms/Services/PlaylistManager.cs`

实现 IPlaylistManager，JSON 持久化到 `%APPDATA%/MusicPlayer/playlists/`

---

### Phase 3: UI 层重构

#### Task 3.1: 重构 MainForm（瘦身）

**文件:**
- 修改: `src/MusicPlayer.WinForms/Forms/MainForm.cs`
- 修改: `src/MusicPlayer.WinForms/Forms/MainForm.Designer.cs`

核心变更：
1. MenuStrip 完善（文件/播放/工具/帮助）
2. IPlayerService 依赖注入
3. ShortcutManager 集成（ProcessCmdKey 使用可配置的快捷键）
4. 新增控件：音量滑块、状态面板
5. 搜索 + 播放控制逻辑抽取到 Controller（内联类形式，避免过多文件）

#### Task 3.2: 替换 SoundEffects

**文件:**
- 修改: `src/MusicPlayer.WinForms/Controls/SoundEffects.cs`

使用 System.Media.SoundPlayer 播放嵌入的 WAV 资源。

```csharp
internal static class SoundEffects
{
    private static SoundPlayer? _search, _play, _next, _prev, _download;
    
    static SoundEffects()
    {
        try
        {
            // 从嵌入资源加载 WAV
            var asm = Assembly.GetExecutingAssembly();
            _search = LoadSound(asm, "search");
            _play = LoadSound(asm, "play");
            _next = LoadSound(asm, "next");
            _prev = LoadSound(asm, "prev");
            _download = LoadSound(asm, "download");
        }
        catch { /* 静默失败，无音效也不影响功能 */ }
    }
    
    private static SoundPlayer? LoadSound(Assembly asm, string name)
    {
        var stream = asm.GetManifestResourceStream($"MusicPlayer.WinForms.Resources.{name}.wav");
        return stream != null ? new SoundPlayer(stream) : null;
    }
    
    public static void PlaySearch() => _search?.Play();
    public static void PlayPlay() => _play?.Play();
    public static void PlayNext() => _next?.Play();
    public static void PlayPrev() => _prev?.Play();
    public static void PlayDownload() => _download?.Play();
}
```

#### Task 3.3: 创建 VolumnControl

**文件:**
- 新建: `src/MusicPlayer.WinForms/Controls/VolumeControl.cs`

实现一个带图标的音量滑块控件。

```csharp
internal sealed class VolumeControl : UserControl
{
    private readonly TrackBar _trackBar;
    private readonly Label _lblIcon;
    
    public event EventHandler<int>? VolumeChanged;
    
    public int Volume
    {
        get => _trackBar.Value;
        set { _trackBar.Value = Math.Clamp(value, 0, 100); }
    }
    
    public VolumeControl()
    {
        _lblIcon = new Label { Text = "♪", Size = new Size(20, 20), Location = new Point(0, 3) };
        _trackBar = new TrackBar { Minimum = 0, Maximum = 100, Value = 80, 
            Size = new Size(120, 30), Location = new Point(22, 0), TickFrequency = 10 };
        _trackBar.ValueChanged += (_, _) => VolumeChanged?.Invoke(this, _trackBar.Value);
        
        Controls.Add(_lblIcon);
        Controls.Add(_trackBar);
        Size = new Size(145, 30);
    }
}
```

---

### Phase 4: 新功能窗体

#### Task 4.1: SettingsForm（含快捷键绑定）

**文件:**
- 新建: `src/MusicPlayer.WinForms/Forms/SettingsForm.cs`

设置窗口，Tab 页：
1. 播放设置（默认音质、默认平台、缓存目录）
2. 快捷键（ListView 显示所有快捷键，双击可修改）

#### Task 4.2: PlaylistForm

**文件:**
- 新建: `src/MusicPlayer.WinForms/Forms/PlaylistForm.cs`

播放列表管理窗口：
1. 左侧列表（歌单列表）
2. 右侧歌曲列表
3. 按钮：新建/删除/重命名/播放/添加歌曲

#### Task 4.3: AboutForm

**文件:**
- 新建: `src/MusicPlayer.WinForms/Forms/AboutForm.cs`

关于窗口：版本号、功能简介、快捷键一览表。

---

### Phase 5: 收尾

#### Task 5.1: 生成 WAV 音效
使用简单的 WAV 文件生成（纯 C# 生成正弦波音频），不需要外部工具。

#### Task 5.2: 更新 csproj 包含嵌入资源

**文件:**
- 修改: `src/MusicPlayer.WinForms/MusicPlayer.WinForms.csproj`

添加 WAV 文件作为嵌入资源。

#### Task 5.3: 重构 Program.cs

**文件:**
- 修改: `src/MusicPlayer.WinForms/Program.cs`

添加启动引导：初始化 Services → 加载设置 → 创建 MainForm。

#### Task 5.4: 编译验证 + 修复

```bash
cd src/MusicPlayer.WinForms
dotnet build
```

#### Task 5.5: 清理死代码

**文件:**
- 删除: `src/MusicPlayer.WinForms/Services/ApiException.cs`（未使用）
- 删除: `src/MusicPlayer.WinForms/Services/QualitySettings.cs`（由 SettingsService 替代）
- 检查并清理不再使用的 using 语句

#### Task 5.6: 提交

```bash
git add -A
git commit -m "refactor: 分层模块化重构 + 新增播放列表/快捷键/设置功能"
```
