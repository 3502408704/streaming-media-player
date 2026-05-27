# 妖狐API 服务端 + 平台适配 - 设计文档

> 日期：2026-05-27  
> 目标：替换 TuneHub API (47.112.221.5:12000) 为妖狐API (api.yaohud.cn)，以 .NET Framework 4.8 构建本地服务端，客户端根据平台能力动态适配UI。

---

## 一、目标与非目标

### 目标
1. 创建 OWIN 自托管 .NET 4.8 服务端，封装妖狐API，API Key 不暴露给客户端
2. 服务端提供 `/platforms` 端点，返回每个平台的能力元数据
3. WinForms 客户端根据平台能力动态显示/隐藏UI控件（地区切换、音质选择、歌词按钮等）
4. 保留网易云音乐直连（NeteaseMusicService），不受影响
5. 平台特有参数（Apple地区、酷狗viper音质等）由客户端按平台能力适配

### 非目标
- 不修改现有播放器核心逻辑
- 不改变歌词解析、播放引擎
- 不新增MV播放、歌单浏览（可后续扩展）

---

## 二、架构

```
┌─────────────────────────────────────────────────────────┐
│  WinForms 客户端 (.NET 4.8)                              │
│                                                         │
│  MainForm ──→ MusicSourceManager                        │
│                  │                                      │
│       ┌──────────┼──────────┐                           │
│       ▼                     ▼                           │
│  ApiProxyService      NeteaseMusicService (直连网易云)    │
│       │                                                  │
│       │ HTTP (localhost:8910)                            │
└───────┼──────────────────────────────────────────────────┘
        │
┌───────┼──────────────────────────────────────────────────┐
│  OWIN 服务端 (.NET 4.8, 控制台程序)                       │
│       ▼                                                  │
│  PlatformController   MusicController                    │
│       │                  │                               │
│       └──────┬───────────┘                               │
│              ▼                                           │
│       YaohuApiService (封装各平台HTTP调用)                 │
│              │                                           │
│              ▼                                           │
│       https://api.yaohud.cn (妖狐API)                    │
│       API Key: appsettings.json (不暴露)                  │
└──────────────────────────────────────────────────────────┘
```

---

## 三、组件规格

### 3.1 服务端：OWIN 自托管 Web API

- **项目类型**：.NET Framework 4.8 控制台程序
- **依赖**：`Microsoft.Owin.Hosting`, `Microsoft.AspNet.WebApi.Owin`
- **端口**：`8910`（可配置）
- **配置**：`appsettings.json` 存放 `YaohuApiKey`
- **启动**：控制台运行，`Ctrl+C` 退出

**端点设计**：

| 方法 | 路径 | 参数 | 返回 |
|------|------|------|------|
| GET | `/api/music/platforms` | 无 | 平台能力列表 |
| GET | `/api/music/search` | `p`(平台), `w`(关键词), `page`, `n`(数量), `loc`(地区,apple用) | `{ success, data: [{id, name, singer, album, pic, duration}] }` |
| GET | `/api/music/url` | `p`, `id`, `q`(音质), `loc`(apple用) | `{ success, url }` |
| GET | `/api/music/lyric` | `p`, `id` | `{ success, data: { lyric, tlyric } }` |
| GET | `/api/music/song` | `p`, `id`, `loc`(apple用) | `{ success, data: { id, name, singer, album, pic, duration, qualities } }` |

**平台能力元数据** (`GET /platforms`)：

```json
{
  "success": true,
  "data": [
    {
      "code": "qq",
      "name": "QQ音乐",
      "supportsSearch": true,
      "supportsLyric": true,
      "supportsRegion": false,
      "supportsToplist": true,
      "qualities": ["mp3","hq","sq","hires"],
      "defaultQuality": "hq",
      "searchParams": ["keyword","page","limit"],
      "extraParams": {}
    },
    {
      "code": "apple",
      "name": "Apple Music",
      "supportsSearch": true,
      "supportsLyric": false,
      "supportsRegion": true,
      "supportsToplist": false,
      "qualities": [],
      "defaultQuality": "",
      "searchParams": ["keyword","page","limit","loc"],
      "extraParams": {
        "loc": { "values": ["cn","us","jp"], "default": "cn" }
      }
    }
  ]
}
```

### 3.2 妖狐API 映射

| 平台代码 | 妖狐API端点 | 搜索参数 | URL参数 | 歌词参数 |
|----------|------------|---------|---------|---------|
| `qq` | `/api/qqmusic/v2` | `type=so&word={kw}&per_page={n}&page={p}` | `type=url&mid={id}&size={q}` | `type=lrc&mid={id}` |
| `kg` | `/api/music/kg` | `msg={kw}&n=0&g={n}` | `msg={kw}&n={index}&quality={q}` | 不支持 |
| `kw` | `/api/music/kuwo` | `msg={kw}&g={n}` | `action=song&id={id}&size={q}` | 不支持 |
| `xmla` | `/api/music/xima` | `msg={kw}&g={n}` | `n={index}&pageId=1` | 不支持 |
| `apple` | `/api/music/apple` | `msg={kw}&g={n}&loc={loc}` | `n={index}&loc={loc}` | 不支持 |
| `qq_plus` | `/api/music/qq_plus` | `msg={kw}&g={n}` | `n={index}&size={q}` | 不支持 |

### 3.3 客户端变更

**新增文件**：
- `Models/PlatformCapability.cs` — 平台能力模型
- `Services/PlatformCapabilityService.cs` — 调用服务端获取能力

**修改文件**：
- `Services/ApiProxyService.cs` — URL 改为 `localhost:8910/api/music`，支持地区参数
- `Services/MusicSourceManager.cs` — 注册 apple、qq_plus 平台
- `Services/Strategies/` — 新增 AppleStrategy
- `Forms/MainForm.cs` — 平台切换时动态显示/隐藏地区选择、音质选择
- `Forms/MainForm.Designer.cs` — 新增地区下拉框
- `Models/SongInfo.cs` — 可选增加 `Region` 字段

---

## 四、数据流

### 用户搜索流程
1. 用户选择平台（如 Apple Music）→ MainForm 调用 `/platforms`
2. `supportsRegion=true` → 显示地区下拉框
3. 用户输入关键词 + 选择地区 → 点击搜索
4. Client → `GET /search?p=apple&w=关键词&loc=us`
5. 服务端 → `GET https://api.yaohud.cn/api/music/apple?key=xxx&msg=关键词&loc=us`
6. 返回统一格式结果 → 客户端展示

### 用户播放流程
1. 双击歌曲 → Client → `GET /url?p=apple&id=xxx&loc=us`
2. 服务端 → 妖狐API → 返回播放链接
3. 客户端播放

---

## 五、错误处理

- 妖狐API 返回非200 → 服务端返回 `{ success: false, error: "平台API异常" }`
- 搜索无结果 → `{ success: true, data: [] }`
- 网络超时（15秒）→ `{ success: false, error: "请求超时" }`
- API Key 无效 → `{ success: false, error: "API密钥无效" }`

---

## 六、测试策略

1. 服务端单元测试：验证各平台 URL 构建正确
2. 客户端集成测试：验证平台能力解析 → UI 动态显示
3. 手动测试：每个平台搜索 + 播放 + 歌词（若支持）
