namespace YaohuApiServer.Models;
using System.Collections.Generic;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public T? Data { get; set; }

    public static ApiResponse<T> Ok(T data) => new() { Success = true, Data = data };
    public static ApiResponse<T> Fail(string error) => new() { Success = false, Error = error };
}

public class SongItem
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Singer { get; set; } = "";
    public string Album { get; set; } = "";
    public string? Pic { get; set; }
    public int Duration { get; set; }
    public string? Mid { get; set; }
    public string? MediaMid { get; set; }
    public string? DirectUrl { get; set; }
    public List<string>? Qualities { get; set; }
}

public class UrlResult
{
    public string Url { get; set; } = "";
}

public class LyricResult
{
    public string Lyric { get; set; } = "";
    public string? TLyric { get; set; }
}
