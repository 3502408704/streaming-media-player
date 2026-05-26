using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace MusicPlayer.WinForms.Forms;

/// <summary>下载管理窗口，显示下载历史</summary>
internal sealed class DownloadManagerForm : Form
{
    private readonly ListView _list;
    private readonly List<DownloadItem> _items = new();

    private class DownloadItem
    {
        public string FileName { get; set; } = "";
        public string FilePath { get; set; } = "";
        public long Size { get; set; }
        public DateTime Time { get; set; }
    }

    public DownloadManagerForm()
    {
        Text = "下载管理";
        Size = new System.Drawing.Size(600, 400);
        StartPosition = FormStartPosition.CenterParent;
        AccessibleName = "下载管理";

        _list = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            Dock = DockStyle.Fill,
            AccessibleName = "下载列表"
        };
        _list.Columns.Add("文件名", 250);
        _list.Columns.Add("大小", 100);
        _list.Columns.Add("时间", 150);
        _list.DoubleClick += (_, _) => OpenSelected();

        var btnOpen = new Button
        {
            Text = "打开所在文件夹(&F)",
            Location = new System.Drawing.Point(12, 12),
            Size = new System.Drawing.Size(130, 25),
            AccessibleName = "打开所在文件夹"
        };
        btnOpen.Click += (_, _) => OpenSelected();

        var btnClear = new Button
        {
            Text = "清空列表(&C)",
            Location = new System.Drawing.Point(150, 12),
            Size = new System.Drawing.Size(100, 25),
            AccessibleName = "清空列表"
        };
        btnClear.Click += (_, _) => { _items.Clear(); _list.Items.Clear(); };

        var panel = new Panel { Height = 45, Dock = DockStyle.Top };
        panel.Controls.Add(btnOpen);
        panel.Controls.Add(btnClear);
        panel.TabStop = false;

        Controls.Add(_list);
        Controls.Add(panel);
    }

    public void AddRecord(string filePath)
    {
        try
        {
            var fi = new FileInfo(filePath);
            var item = new ListViewItem(fi.Name);
            item.SubItems.Add(FormatSize(fi.Length));
            item.SubItems.Add(fi.CreationTime.ToString("yyyy-MM-dd HH:mm"));
            item.Tag = filePath;

            _items.Add(new DownloadItem
            {
                FileName = fi.Name,
                FilePath = filePath,
                Size = fi.Length,
                Time = fi.CreationTime
            });
            _list.Items.Insert(0, item);
        }
        catch { }
    }

    private void OpenSelected()
    {
        if (_list.SelectedItems.Count == 0) return;
        var path = _list.SelectedItems[0].Tag as string;
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
            System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{path}\"");
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes}B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024}KB";
        return $"{bytes / 1024 / 1024}MB";
    }
}
