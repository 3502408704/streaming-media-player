using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ManagedBass.Asio;
using MusicPlayer.WinForms.Models;
using MusicPlayer.WinForms.Services;

namespace MusicPlayer.WinForms.Forms;

internal sealed class SettingsForm : Form
{
    private SettingsService _settings;
    private ShortcutManager _shortcuts;
    private ComboBox _cboPlaybackQuality;
    private ComboBox _cboDownloadQuality;
    private ComboBox _cboAudioDriver;
    private ComboBox _cboAsioDriver;
    private Label _lblAsioDriver;
    private ListView _lstShortcuts;
    private Button _btnModifyShortcut;
    private Button _btnReset;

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
        Size = new System.Drawing.Size(500, 500);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AccessibleName = "设置";

        var tabs = new TabControl { Dock = DockStyle.Fill };

        BuildPlaybackTab(tabs);
        BuildAudioTab(tabs);
        BuildShortcutTab(tabs);

        var btnOk = new Button { Text = "确定", Location = new Point(310, 420), Size = new Size(80, 25), DialogResult = DialogResult.OK };
        btnOk.Click += (_, _) => SaveSettings();
        var btnCancel = new Button { Text = "取消", Location = new Point(400, 420), Size = new Size(80, 25), DialogResult = DialogResult.Cancel };

