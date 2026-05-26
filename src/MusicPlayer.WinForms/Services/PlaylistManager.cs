using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using MusicPlayer.WinForms.Abstractions;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Services;

/// <summary>
/// 播放列表管理器 — 歌单的创建、删除、增删歌曲、持久化。
/// 存储在 %APPDATA%/MusicPlayer/playlists/ 目录下。
/// </summary>
public sealed class PlaylistManager : IPlaylistManager
{
    private static readonly string PlaylistsDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MusicPlayer", "playlists");

    private readonly List<Playlist> _playlists = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public IReadOnlyList<Playlist> Playlists => _playlists;

    public PlaylistManager()
    {
        Load();
    }

    public Playlist CreatePlaylist(string name)
    {
        var playlist = new Playlist
        {
            Id = Guid.NewGuid(),
            Name = name,
            CreatedAt = DateTime.Now,
            ModifiedAt = DateTime.Now,
        };
        _playlists.Add(playlist);
        Save();
        return playlist;
    }

    public bool DeletePlaylist(Guid id)
    {
        var removed = _playlists.RemoveAll(p => p.Id == id);
        if (removed > 0)
        {
            Save();
            return true;
        }
        return false;
    }

    public Playlist? GetPlaylist(Guid id)
    {
        return _playlists.FirstOrDefault(p => p.Id == id);
    }

    public void AddSongToPlaylist(Guid playlistId, SongInfo song)
    {
        var playlist = GetPlaylist(playlistId);
        if (playlist == null) return;

        // 避免重复
        if (playlist.Songs.Any(s => s.Platform == song.Platform && s.PlatformId == song.PlatformId))
            return;

        playlist.Songs.Add(song);
        playlist.ModifiedAt = DateTime.Now;
        Save();
    }

    public bool RemoveSongFromPlaylist(Guid playlistId, int songIndex)
    {
        var playlist = GetPlaylist(playlistId);
        if (playlist == null || songIndex < 0 || songIndex >= playlist.Songs.Count)
            return false;

        playlist.Songs.RemoveAt(songIndex);
        playlist.ModifiedAt = DateTime.Now;
        Save();
        return true;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(PlaylistsDir);

            // 删除已不存在的歌单文件
            var existingFiles = Directory.GetFiles(PlaylistsDir, "*.json");
            var activeIds = new HashSet<string>(_playlists.Select(p => p.Id.ToString()));
            foreach (var file in existingFiles)
            {
                var name = Path.GetFileNameWithoutExtension(file);
                if (!activeIds.Contains(name))
                {
                    try { File.Delete(file); } catch { }
                }
            }

            // 保存每个歌单到单独的文件
            foreach (var playlist in _playlists)
            {
                var filePath = Path.Combine(PlaylistsDir, $"{playlist.Id:N}.json");
                var json = JsonSerializer.Serialize(playlist, JsonOptions);
                File.WriteAllText(filePath, json);
            }
        }
        catch { }
    }

    public void Load()
    {
        _playlists.Clear();
        try
        {
            if (!Directory.Exists(PlaylistsDir)) return;

            foreach (var file in Directory.GetFiles(PlaylistsDir, "*.json"))
            {
                try
                {
                    var json = File.ReadAllText(file);
                    var playlist = JsonSerializer.Deserialize<Playlist>(json, JsonOptions);
                    if (playlist != null)
                        _playlists.Add(playlist);
                }
                catch { }
            }
        }
        catch { }
    }
}
