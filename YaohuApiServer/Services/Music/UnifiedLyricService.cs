using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using YaohuApiServer.Models;

namespace YaohuApiServer.Services.Music
{
    /// <summary>
    /// 统一歌词服务 — 对接独立歌词API。
    /// 所有平台的歌词请求优先走此接口，失败时回退到原Handler。
    /// 
    /// API地址: http://47.112.221.5:12000/music/api.php?action=lyric&platform={p}&id={id}
    /// 支持平台: wyy(网易云), qq(QQ音乐), kg(酷狗), kw(酷我), mg(咪咕)
    /// </summary>
    public class UnifiedLyricService
    {
        private readonly HttpClient _http;
        private readonly string _baseUrl = "http://47.112.221.5:12000/music/api.php";

        // 此服务支持的歌词平台
        private static readonly HashSet<string> _supportedPlatforms = new()
        {
            "wyy", "qq", "kg", "kw", "mg"
        };

        public UnifiedLyricService()
        {
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("YaohuApiServer/1.0");
        }

        /// <summary>指定的平台是否可通过本服务获取歌词</summary>
        public static bool Supports(string platform)
            => _supportedPlatforms.Contains(platform);

        /// <summary>通过统一API获取歌词</summary>
        public async Task<(bool success, string error, LyricResult? lyric)> GetLyricAsync(string platform, string id, string? extraId = null)
        {
            var url = _baseUrl + "?action=lyric&platform=" + Uri.EscapeDataString(platform)
                    + "&id=" + Uri.EscapeDataString(id);

            // 咪咕需要额外 cid 参数
            if (platform == "mg" && !string.IsNullOrEmpty(extraId))
                url += "&cid=" + Uri.EscapeDataString(extraId);

            try
            {
                var json = await _http.GetStringAsync(url);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                // 检查错误
                if (root.TryGetProperty("error", out var errEl))
                    return (false, errEl.GetString() ?? "歌词获取失败", null);

                // 检查 success
                if (!root.TryGetProperty("success", out var successEl) || !successEl.GetBoolean())
                    return (false, "歌词接口返回失败", null);

                // 提取 data.lyric 和 data.tlyric
                if (!root.TryGetProperty("data", out var data))
                    return (false, "歌词数据为空", null);

                var lyric = data.TryGetProperty("lyric", out var lrcEl) && lrcEl.ValueKind == JsonValueKind.String
                    ? lrcEl.GetString() : null;

                var tlyric = data.TryGetProperty("tlyric", out var tlrcEl) && tlrcEl.ValueKind == JsonValueKind.String
                    ? tlrcEl.GetString() : null;

                if (string.IsNullOrEmpty(lyric))
                    return (false, "歌词内容为空", null);

                return (true, "", new LyricResult { Lyric = lyric, TLyric = tlyric });
            }
            catch (Exception ex)
            {
                return (false, "统一歌词API请求失败: " + ex.Message, null);
            }
        }
    }
}
