using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Services;

/// <summary>
/// 快捷键管理器 — 管理默认和用户自定义的快捷键绑定。
/// 支持从 ISettingsService 加载用户配置，未配置时使用默认值。
/// </summary>
public sealed class ShortcutManager
{
    private readonly Dictionary<string, ShortcutConfig> _configs;
    
    public ShortcutManager()
    {
        _configs = new Dictionary<string, ShortcutConfig>();
        foreach (var cfg in ShortcutConfig.CreateDefaults())
            _configs[cfg.ActionName] = cfg;
    }
    
    public ShortcutManager(IEnumerable<ShortcutConfig> configs) : this()
    {
        if (configs == null) return;
        foreach (var cfg in configs)
        {
            if (_configs.ContainsKey(cfg.ActionName))
            {
                var existing = _configs[cfg.ActionName];
                existing.CurrentKeys = cfg.CurrentKeys;
            }
        }
    }
    
    public Keys GetShortcut(string actionName)
    {
        return _configs.TryGetValue(actionName, out var cfg) ? cfg.CurrentKeys : Keys.None;
    }
    
    public void SetShortcut(string actionName, Keys keys)
    {
        if (_configs.TryGetValue(actionName, out var cfg))
            cfg.CurrentKeys = keys;
    }
    
    public void ResetToDefaults()
    {
        foreach (var cfg in _configs.Values)
            cfg.CurrentKeys = cfg.DefaultKeys;
    }
    
    public ShortcutConfig[] GetAllConfigs() => _configs.Values.ToArray();
    
    public ShortcutConfig? GetConfig(string actionName)
    {
        return _configs.TryGetValue(actionName, out var cfg) ? cfg : null;
    }
    
    /// <summary>尝试匹配按键，返回匹配的动作名称</summary>
    public string? MatchShortcut(Keys keys)
    {
        foreach (var kvp in _configs)
        {
            if (kvp.Value.CurrentKeys == keys)
                return kvp.Key;
        }
        return null;
    }
    
    /// <summary>将当前配置导出为可序列化的字典</summary>
    public Dictionary<string, string> ExportToDictionary()
    {
        var result = new Dictionary<string, string>();
        foreach (var cfg in _configs.Values)
        {
            if (cfg.CurrentKeys != cfg.DefaultKeys)
                result[cfg.ActionName] = cfg.CurrentKeys.ToString();
        }
        return result;
    }
}