        Controls.Add(tabs);
        Controls.Add(btnOk);
        Controls.Add(btnCancel);
    }

    private void BuildPlaybackTab(TabControl tabs)
    {
        var tab = new TabPage("播放设置");
        var lblPlayback = new Label { Text = "播放音质：", Location = new Point(20, 20), Size = new Size(80, 25) };
        _cboPlaybackQuality = new ComboBox { Location = new Point(110, 20), Size = new Size(180, 25), DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "播放音质" };
        var lblDownload = new Label { Text = "下载音质：", Location = new Point(20, 55), Size = new Size(80, 25) };
        _cboDownloadQuality = new ComboBox { Location = new Point(110, 55), Size = new Size(180, 25), DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "下载音质" };

        foreach (var (code, name) in QualityOptions)
        {
            _cboPlaybackQuality.Items.Add(name);
            _cboDownloadQuality.Items.Add(name);
        }
        var pbIdx = Array.FindIndex(QualityOptions, o => o.Code == _settings.PlaybackQuality);
        if (pbIdx >= 0) _cboPlaybackQuality.SelectedIndex = pbIdx;
        var dlIdx = Array.FindIndex(QualityOptions, o => o.Code == _settings.DownloadQuality);
        if (dlIdx >= 0) _cboDownloadQuality.SelectedIndex = dlIdx;

        tab.Controls.Add(lblPlayback);
        tab.Controls.Add(_cboPlaybackQuality);
        tab.Controls.Add(lblDownload);
        tab.Controls.Add(_cboDownloadQuality);
        tabs.TabPages.Add(tab);
    }

    private void BuildAudioTab(TabControl tabs)
    {
        var tab = new TabPage("音频输出");
        int y = 20;

        var lblDriver = new Label { Text = "输出驱动：", Location = new Point(20, y), Size = new Size(100, 25) };
        _cboAudioDriver = new ComboBox { Location = new Point(130, y), Size = new Size(200, 25), DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "音频输出驱动" };
        _cboAudioDriver.Items.Add("WASAPI (默认)");
        _cboAudioDriver.Items.Add("ASIO (专业音频)");
        _cboAudioDriver.SelectedIndex = _settings.AudioOutputDriver == "asio" ? 1 : 0;

        y += 35;
        _lblAsioDriver = new Label { Text = "ASIO 驱动：", Location = new Point(20, y), Size = new Size(100, 25), Visible = _cboAudioDriver.SelectedIndex == 1 };
        _cboAsioDriver = new ComboBox { Location = new Point(130, y), Size = new Size(250, 25), DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "ASIO 驱动", Visible = _cboAudioDriver.SelectedIndex == 1 };

        // 加载 ASIO 驱动列表
        try
        {
            int count = BassAsio.DeviceCount;
            if (count > 0)
            {
                for (int i = 0; i < count; i++)
                {
                    var info = BassAsio.GetDeviceInfo(i);
                    _cboAsioDriver.Items.Add(info.Name);
                }
                for (int i = 0; i < _cboAsioDriver.Items.Count; i++)
                {
                    if (_cboAsioDriver.Items[i].ToString() == _settings.AsioDriverName)
                    { _cboAsioDriver.SelectedIndex = i; break; }
                }
                if (_cboAsioDriver.SelectedIndex < 0 && _cboAsioDriver.Items.Count > 0)
                    _cboAsioDriver.SelectedIndex = 0;
            }
            else _cboAsioDriver.Items.Add("（未检测到 ASIO 驱动）");
        }
        catch { _cboAsioDriver.Items.Add("（ASIO 加载失败）"); }

        _cboAudioDriver.SelectedIndexChanged += (_, _) =>
        {
            bool isAsio = _cboAudioDriver.SelectedIndex == 1;
            _lblAsioDriver.Visible = isAsio;
            _cboAsioDriver.Visible = isAsio;
        };

        y += 35;
        var lblStatus = new Label { Text = "WASAPI — Windows 默认音频输出，音质优良，不影响其他程序。\r\nASIO — 专业低延迟输出，需 ASIO 兼容硬件或驱动。", Location = new Point(20, y), Size = new Size(430, 40), TabStop = false };

        tab.Controls.Add(lblDriver);
        tab.Controls.Add(_cboAudioDriver);
        tab.Controls.Add(_lblAsioDriver);
        tab.Controls.Add(_cboAsioDriver);
        tab.Controls.Add(lblStatus);
        tabs.TabPages.Add(tab);
    }

    private void BuildShortcutTab(TabControl tabs)
    {
        var tab = new TabPage("快捷键");
        _lstShortcuts = new ListView { View = View.Details, FullRowSelect = true, HideSelection = false, Location = new Point(10, 10), Size = new Size(460, 300), AccessibleName = "快捷键列表" };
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

        _btnModifyShortcut = new Button { Text = "修改快捷键", Location = new Point(10, 320), Size = new Size(100, 25), AccessibleName = "修改快捷键" };
        _btnModifyShortcut.Click += ModifyShortcut;
        _btnReset = new Button { Text = "恢复默认", Location = new Point(120, 320), Size = new Size(100, 25), AccessibleName = "恢复默认快捷键" };
        _btnReset.Click += (_, _) => { _shortcuts.ResetToDefaults(); RefreshShortcutList(); };

        tab.Controls.Add(_lstShortcuts);
        tab.Controls.Add(_btnModifyShortcut);
        tab.Controls.Add(_btnReset);
        tabs.TabPages.Add(tab);
    }

    private void SaveSettings()
    {
        if (_cboPlaybackQuality.SelectedIndex >= 0)
            _settings.PlaybackQuality = QualityOptions[_cboPlaybackQuality.SelectedIndex].Code;
        if (_cboDownloadQuality.SelectedIndex >= 0)
            _settings.DownloadQuality = QualityOptions[_cboDownloadQuality.SelectedIndex].Code;

        _settings.AudioOutputDriver = _cboAudioDriver.SelectedIndex == 1 ? "asio" : "wasapi";
        if (_cboAsioDriver.SelectedIndex >= 0 && _cboAsioDriver.Enabled)
        {
            var selected = _cboAsioDriver.SelectedItem?.ToString() ?? "";
            _settings.AsioDriverName = selected.StartsWith("（") ? "" : selected;
        }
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
            if (item.Tag is ShortcutConfig cfg)
                item.SubItems[1].Text = FormatKeys(cfg.CurrentKeys);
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
            Keys.Space => "Space", Keys.Enter => "Enter", Keys.Left => "←",
            Keys.Right => "→", Keys.Up => "↑", Keys.Down => "↓",
            Keys.None => "", _ => key.ToString(),
        });
        return string.Join("+", parts.Where(p => !string.IsNullOrEmpty(p)));
    }

        private sealed class ShortcutCaptureForm : Form
    {
        public Keys CapturedKeys { get; private set; }
        public ShortcutCaptureForm(string actionName)
        {
            Text = $"设置快捷键 - {actionName}"; Size = new Size(350, 150);
            StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; AccessibleName = "快捷键捕获";
            var lbl = new Label { Text = $"请按下「{actionName}」的新快捷键...", Location = new Point(20, 20), Size = new Size(300, 25) };
            var txt = new TextBox { Location = new Point(20, 50), Size = new Size(300, 25), ReadOnly = true, AccessibleName = "按键输入" };
            var btnOk = new Button { Text = "确定", Location = new Point(160, 85), Size = new Size(80, 25), DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "取消", Location = new Point(250, 85), Size = new Size(80, 25), DialogResult = DialogResult.Cancel };
            this.KeyPreview = true;
            this.KeyDown += (_, e) =>
            {
                e.SuppressKeyPress = true;
                if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.Alt || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.Menu || e.KeyCode == Keys.Shift) return;
                CapturedKeys = e.KeyData; txt.Text = FormatKeys(e.KeyData);
            };
            Controls.Add(lbl); Controls.Add(txt); Controls.Add(btnOk); Controls.Add(btnCancel);
        }
    }
}



