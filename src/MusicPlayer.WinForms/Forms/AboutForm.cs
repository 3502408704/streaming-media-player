using System;
using System.Drawing;
using System.Windows.Forms;

namespace MusicPlayer.WinForms.Forms;

internal sealed class AboutForm : Form
{
    public AboutForm()
    {
        Text = "关于";
        Size = new Size(400, 350);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AccessibleName = "关于";

        var lblTitle = new Label
        {
            Text = "音乐播放器",
            Font = new Font("微软雅黑", 16F, FontStyle.Bold),
            Location = new Point(20, 20),
            Size = new Size(360, 40),
            TextAlign = ContentAlignment.MiddleCenter,
        };

        var lblVersion = new Label
        {
            Text = "版本 2.0",
            Font = new Font("微软雅黑", 10F),
            Location = new Point(20, 60),
            Size = new Size(360, 25),
            TextAlign = ContentAlignment.MiddleCenter,
        };

        var lblInfo = new Label
        {
            Text = "基于 WinForms + LibVLC 构建\n支持多平台音乐搜索、播放、下载\n\n快捷键一览：\nSpace  - 播放/暂停\nEnter  - 搜索\nCtrl+L - 显示歌词\nCtrl+←→ - 快退/快进\nCtrl+↑↓ - 音量加减\nCtrl+D - 下载歌曲\nCtrl+O - 打开播放列表",
            Font = new Font("微软雅黑", 9F),
            Location = new Point(20, 95),
            Size = new Size(360, 200),
            TextAlign = ContentAlignment.MiddleLeft,
        };

        var btnOk = new Button
        {
            Text = "确定",
            Location = new Point(160, 280),
            Size = new Size(80, 25),
            DialogResult = DialogResult.OK,
        };

        Controls.Add(lblTitle);
        Controls.Add(lblVersion);
        Controls.Add(lblInfo);
        Controls.Add(btnOk);
    }
}
