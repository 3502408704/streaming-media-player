namespace YaohuApiServer.Models;
using System.Collections.Generic;

public class PlatformInfo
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
