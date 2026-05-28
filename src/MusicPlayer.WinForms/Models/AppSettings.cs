using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MusicPlayer.WinForms.Models;

public class AppSettings
{
    [JsonPropertyName("playbackQuality")]
    public string PlaybackQuality { get; set; } = "999";
    
    [JsonPropertyName("downloadQuality")]
    public string DownloadQuality { get; set; } = "999";
    
    [JsonPropertyName("defaultPlatform")]
    public string DefaultPlatform { get; set; } = "wyy";
    
    [JsonPropertyName("shortcuts")]
    public Dictionary<string, string> Shortcuts { get; set; } = new();
    
    [JsonPropertyName("volume")]
    public int Volume { get; set; } = 80;
    
    [JsonPropertyName("audioOutputDriver")]
    public string AudioOutputDriver { get; set; } = "wasapi";
    
    [JsonPropertyName("asioDriverName")]
    public string AsioDriverName { get; set; } = "";
}



