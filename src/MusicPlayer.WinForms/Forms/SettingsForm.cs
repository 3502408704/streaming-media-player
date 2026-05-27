using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MusicPlayer.WinForms.Models;
using MusicPlayer.WinForms.Services;

namespace MusicPlayer.WinForms.Forms;

internal sealed class SettingsForm : Form
{
    private readonly SettingsService _settings;
    private readonly ShortcutManager _shortcuts;
    private readonly ComboBox _cboPlaybackQuality;
    private readonly ComboBox _cboDownloadQuality;
    private readonly ListView _lstShortcuts;
    private readonly Button _btnModifyShortcut;
    private readonly Button _btnReset;

    private static readonly (string Code, string Name)[] QualityOptions =
    {
        ("128", "标准 (128kbps)"),
        ("320", "高品质 (320kbps)"),
        ("999", "最高音质 (平台支持的无损/母带)"),
    };

    public SettingsForm(SettingsService settings, ShortcutManager shortcuts)
    {
        _settings = settings;
        _shortcuts = shortcuts;

        Text = "设置";
        Size = new System.Drawing.Size(500, 450);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AccessibleName = "设置";

        var tabs = new TabControl { Dock = DockStyle.Fill };

        // Tab 1: 播放设置
        var tabPlayback = new TabPage("播放设置");

        var lblPlayback = new Label { Text = "播放音质：", Location = new Point(20, 20), Size = new Size(80, 25) };
        _cboPlaybackQuality = new ComboBox
        {
            Location = new Point(110, 20),
            Size = new Size(180, 25),
            DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = "播放音质",
        };

        var lblDownload = new Label { Text = "下载音质：", Location = new Point(20, 55), Size = new Size(80, 25) };
        _cboDownloadQuality = new ComboBox
        {
            Location = new Point(110, 55),
            Size = new Size(180, 25),
            DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = "下载音质",
        };

        foreach (var (code, name) in QualityOptions)
        {
            _cboPlaybackQuality.Items.Add(name);
            _cboDownloadQuality.Items.Add(name);
        }

        // 设置当前值
        var pbIdx = Array.FindIndex(QualityOptions, o => o.Code == _settings.PlaybackQuality);
        if (pbIdx >= 0) _cboPlaybackQuality.SelectedIndex = pbIdx;

        var dlIdx = Array.FindIndex(QualityOptions, o => o.Code == _settings.DownloadQuality);
        if (dlIdx >= 0) _cboDownloadQuality.SelectedIndex = dlIdx;

        tabPlayback.Controls.Add(lblPlayback);
        tabPlayback.Controls.Add(_cboPlaybackQuality);
        tabPlayback.Controls.Add(lblDownload);
        tabPlayback.Controls.Add(_cboDownloadQuality);

        // Tab 2: 快捷键
        var tabShortcuts = new TabPage("快捷键");

        _lstShortcuts = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            HideSelection = false,
            Location = new Point(10, 10),
            Size = new Size(460, 300),
            AccessibleName = "快捷键列表",
        };
        _lstShortcuts.Columns.Add("功能", 150);
        _lstShortcuts.Columns.Add("快捷键", 150);
        _lstShortcuts.Columns.Add("描述", 150);

        foreach (var cfg in _shortcuts.GetAllConfigs())
        {
            var item = new ListViewItem(cfg.DisplayName);
            item.SubItems.Add(FormatKeys(cfg.CurrentKeys));
            item.SubItems.Add(cfg.Description);
            item.Tag = cfg;
            _lstShortcuts.Items.Add(item);
        }

        _btnModifyShortcut = new Button
        {
            Text = "修改快捷键",
            Location = new Point(10, 320),
            Size = new Size(100, 25),
            AccessibleName = "修改快捷键",
        };
        _btnModifyShortcut.Click += ModifyShortcut;

        _btnReset = new Button
        {
            Text = "恢复默认",
            Location = new Point(120, 320),
            Size = new Size(100, 25),
            AccessibleName = "恢复默认快捷键",
        };
        _btnReset.Click += (_, _) =>
        {
            _shortcuts.ResetToDefaults();
            RefreshShortcutList();
        };

        tabShortcuts.Controls.Add(_lstShortcuts);
        tabShortcuts.Controls.Add(_btnModifyShortcut);
        tabShortcuts.Controls.Add(_btnReset);

        tabs.TabPages.Add(tabPlayback);
        tabs.TabPages.Add(tabShortcuts);

        // 确定/取消按钮
        var btnOk = new Button { Text = "确定", Location = new Point(310, 370), Size = new Size(80, 25), DialogResult = DialogResult.OK };
        btnOk.Click += (_, _) => SaveSettings();

