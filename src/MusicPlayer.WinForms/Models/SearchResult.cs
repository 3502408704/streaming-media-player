using System.Collections.Generic;

namespace MusicPlayer.WinForms.Models;

public class SearchResult
{
    public List<SongInfo> Songs { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
