using System;
using System.Collections.Generic;
using MusicPlayer.WinForms.Models;

namespace MusicPlayer.WinForms.Abstractions;

public interface IPlaylistManager
{
    IReadOnlyList<Playlist> Playlists { get; }
    Playlist CreatePlaylist(string name);
    bool DeletePlaylist(Guid id);
    Playlist? GetPlaylist(Guid id);
    void AddSongToPlaylist(Guid playlistId, SongInfo song);
    bool RemoveSongFromPlaylist(Guid playlistId, int songIndex);
    void Save();
    void Load();
}
