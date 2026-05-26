using System.Collections.Generic;
using System.Windows.Forms;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Abstractions;

public interface ISettingsService
{
    string PlaybackQuality { get; set; }
    string DownloadQuality { get; set; }
    string DefaultPlatform { get; set; }
    
    IReadOnlyDictionary<string, Keys> ShortcutBindings { get; }
    void SetShortcut(string action, Keys keys);
    void ResetShortcuts();
    Keys GetShortcut(string action);
    ShortcutConfig[] GetAllShortcutConfigs();
    
    void Save();
    void Load();
}
