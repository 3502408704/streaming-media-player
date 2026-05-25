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
        Register(new NeteaseMusicService());
        Register(new KuwoMusicService());
        Register(new KugouMusicService());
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
