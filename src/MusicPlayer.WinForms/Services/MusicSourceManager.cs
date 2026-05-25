using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Services;

public class MusicSourceManager
{
    private readonly Dictionary<string, IMusicSource> _sources = new();

    public MusicSourceManager()
    {
        // 通过统一 API 代理接入 6 个平台
        Register(new ApiProxyService("wyy", "网易云音乐"));
        Register(new ApiProxyService("qq", "QQ音乐"));
        Register(new ApiProxyService("kg", "酷狗音乐"));
        Register(new ApiProxyService("kw", "酷我音乐"));
        Register(new ApiProxyService("mg", "咪咕音乐"));
        Register(new ApiProxyService("xmla", "喜马拉雅"));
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
        foreach (var source in _sources.Values)
        {
            if (source is System.IDisposable disposable)
                disposable.Dispose();
        }
        _sources.Clear();
    }
}