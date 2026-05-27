namespace YaohuApiServer.Services;
using System.Collections.Generic;
using System.Linq;
using YaohuApiServer.Models;

public static class PlatformRegistry
{
    private static readonly List<PlatformInfo> _platforms = new()
    {
        new PlatformInfo
        {
            Code = "qq", Name = "QQ音乐",
            SupportsLyric = true, SupportsToplist = true,
            Qualities = new() { "mp3", "hq", "sq", "hires" },
            DefaultQuality = "hq",
            SearchParams = new() { "keyword", "page", "limit" },
        },
        new PlatformInfo
        {
            Code = "qq_plus", Name = "QQ音乐增强版",
            Qualities = new() { "mp3", "hq", "flac", "master", "atmos_2", "atmos_51" },
            DefaultQuality = "hq",
            SearchParams = new() { "keyword", "page", "limit" },
        },
        new PlatformInfo
        {
            Code = "kg", Name = "酷狗音乐",
            Qualities = new() { "128", "320", "flac", "high", "viper_atmos", "viper_clear", "viper_tape", "viper_hifi" },
            DefaultQuality = "320",
            SearchParams = new() { "keyword", "page", "limit" },
        },
        new PlatformInfo
        {
            Code = "kw", Name = "酷我音乐",
            SupportsLyric = true,
            Qualities = new() { "Standard", "exhigh", "SQ", "lossless", "hires" },
            DefaultQuality = "SQ",
            SearchParams = new() { "keyword", "page", "limit" },
        },
        new PlatformInfo
        {
            Code = "wyy", Name = "网易云音乐",
            SupportsLyric = true,
            Qualities = new() { "128", "320", "999" },
            DefaultQuality = "320",
            SearchParams = new() { "keyword", "page", "limit" },
        },
        new PlatformInfo
        {
            Code = "wyvip", Name = "网易云音乐VIP",
            Qualities = new() { "Standard", "higher", "exhigh", "lossless", "hires" },
            DefaultQuality = "exhigh",
            SearchParams = new() { "keyword", "page", "limit" },
        },
        new PlatformInfo
        {
            Code = "tidal", Name = "Tidal",
            Qualities = new(),
            DefaultQuality = "",
            SearchParams = new() { "keyword", "page", "limit" },
        },
        new PlatformInfo
        {
            Code = "xmla", Name = "喜马拉雅",
            Qualities = new(),
            DefaultQuality = "",
            SearchParams = new() { "keyword", "page", "limit" },
        },
        new PlatformInfo
        {
            Code = "apple", Name = "Apple Music",
            SupportsRegion = true,
            Qualities = new(),
            DefaultQuality = "",
            SearchParams = new() { "keyword", "page", "limit", "loc" },
            ExtraParams = new()
            {
                ["loc"] = new ExtraParamDef { Values = new() { "cn", "us", "jp" }, Default = "cn" }
            },
        },
    };

    public static List<PlatformInfo> GetAll() => _platforms;
    public static PlatformInfo? GetByCode(string code) => _platforms.FirstOrDefault(p => p.Code == code);
    public static bool IsSupported(string code) => _platforms.Any(p => p.Code == code);
}


