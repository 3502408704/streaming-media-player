using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MusicPlayer.WinForms.Models;

public class Playlist
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
    
    [JsonPropertyName("songs")]
    public List<SongInfo> Songs { get; set; } = new();
    
    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    
    [JsonPropertyName("modifiedAt")]
    public DateTime ModifiedAt { get; set; } = DateTime.Now;
    
    public int SongCount => Songs.Count;
    public TimeSpan TotalDuration 
    { 
        get 
        {
            long totalMs = 0;
            foreach (var s in Songs) totalMs += s.DurationMs;
            return TimeSpan.FromMilliseconds(totalMs);
        }
    }
}