namespace YaohuApiServer.Controllers;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web.Http;
using YaohuApiServer.Services.Music;
using YaohuApiServer.Models;

public class MusicController : ApiController
{
    private readonly MusicApiAggregator _aggregator;
    private readonly UnifiedLyricService _lyricService;

    public MusicController()
    {
        _aggregator = new MusicApiAggregator(Program.Config.YaohuApi);
        _lyricService = new UnifiedLyricService();
    }

    [HttpGet]
    [Route("api/music/search")]
    public async Task<IHttpActionResult> Search(string p, string w, int page = 1, int n = 30, string? loc = null)
    {
        if (string.IsNullOrEmpty(p) || string.IsNullOrEmpty(w))
            return Ok(new { success = false, error = "参数 p(平台) 和 w(关键词) 必填" });
        if (!_aggregator.IsSupported(p))
            return Ok(new { success = false, error = "不支持的平台: " + p });

        var (success, error, songs) = await _aggregator.SearchAsync(p, w, page, n);
        if (!success) return Ok(new { success = false, error });
        return Ok(new { success = true, data = songs });
    }

    [HttpGet]
    [Route("api/music/url")]
    public async Task<IHttpActionResult> GetUrl(string p, string id, string? q = null, string? loc = null)
    {
        if (string.IsNullOrEmpty(p) || string.IsNullOrEmpty(id))
            return Ok(new { success = false, error = "参数 p(平台) 和 id 必填" });
        if (!_aggregator.IsSupported(p))
            return Ok(new { success = false, error = "不支持的平台: " + p });

        // 音质降级链：从最优到最差依次尝试
        // 最高音质(空/999)时遍历全部，指定音质时只尝试指定和次优
        var isAuto = string.IsNullOrEmpty(q) || q == "999";
        var qualities = isAuto ? GetQualityChain(p) : new[] { q, GetFallbackQuality(p, q) };

        foreach (var quality in qualities)
        {
            if (string.IsNullOrEmpty(quality)) continue;
            var (success, error, url) = await _aggregator.GetUrlAsync(p, id, quality);
            if (success && !string.IsNullOrEmpty(url))
                return Ok(new { success = true, url, quality });
        }

        // 全部失败
        return Ok(new { success = false, error = "无法获取播放链接，所有音质均不可用" });
    }

    [HttpGet]
    [Route("api/music/lyric")]
    public async Task<IHttpActionResult> GetLyric(string p, string id)
    {
        if (string.IsNullOrEmpty(p) || string.IsNullOrEmpty(id))
            return Ok(new { success = false, error = "参数 p(平台) 和 id 必填" });
        // 允许通过UnifiedLyricService获取歌词的平台（即使不在聚合器中，如wyy）
        var lyricServiceSupported = UnifiedLyricService.Supports(p);
        if (!_aggregator.IsSupported(p) && !lyricServiceSupported)
            return Ok(new { success = false, error = "不支持的平台: " + p });
        if (!SupportsLyric(p) && !lyricServiceSupported)
            return Ok(new { success = false, error = "平台 " + p + " 不支持歌词" });

        // 策略1：优先走统一歌词API
        if (UnifiedLyricService.Supports(p))
        {
            var (us, ue, ul) = await _lyricService.GetLyricAsync(p, id);
            if (us && ul != null && !string.IsNullOrEmpty(ul.Lyric))
                return Ok(new { success = true, data = ul });
        }

        // 策略2：回退到原Handler的GetLyricAsync
        var (success, error, lyric) = await _aggregator.GetLyricAsync(p, id);
        if (!success) return Ok(new { success = false, error });
        return Ok(new { success = true, data = lyric });
    }

    [HttpGet]
    [Route("api/music/song")]
    public async Task<IHttpActionResult> GetSong(string p, string id, string? loc = null)
    {
        if (string.IsNullOrEmpty(p) || string.IsNullOrEmpty(id))
            return Ok(new { success = false, error = "参数 p(平台) 和 id 必填" });
        if (!_aggregator.IsSupported(p))
            return Ok(new { success = false, error = "不支持的平台: " + p });

        var (success, error, songs) = await _aggregator.SearchAsync(p, id, 1, 1);
        if (!success || songs.Count == 0)
            return Ok(new { success = false, error = error ?? "未找到歌曲" });
        return Ok(new { success = true, data = songs[0] });
    }

    private static bool SupportsLyric(string p) => p is "qq" or "kw";

    /// <summary>各平台音质降级链（从最优到最差）</summary>
    private static string[] GetQualityChain(string p) => p switch
    {
        "qq" => new[] { "hires", "sq", "hq", "mp3" },
        "qq_plus" => new[] { "flac", "master", "hq", "mp3" },
        "kg" => new[] { "flac", "320", "128" },
        "kw" => new[] { "hires", "lossless", "SQ", "exhigh", "Standard" },
        "wyvip" => new[] { "lossless", "exhigh", "higher", "Standard" },
        _ => new[] { "hq", "mp3" },
    };

    /// <summary>指定音质不可用时，降级到哪个次优音质</summary>
    private static string? GetFallbackQuality(string p, string? q) => q switch
    {
        "flac" or "hires" or "lossless" or "master" => p switch
        {
            "qq" => "sq",
            "qq_plus" => "hq",
            "kg" => "320",
            "kw" => "SQ",
            "wyvip" => "exhigh",
            _ => "hq",
        },
        "sq" or "exhigh" or "320" or "hq" => "mp3",
        _ => "mp3",
    };
}
