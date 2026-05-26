# MusicPlayer 重构设计方案（修订版）

## 概述
对现有 MusicPlayer.WinForms 进行分层模块化重构，解决架构问题并新增功能。

## 当前架构问题（摘要）
1. **ApiProxyService 上帝类** — 6 平台的差异化逻辑耦合在同一类中
2. **FakeID 黑魔法** — `GetHashCode()` 假 ID 导致碰撞、跨会话失效
3. **PlayerService 临时文件** — 下载到磁盘再播放，浪费 IO、增加延迟
4. **MainForm 上帝类** — UI + 搜索 + 播放 + 下载 + 快捷键全部耦合
5. **歌词解析重复** — `NeteaseMusicService` 和 `ApiProxyService` 各有一套
6. **无依赖注入** — 硬编码 `new` 实例化
7. **HttpClient 重复创建** — 违反 Socket 复用
8. **空 catch 吞噬异常** — 诊断困难
9. **Console.Beep 音效** — 体验差
10. **死代码 (ApiException)** — 定义但未使用

## 目标架构

```
MusicPlayer.WinForms/
├── Abstractions/           ← 接口与抽象
│   ├── IMusicSource.cs     (保留，补全)
│   ├── IPlayerService.cs   (新增)
│   ├── IPlaylistManager.cs (新增)
│   └── ISettingsService.cs (新增)
├── Models/                 ← 数据模型
│   ├── SongInfo.cs         (保留)
│   ├── SearchResult.cs     (保留)
│   ├── LyricData.cs        (保留)
│   ├── Playlist.cs         (新增)
│   ├── AppSettings.cs      (新增)
│   └── ShortcutConfig.cs   (新增)
├── Services/               ← 业务服务
│   ├── PlayerService.cs    (重构: 流式播放)
│   ├── MusicSourceManager.cs(重构)
│   ├── NeteaseMusicService.cs(重构: 使用LrcParser)
│   ├── ApiProxyService.cs  (重构: 策略模式去分支)
│   ├── LrcParser.cs        (新增: 统一歌词解析)
│   ├── PlaylistManager.cs  (新增)
│   ├── SettingsService.cs  (新增)
│   └── ShortcutManager.cs  (新增)
├── Services/Strategies/    ← 平台策略
│   ├── IPlatformStrategy.cs    (新增)
│   └── *Strategy.cs            (每个平台一个)
├── Controls/               ← 自定义控件
│   ├── LyricAnnouncer.cs  (保留)
│   ├── SoundEffects.cs    (重构: WAV资源)
│   └── VolumeControl.cs   (新增)
├── Forms/                  ← UI 窗体
│   ├── MainForm.cs        (重构: 瘦身, 快捷键系统)
│   ├── MainForm.Designer.cs(重构)
│   ├── LyricsForm.cs      (保留)
│   ├── DownloadForm.cs    (保留)
│   ├── DownloadManagerForm.cs(保留)
│   ├── SettingsForm.cs    (新增: 含快捷键绑定)
│   ├── PlaylistForm.cs    (新增)
│   └── AboutForm.cs       (新增)
├── Resources/              ← WAV 音效资源
│   ├── search.wav
│   ├── play.wav
│   ├── next.wav
│   ├── prev.wav
│   └── download.wav
└── Program.cs              (重构: DI引导)

## 关键变更

### 1. 移除 FakeID，改用组合键
```csharp
public record SongIdentifier(string Platform, string OriginalId);
```
IMusicSource 方法统一使用 SongIdentifier。

### 2. 平台策略模式
```csharp
interface IPlatformStrategy {
    string? ExtractId(JsonElement item);
    void ExtractExtra(JsonElement item, ref ExtraParams extra);
}
```

### 3. PlayerService 流式播放
VLC 直接播流 URL，去掉临时文件下载。
回退机制：流式播放失败则自动降级为下载播放。

### 4. LrcParser 统一静态工具类

### 5. MainForm 瘦身
抽取 PlaybackController 处理播放逻辑，SearchController 处理搜索。

### 6. 快捷键系统
- 默认快捷键: Space(暂停), Ctrl+←/→(快退/快进), Ctrl+↑/↓(音量), Enter(搜索), Ctrl+Enter(歌词), Ctrl+D(下载), Ctrl+O(打开播放列表)
- ShortcutManager 管理键绑定，JSON 持久化
- SettingsForm 提供快捷键自定义 UI

## 新增功能
1. **播放列表管理** — 新建/保存/加载/播放/删除歌单
2. **设置对话框** — 音质/缓存/默认平台 + 快捷键绑定
3. **自定义快捷键** — 默认方案 + 用户可修改
4. **关于对话框** — 版本/快捷键一览
5. **音量滑块** — 可视化音量控制
6. **播放历史** — 最近播放（内存中）
7. **WAV 音效** — 替代 Console.Beep
8. **菜单完善** — 文件(播放列表/退出) → 播放(控制) → 工具(设置/下载) → 帮助(关于/快捷键)

## 实现步骤

### Phase 1: 基础设施
- LrcParser 工具类
- SongIdentifier 记录类型
- IPlatformStrategy 接口 + 各平台策略实现
- IPlayerService 接口
- 基础模型类 (Playlist, AppSettings, ShortcutConfig)

### Phase 2: 服务重构
- PlayerService 流式播放改造
- ApiProxyService 策略模式重构
- NeteaseMusicService 使用 LrcParser
- MusicSourceManager 使用 SongIdentifier

### Phase 3: UI 拆分
- MainForm 瘦身 + 快捷键系统
- 控制器抽取

### Phase 4: 新功能
- SettingsForm (含快捷键绑定)
- PlaylistForm + PlaylistManager
- AboutForm
- VolumeControl

### Phase 5: 收尾
- WAV 音效集成
- Menu 完善
- 清理死代码
