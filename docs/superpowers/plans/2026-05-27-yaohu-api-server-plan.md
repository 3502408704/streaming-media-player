# 妖狐API 服务端 + 平台适配 - 实现计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task.

**Goal:** .NET 4.8 OWIN服务端封装妖狐API，客户端根据平台能力动态适配UI

**Architecture:** OWIN自托管WebAPI (localhost:8910) -> 妖狐API；客户端通过 /platforms 获取能力元数据，动态显隐UI控件

**Tech Stack:** .NET Framework 4.8, OWIN, Web API, WinForms

---

## Task 1: 创建服务端项目骨架
- 删除之前.NET9项目，创建.NET 4.8控制台项目目录
- 编写 .csproj (引用 Microsoft.AspNet.WebApi.Owin 5.3.0, Microsoft.Owin.Hosting 4.2.2, Newtonsoft.Json 13.0.3, System.Text.Json 8.0.5)
- 编写 appsettings.json (YaohuApi.BaseUrl/ApiKey/TimeoutSeconds, Server.Port=8910)
- 编写 Configuration/YaohuSettings.cs (AppConfig/YaohuSettings/ServerSettings)
- 编写 Startup.cs (OWIN + HttpConfiguration, MapHttpAttributeRoutes)
- 编写 Program.cs (读取配置, WebApp.Start, 控制台阻塞)
- dotnet build 验证

## Task 2: 创建服务端数据模型
- Models/PlatformInfo.cs (PlatformInfo + ExtraParamDef)
- Models/ApiModels.cs (ApiResponse<T>, SongItem, UrlResult, LyricResult)
- dotnet build

## Task 3: 创建 PlatformRegistry (平台能力注册表)
- Services/PlatformRegistry.cs: 静态注册 qq/kg/kw/xmla/apple/qq_plus 六个平台
- 每个平台定义: SupportsLyric, SupportsRegion, Qualities, DefaultQuality, SearchParams, ExtraParams
- apple: SupportsRegion=true, ExtraParams.loc = [cn,us,jp]
- dotnet build

## Task 4: 创建 YaohuApiService (妖狐API HTTP封装)
- Services/YaohuApiService.cs
- SearchAsync/GetUrlAsync/GetLyricAsync 按平台路由到私有方法
- QQ: /api/qqmusic/v2 (type=so/url/lrc)
- KG: /api/music/kg (msg/n/g/quality)
- KW: /api/music/kuwo (msg/g/action=song/size)
- 喜马拉雅: /api/music/xima (msg/g/n/pageId)
- Apple: /api/music/apple (msg/g/loc)
- QQPlus: /api/music/qq_plus (msg/g/n/size)
- 统一的JSON解析辅助方法 (GetStr/GetStrOrNum/GetInt/IsSuccess/GetError)
- dotnet build

## Task 5: 创建 Controllers
- Controllers/PlatformController.cs: GET /api/music/platforms
- Controllers/MusicController.cs: GET /api/music/search, url, lyric, song
- 每个端点: 参数校验 -> PlatformRegistry检查 -> YaohuApiService调用 -> JSON返回
- dotnet build

## Task 6: 客户端 - 新建模型和策略
- Models/PlatformCapability.cs (PlatformCapability, ExtraParamDef, PlatformListResponse)
- Services/Strategies/AppleStrategy.cs
- Services/Strategies/QQPlusStrategy.cs
- dotnet build --framework net48

## Task 7: 客户端 - 修改 MusicSourceManager
- 保留 NeteaseMusicService 直连
- 注册平台: qq(DefaultStrategy), kg(KugouStrategy), kw(DefaultStrategy), xmla(XimalayaStrategy), apple(AppleStrategy), qq_plus(QQPlusStrategy)
- 移除 mg(咪咕)
- dotnet build --framework net48

## Task 8: 客户端 - 修改 ApiProxyService
- BaseUrl 改为 http://localhost:8910/api/music
- 添加 CurrentRegion 属性
- Search/GetUrl 拼接 loc 参数
- GetSongUrlAsync 移除旧的 qq/mg stream 特殊处理
- dotnet build --framework net48

## Task 9: 客户端 - 修改 MainForm (动态UI适配)
- MainForm.Designer.cs: 添加 cboRegion + lblRegion
- MainForm.cs: 添加 _capabilities 字典, LoadCapability/ApplyCapability 方法
- UpdateSourceLabel: 切换平台时调用 LoadCapability
- ApplyCapability: supportsRegion -> 显示/隐藏地区下拉; supportsLyric -> 显示/隐藏歌词按钮
- cboRegion.SelectedIndexChanged: 设置 ApiProxyService.CurrentRegion
- dotnet build --framework net48

## Task 10: 端到端验证
- 构建服务端 + 客户端
- 启动服务端，curl 测试 /platforms
- 确认 0 errors
