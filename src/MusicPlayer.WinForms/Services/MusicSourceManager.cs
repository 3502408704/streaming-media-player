using System;
using System.Collections.Generic;
using System.Linq;
using MusicPlayer.WinForms.Services.Strategies;

namespace MusicPlayer.WinForms.Services;

/// <summary>
/// 音乐源管理器 — 注册和管理所有音乐平台服务。
/// 使用 IPlatformStrategy 为每个平台创建对应的 ApiProxyService。
/// </summary>
public sealed class MusicSourceManager : IDisposable
{
    private readonly Dictionary<string, IMusicSource> _sources = new();
    private readonly List<IDisposable> _disposables = new();

    public MusicSourceManager()
    {
        RegisterProxy(new DefaultStrategy("wyy", "网易云音乐"));
        RegisterProxy(new DefaultStrategy("kw", "酷我音乐"));
        RegisterProxy(new KugouStrategy());
        RegisterProxy(new QQMusicStrategy());
        RegisterProxy(new MiguStrategy());
        RegisterProxy(new XimalayaStrategy());
    }

    private void RegisterProxy(IPlatformStrategy strategy)
    {
        var service = new ApiProxyService(strategy);
        _sources[service.Code] = service;
        _disposables.Add(service);
    }

    public void Register(IMusicSource source)
    {
        _sources[source.Code] = source;
    }

    public IMusicSource? GetSource(string code)
    {
        return _sources.TryGetValue(code, out var source) ? source : null;
    }

    public IReadOnlyList<IMusicSource> GetAllSources() => _sources.Values.ToList();

    public IEnumerable<KeyValuePair<string, string>> GetSourceList()
    {
        return _sources.Values.Select(s =>
            new KeyValuePair<string, string>(s.Code, s.Name));
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
            disposable.Dispose();
        _sources.Clear();
        _disposables.Clear();
    }
}
