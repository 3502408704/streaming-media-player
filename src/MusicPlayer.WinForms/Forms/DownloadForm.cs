using System;
using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MusicPlayer.WinForms.Forms;

internal sealed class DownloadForm : Form
{
    private readonly Label _lblStatus;
    private readonly ProgressBar _progress;
    private readonly Button _btnCancel;
    private CancellationTokenSource? _cts;

    public bool Success { get; private set; }
    public string? SavedPath { get; private set; }

    public DownloadForm()
    {
        Text = "下载歌曲";
        Size = new System.Drawing.Size(420, 150);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;

        _lblStatus = new Label
        {
            Location = new System.Drawing.Point(12, 12),
            Size = new System.Drawing.Size(380, 20),
            AccessibleName = "下载状态",
            Text = "准备下载..."
        };

        _progress = new ProgressBar
        {
            Location = new System.Drawing.Point(12, 40),
            Size = new System.Drawing.Size(380, 25),
            Style = ProgressBarStyle.Continuous,
            AccessibleName = "下载进度"
        };

        _btnCancel = new Button
        {
            Text = "取消",
            Location = new System.Drawing.Point(170, 80),
            Size = new System.Drawing.Size(80, 25),
            AccessibleName = "取消下载",
            DialogResult = DialogResult.Cancel
        };
        _btnCancel.Click += (_, _) => Cancel();

        Controls.Add(_lblStatus);
        Controls.Add(_progress);
        Controls.Add(_btnCancel);
    }

    public async Task StartDownloadAsync(string url, string savePath, string displayName)
    {
        _cts = new CancellationTokenSource();
        _lblStatus.Text = $"正在下载: {displayName}";

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
            client.DefaultRequestHeaders.Referrer = new Uri("http://47.112.221.5:12000/");
            client.DefaultRequestHeaders.Add("Accept", "*/*");

            using var resp = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, _cts.Token);
            resp.EnsureSuccessStatusCode();

            var total = resp.Content.Headers.ContentLength ?? -1;
            _progress.Maximum = total > 0 ? 100 : 100;
            _progress.Style = total > 0 ? ProgressBarStyle.Continuous : ProgressBarStyle.Marquee;

            using var stream = await resp.Content.ReadAsStreamAsync();
            using var file = File.Create(savePath);

            var buffer = new byte[81920];
            long read = 0;
            int bytes;
            while ((bytes = await stream.ReadAsync(buffer, 0, buffer.Length, _cts.Token)) > 0)
            {
                await file.WriteAsync(buffer, 0, bytes, _cts.Token);
                read += bytes;
                if (total > 0)
                {
                    var pct = (int)(read * 100 / total);
                    _progress.Value = Math.Min(pct, 100);
                    _lblStatus.Text = $"正在下载: {displayName} ({read / 1024 / 1024}MB / {total / 1024 / 1024}MB)";
                }
            }

            Success = true;
            SavedPath = savePath;
            _lblStatus.Text = $"下载完成: {displayName}";
            _progress.Value = 100;
            _btnCancel.Text = "确定";
            _btnCancel.DialogResult = DialogResult.OK;
        }
        catch (OperationCanceledException)
        {
            _lblStatus.Text = "下载已取消";
            try { File.Delete(savePath); } catch { }
        }
        catch (Exception ex)
        {
            _lblStatus.Text = $"下载失败: {ex.Message}";
            _btnCancel.Text = "确定";
            _btnCancel.DialogResult = DialogResult.OK;
            try { File.Delete(savePath); } catch { }
        }
    }

    private void Cancel()
    {
        _cts?.Cancel();
        _btnCancel.Enabled = false;
        _lblStatus.Text = "正在取消...";
    }

    protected override void Dispose(bool disposing)
    {
        _cts?.Dispose();
        base.Dispose(disposing);
    }
}


