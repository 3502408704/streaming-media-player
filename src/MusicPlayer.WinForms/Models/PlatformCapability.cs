using System.Collections.Generic;

namespace MusicPlayer.WinForms.Models;

public class PlatformCapability
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool SupportsSearch { get; set; } = true;
    public bool SupportsLyric { get; set; }
    public bool SupportsRegion { get; set; }
    public bool SupportsToplist { get; set; }
    public List<string> Qualities { get; set; } = new();
    public string DefaultQuality { get; set; } = "";
    public List<string> SearchParams { get; set; } = new();
    public Dictionary<string, ExtraParamDef> ExtraParams { get; set; } = new();
}

public class ExtraParamDef
{
    public List<string> Values { get; set; } = new();
    public string Default { get; set; } = "";
}

public class PlatformListResponse
{
    public bool Success { get; set; }
    public List<PlatformCapability>? Data { get; set; }
}
