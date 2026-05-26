with open(r'src\MusicPlayer.WinForms\Forms\MainForm.cs', 'r', encoding='utf-8') as f:
    content = f.read()

# ===== 改动1：修改字段声明 =====
old_fields = '    private NAudio.Wave.Mp3FileReader? _audioReader;\n    private bool _isPlaying;\n    private string? _tempFile;\n    private LyricsForm? _lyricsForm;'

new_fields = '    private NAudio.Wave.MediaFoundationReader? _audioReader;\n    private bool _isPlaying;\n    private LyricsForm? _lyricsForm;'

assert old_fields in content, '改动1：未找到要替换的字段声明'
content = content.replace(old_fields, new_fields, 1)
print('改动1: 完成')

# ===== 改动4：移除 PlayFromFile 方法 =====
old_playfromfile = '    private void PlayFromFile(string filePath)\n    {\n        try\n        {\n            _audioReader = new NAudio.Wave.Mp3FileReader(filePath);\n            _waveOut = new NAudio.Wave.WaveOutEvent();\n            _waveOut.Init(_audioReader);\n            _waveOut.PlaybackStopped += (_, _) =>\n            {\n                Invoke(() => OnPlaybackStopped());\n            };\n\n            _waveOut.Play();\n            _isPlaying = true;\n        }\n        catch (Exception ex)\n        {\n            lblStatus.Text = $\"播放失败: {ex.Message}\";\n        }\n    }\n'

assert old_playfromfile in content, '改动4：未找到 PlayFromFile 方法'
content = content.replace(old_playfromfile, '', 1)
print('改动4: 完成')

# ===== 改动3：修改 StopPlayback 方法 =====
old_stop = '    private void StopPlayback()\n    {\n        _waveOut?.Stop();\n        _waveOut?.Dispose();\n        _waveOut = null;\n        \n        _audioReader?.Dispose();\n        _audioReader = null;\n        _isPlaying = false;\n\n        if (_tempFile != null && File.Exists(_tempFile))\n        {\n            try { File.Delete(_tempFile); } catch { }\n            _tempFile = null;\n        }\n    }'

new_stop = '    private void StopPlayback()\n    {\n        _waveOut?.Stop();\n        _waveOut?.Dispose();\n        _waveOut = null;\n        \n        _audioReader?.Dispose();\n        _audioReader = null;\n        _isPlaying = false;\n    }'

assert old_stop in content, '改动3：未找到要替换的 StopPlayback 方法'
content = content.replace(old_stop, new_stop, 1)
print('改动3: 完成')

# ===== 改动2：修改 StartPlayback 方法体 =====
old_start_body = '''        StopPlayback();
        _currentSong = song;
        _actualPlaySource = _currentSource.Code;

        lblStatus.Text = "获取播放地址...";

        // 先尝试当前源
        var url = await TryGetUrlFromSource(_currentSource, song.SongId);
        var source = _currentSource;

        // 如果当前源失败，遍历其他源
        if (string.IsNullOrEmpty(url))
        {
            lblStatus.Text = "当前源无可用链接，正在尝试其他源...";
            
            foreach (var otherSource in _sourceManager.GetAllSources())
            {
                if (otherSource.Code == _currentSource.Code) continue;
                
                // 在其他源搜索同一首歌
                try
                {
                    var searchResult = await otherSource.SearchAsync(song.SongName + " " + song.ArtistName, 1, 5);
                    var match = searchResult.Songs.FirstOrDefault(s =>
                        s.SongName.Contains(song.SongName, StringComparison.OrdinalIgnoreCase) &&
                        (string.IsNullOrEmpty(song.ArtistName) || s.ArtistName.Contains(song.ArtistName, StringComparison.OrdinalIgnoreCase)));

                    if (match != null)
                    {
                        url = await TryGetUrlFromSource(otherSource, match.SongId);
                        if (!string.IsNullOrEmpty(url))
                        {
                            source = otherSource;
                            _actualPlaySource = otherSource.Code;
                            break;
                        }
                    }
                }
                catch
                {
                    continue;
                }
            }
        }

        if (string.IsNullOrEmpty(url))
        {
            lblStatus.Text = "所有源均无可用播放链接（该歌曲可能需要 VIP）";
            return;
        }

        // 获取歌词（优先当前源，失败则用实际源）
        _currentLyric = await source.GetLyricAsync(song.SongId);
        if (_currentLyric == null && source.Code != _currentSource.Code)
            _currentLyric = await _currentSource.GetLyricAsync(song.SongId);

        lblStatus.Text = "正在缓冲...";
        
        _tempFile = Path.GetTempFileName() + ".mp3";
        using (var client = new HttpClient())
        {
            var data = await client.GetByteArrayAsync(url);
            await File.WriteAllBytesAsync(_tempFile, data);
        }

        PlayFromFile(_tempFile);
        var sourceName = _sourceManager.GetSource(_actualPlaySource ?? "")?.Name ?? "";
        lblStatus.Text = $"正在播放: {song.SongName} ({sourceName})";'''

