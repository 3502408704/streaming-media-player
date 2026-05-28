using System.Collections.Generic;
using System.Linq;

namespace MusicPlayer.WinForms.Models;

public class LyricLine
{
    public double TimeMs { get; set; }
    public string Text { get; set; } = "";
}

public class LyricData
{
    public List<LyricLine> Lyrics { get; set; } = new();
    public List<LyricLine>? Translation { get; set; }
    public bool HasTranslation => Translation != null && Translation.Count > 0;

    /// <summary>
    /// 制作名单关键词（朗读时跳过，保留词曲作者）
    /// </summary>
    private static readonly string[] ProductionKeywords =
    {
        // 编曲与制作
        "编曲", "制作人", "制作", "执行制作", "配唱制作人",
        "制作协力", "制作团队", "音乐制作", "编曲制作",
        "前期录音", "后期制作", "录音编辑", "音频编辑",
        "人声编辑", "配器", "管弦乐", "弦乐团", "合唱团",
        "指挥", "音乐总监", "调音", "修音",
        // 乐器
        "吉他", "贝斯", "鼓", "键盘", "钢琴", "手风琴", "风琴",
        "小提琴", "中提琴", "大提琴", "低音提琴", "竖琴",
        "管乐", "口琴", "萨克斯", "小号", "长号", "圆号", "大号",
        "单簧管", "双簧管", "长笛", "短笛", "巴松",
        "琵琶", "二胡", "古筝", "扬琴", "笛子", "箫", "唢呐",
        "弦乐", "器乐", "打击乐",
        // 录音与混音
        "录音", "混音", "母带", "录音棚", "录音室", "录音工程",
        "混音师", "录音师", "工程",
        // 和声
        "和声", "和音", "伴唱",
        // 词曲版权与发行
        "OP", "SP", "版权", "词曲版权", "录音版权",
        "发行公司", "发行方", "发行", "出版", "发行人",
        "代理", "经纪公司", "经纪", "艺人经纪",
        "推广", "宣传", "企宣", "企划", "营销", "行销",
        "商务", "法务", "财务", "销售",
        "数字发行", "ISRC",
        // 视觉与设计
        "封面", "美术", "设计", "舞台设计", "舞美",
        "妆造", "造型", "服装", "化妆", "发型",
        "导演", "摄影", "灯光", "视觉", "剪辑",
        "MV", "字幕", "动态歌词", "歌词制作",
        // 其他
        "监制", "出品", "统筹", "文案", "行政统筹",
        "program", "编程", "编写",
    };

    private static readonly string[] KeepKeywords = { "作词", "作曲", "词曲" };

    /// <summary>
    /// 判断是否为制作名单行（朗读时跳过）
    /// </summary>
    public static bool IsProductionCredit(string text)
    {
        if (string.IsNullOrEmpty(text)) return false;

        foreach (var k in KeepKeywords)
            if (text.StartsWith(k) && (text.Contains(" : ") || text.Contains("：")))
                return false;

        foreach (var k in ProductionKeywords)
            if (text.StartsWith(k) && (text.Contains(" : ") || text.Contains("：")))
                return true;

        return false;
    }
}