        var btnCancel = new Button { Text = "取消", Location = new Point(400, 370), Size = new Size(80, 25), DialogResult = DialogResult.Cancel };

        Controls.Add(tabs);
        Controls.Add(btnOk);
        Controls.Add(btnCancel);
    }

    private void SaveSettings()
    {
        if (_cboPlaybackQuality.SelectedIndex >= 0)
            _settings.PlaybackQuality = QualityOptions[_cboPlaybackQuality.SelectedIndex].Code;
        if (_cboDownloadQuality.SelectedIndex >= 0)
            _settings.DownloadQuality = QualityOptions[_cboDownloadQuality.SelectedIndex].Code;
    }

    private void ModifyShortcut(object? sender, EventArgs e)
    {
        if (_lstShortcuts.SelectedItems.Count == 0) return;
        var cfg = _lstShortcuts.SelectedItems[0].Tag as ShortcutConfig;
        if (cfg == null) return;

        using var dlg = new ShortcutCaptureForm(cfg.DisplayName);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _shortcuts.SetShortcut(cfg.ActionName, dlg.CapturedKeys);
            RefreshShortcutList();
        }
    }

    private void RefreshShortcutList()
    {
        foreach (ListViewItem item in _lstShortcuts.Items)
        {
            if (item.Tag is ShortcutConfig cfg)
            {
                item.SubItems[1].Text = FormatKeys(cfg.CurrentKeys);
            }
        }
    }

    private static string FormatKeys(Keys keys)
    {
        var parts = new System.Collections.Generic.List<string>();
        if ((keys & Keys.Control) == Keys.Control) parts.Add("Ctrl");
        if ((keys & Keys.Alt) == Keys.Alt) parts.Add("Alt");
        if ((keys & Keys.Shift) == Keys.Shift) parts.Add("Shift");

        var key = keys & ~Keys.Control & ~Keys.Alt & ~Keys.Shift;
        parts.Add(key switch
        {
            Keys.Space => "Space",
            Keys.Enter => "Enter",
            Keys.Left => "←",
            Keys.Right => "→",
            Keys.Up => "↑",
            Keys.Down => "↓",
            Keys.None => "",
            _ => key.ToString(),
        });

        return string.Join("+", parts.Where(p => !string.IsNullOrEmpty(p)));
    }

    /// <summary>快捷键捕获对话框</summary>
    private sealed class ShortcutCaptureForm : Form
    {
        public Keys CapturedKeys { get; private set; }

        public ShortcutCaptureForm(string actionName)
        {
            Text = $"设置快捷键 - {actionName}";
            Size = new Size(350, 150);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            AccessibleName = "快捷键捕获";

            var lbl = new Label
            {
                Text = $"请按下「{actionName}」的新快捷键...",
                Location = new Point(20, 20),
                Size = new Size(300, 25),
            };

            var txt = new TextBox
            {
                Location = new Point(20, 50),
                Size = new Size(300, 25),
                ReadOnly = true,
                AccessibleName = "按键输入",
            };

            var btnOk = new Button { Text = "确定", Location = new Point(160, 85), Size = new Size(80, 25), DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "取消", Location = new Point(250, 85), Size = new Size(80, 25), DialogResult = DialogResult.Cancel };

            this.KeyPreview = true;
            this.KeyDown += (_, e) =>
            {
                e.SuppressKeyPress = true;
                // 忽略单独的修饰键
                if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.Alt || e.KeyCode == Keys.ShiftKey ||
                    e.KeyCode == Keys.Menu || e.KeyCode == Keys.Shift)
                    return;

                CapturedKeys = e.KeyData;
                txt.Text = FormatKeys(e.KeyData);
            };

            Controls.Add(lbl);
            Controls.Add(txt);
            Controls.Add(btnOk);
            Controls.Add(btnCancel);
        }

        private static string FormatKeys(Keys keys)
        {
            var parts = new System.Collections.Generic.List<string>();
            if ((keys & Keys.Control) == Keys.Control) parts.Add("Ctrl");
            if ((keys & Keys.Alt) == Keys.Alt) parts.Add("Alt");
            if ((keys & Keys.Shift) == Keys.Shift) parts.Add("Shift");

            var key = keys & ~Keys.Control & ~Keys.Alt & ~Keys.Shift;
            parts.Add(key switch
            {
                Keys.Space => "Space",
                Keys.Enter => "Enter",
                Keys.Left => "←",
                Keys.Right => "→",
                Keys.Up => "↑",
                Keys.Down => "↓",
                Keys.None => "",
                _ => key.ToString(),
            });

            return string.Join("+", parts.Where(p => !string.IsNullOrEmpty(p)));
        }
    }
}