new_start_body = '''        StopPlayback();
        _currentSong = song;
        _actualPlaySource = _currentSource.Code;

        lblStatus.Text = "获取播放地址...";

        // 先尝试当前源
        var url = await TryGetUrlFromSource(_currentSource, song.SongId);
        var source = _currentSource;

        // 如果当前源失败，遍历其他源
        if (string.IsNullOrEmpty(url))
        {
            lblStatus.Text = "当前源无可用链接，正在尝试其他源...";
            
            foreach (var otherSource in _sourceManager.GetAllSources())
            {
                if (otherSource.Code == _currentSource.Code) continue;
                
                try
                {
                    var searchResult = await otherSource.SearchAsync(song.SongName + " " + song.ArtistName, 1, 5);
                    // 精确匹配
                    var match = searchResult.Songs.FirstOrDefault(s =>
                        string.Equals(s.SongName.Trim(), song.SongName.Trim(), StringComparison.OrdinalIgnoreCase) &&
                        (string.IsNullOrEmpty(song.ArtistName) ||
                         string.Equals(s.ArtistName.Trim(), song.ArtistName.Trim(), StringComparison.OrdinalIgnoreCase)));

                    if (match == null)
                    {
                        match = searchResult.Songs.FirstOrDefault(s =>
                            s.SongName.Trim().Contains(song.SongName.Trim(), StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(s.ArtistName.Trim(), song.ArtistName.Trim(), StringComparison.OrdinalIgnoreCase));
                    }

                    if (match != null)
                    {
                        url = await TryGetUrlFromSource(otherSource, match.SongId);
                        if (!string.IsNullOrEmpty(url))
                        {
                            source = otherSource;
                            _actualPlaySource = otherSource.Code;
                            break;
                        }
                    }
                }
                catch
                {
                    continue;
                }
            }
        }

        if (string.IsNullOrEmpty(url))
        {
            lblStatus.Text = "所有源均无可用播放链接（该歌曲可能需要 VIP）";
            return;
        }

        // 并行获取歌词（不阻塞播放）
        var lyricTask = source.GetLyricAsync(song.SongId);
        if (source.Code != _currentSource.Code)
        {
            var mainLyricTask = _currentSource.GetLyricAsync(song.SongId);
            _currentLyric = await Task.WhenAny(lyricTask, mainLyricTask).Result;
        }
        else
        {
            _currentLyric = await lyricTask;
        }

        lblStatus.Text = "正在缓冲...";
        
        try
        {
            // 流式播放：直接从 URL 播放，不下载完整文件
            _audioReader = new NAudio.Wave.MediaFoundationReader(url);
            _waveOut = new NAudio.Wave.WaveOutEvent();
            _waveOut.Init(_audioReader);
            _waveOut.PlaybackStopped += (_, _) =>
            {
                Invoke(() => OnPlaybackStopped());
            };

            _waveOut.Play();
            _isPlaying = true;
            
            var sourceName = _sourceManager.GetSource(_actualPlaySource ?? "")?.Name ?? "";
            lblStatus.Text = $"正在播放: {song.SongName} ({sourceName})";
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"播放失败: {ex.Message}";
        }'''

assert old_start_body in content, '改动2：未找到 StartPlayback 方法体'
content = content.replace(old_start_body, new_start_body, 1)
print('改动2: 完成')

with open(r'src\MusicPlayer.WinForms\Forms\MainForm.cs', 'w', encoding='utf-8') as f:
    f.write(content)

print()
print('所有改动完成！')
