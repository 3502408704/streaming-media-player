namespace YaohuApiServer.Services.Music;
using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using YaohuApiServer.Configuration;

/// <summary>
/// 音乐API处理器的基类 — 提供共享的HttpClient和JSON辅助方法
/// </summary>
public abstract class MusicApiBase
{
    protected readonly HttpClient _http;
    protected readonly string _baseUrl;
    protected readonly string _apiKey;

    protected MusicApiBase(YaohuSettings settings)
    {
        _baseUrl = settings.BaseUrl.TrimEnd('/');
        _apiKey = settings.ApiKey;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("YaohuApiServer/1.0");
    }

    /// <summary>发起GET请求并返回原始JSON字符串</summary>
    protected async Task<string?> GetAsync(string url)
    {
        try { return await _http.GetStringAsync(url); }
        catch (Exception e) when (e is TaskCanceledException || e is HttpRequestException)
        {
            var shortUrl = url.Length > 80 ? url.Substring(0, 80) + "..." : url;
            Console.Error.WriteLine("[MusicApi] " + e.GetType().Name + ": " + e.Message + " | " + shortUrl);
            return null;
        }
        catch { return null; }
    }

    /// <summary>检查返回码是否为200</summary>
    protected static bool TryCode(JsonElement root, out string error)
    {
        if (root.TryGetProperty("code", out var code))
        {
            var ok = (code.ValueKind == JsonValueKind.Number && code.GetInt32() == 200) ||
                     (code.ValueKind == JsonValueKind.String && code.GetString() == "200");
            if (!ok)
            {
                error = root.TryGetProperty("msg", out var msg) ? (msg.GetString() ?? "未知错误") : "未知错误";
                return false;
            }
        }
        error = "";
        return true;
    }

    /// <summary>取JSON字符串属性</summary>
    protected static string? Str(JsonElement el, string prop)
    {
        if (el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String)
            return v.GetString();
        return null;
    }

    /// <summary>取JSON数字属性</summary>
    protected static int Int(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var v)) return 0;
        if (v.ValueKind == JsonValueKind.Number) return (int)Math.Round(v.GetDouble());
        return 0;
    }
}
