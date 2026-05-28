using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using MusicPlayer.WinForms.Abstractions;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Services;

/// <summary>
/// 设置服务 — 管理应用设置和快捷键绑定的持久化。
/// 存储在 %APPDATA%/MusicPlayer/settings.json。
/// </summary>
public sealed class SettingsService : ISettingsService
{
    private static readonly string SettingsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MusicPlayer");
    
    private static readonly string SettingsPath = Path.Combine(SettingsDir, "settings.json");
    
    private AppSettings _settings;
    private readonly ShortcutManager _shortcutManager;
    
    public string PlaybackQuality
    {
        get => _settings.PlaybackQuality;
        set => _settings.PlaybackQuality = value;
    }
    
    public string DownloadQuality
    {
        get => _settings.DownloadQuality;
        set => _settings.DownloadQuality = value;
    }
    
    public string DefaultPlatform
    {
        get => _settings.DefaultPlatform;
        set => _settings.DefaultPlatform = value;
    }
    
    public string AudioOutputDriver
    {
        get => _settings.AudioOutputDriver;
        set => _settings.AudioOutputDriver = value;
    }
    
    public string AsioDriverName
    {
        get => _settings.AsioDriverName;
        set => _settings.AsioDriverName = value;
    }
    
    public IReadOnlyDictionary<string, Keys> ShortcutBindings 
    { 
        get 
        {
            var dict = new Dictionary<string, Keys>();
            foreach (var cfg in _shortcutManager.GetAllConfigs())
                dict[cfg.ActionName] = cfg.CurrentKeys;
            return dict;
        }
    }
    
    public SettingsService()
    {
        _settings = new AppSettings();
        _shortcutManager = new ShortcutManager();
        Load();
    }
    
    public void SetShortcut(string action, Keys keys)
    {
        _shortcutManager.SetShortcut(action, keys);
    }
    
    public void ResetShortcuts()
    {
        _shortcutManager.ResetToDefaults();
    }
    
    public Keys GetShortcut(string action)
    {
        return _shortcutManager.GetShortcut(action);
    }
    
    public ShortcutConfig[] GetAllShortcutConfigs()
    {
        return _shortcutManager.GetAllConfigs();
    }
    
    public void Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return;
            
            var json = File.ReadAllText(SettingsPath);
            var data = JsonSerializer.Deserialize<AppSettings>(json);
            if (data == null) return;
            
            _settings = data;
            
            // 从设置中加载自定义快捷键
            if (data.Shortcuts.Count > 0)
            {
                var configs = new List<ShortcutConfig>();
                foreach (var kvp in data.Shortcuts)
                {
                    if (Enum.TryParse<Keys>(kvp.Value, out var keys))
                        configs.Add(new ShortcutConfig { ActionName = kvp.Key, CurrentKeys = keys });
                }
                
                if (configs.Count > 0)
                {
                    // 使用新的 ShortcutManager 合并配置
                    var merged = new ShortcutManager(configs);
                    // 不能直接替换，需要逐条复制
                    foreach (var cfg in merged.GetAllConfigs())
                    {
                        var existing = _shortcutManager.GetConfig(cfg.ActionName);
                        if (existing != null)
                            existing.CurrentKeys = cfg.CurrentKeys;
                    }
                }
            }
        }
        catch
        {
            // 使用默认设置
            _settings = new AppSettings();
        }
    }
    
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            _settings.Shortcuts = _shortcutManager.ExportToDictionary();
            var json = JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsPath, json);
        }
        catch { }
    }
}
