using System;
using System.Threading.Tasks;
using System.Windows.Forms;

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
    
    void Initialize();
    Task<bool> PlayAsync(string audioUrl, long songId);
    void Pause();
    void Resume();
    void Stop();
    void SeekTo(int seconds);
}
