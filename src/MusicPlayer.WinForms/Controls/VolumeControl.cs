using System;
using System.Drawing;
using System.Windows.Forms;

namespace MusicPlayer.WinForms.Controls;

internal sealed class VolumeControl : UserControl
{
    private readonly TrackBar _trackBar;
    private readonly Label _lblIcon;
    private readonly Label _lblValue;

    public event EventHandler<int>? VolumeChanged;

    public int Volume
    {
        get => _trackBar.Value;
        set
        {
            _trackBar.Value = value < 0 ? 0 : (value > 100 ? 100 : value);
            UpdateIcon();
        }
    }

    public VolumeControl()
    {
        _lblIcon = new Label
        {
            Text = "♪",
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            Location = new Point(0, 2),
            Size = new Size(22, 22),
            TextAlign = ContentAlignment.MiddleCenter,
            AccessibleName = "音量图标",
        };

        _trackBar = new TrackBar
        {
            Minimum = 0,
            Maximum = 100,
            Value = 80,
            Size = new Size(100, 30),
            Location = new Point(22, 0),
            TickFrequency = 10,
            SmallChange = 2,
            LargeChange = 10,
            AccessibleName = "音量滑块",
            AccessibleDescription = "调节播放音量",
        };

        _lblValue = new Label
        {
            Text = "80",
            Font = new Font("Segoe UI", 8F),
            Location = new Point(125, 4),
            Size = new Size(30, 16),
            TextAlign = ContentAlignment.MiddleLeft,
            AccessibleName = "音量数值",
        };

        _trackBar.ValueChanged += (_, _) =>
        {
            _lblValue.Text = _trackBar.Value.ToString();
            UpdateIcon();
            VolumeChanged?.Invoke(this, _trackBar.Value);
        };

        Controls.Add(_lblIcon);
        Controls.Add(_trackBar);
        Controls.Add(_lblValue);
        Size = new Size(155, 30);
        TabStop = false;
    }

    private void UpdateIcon()
    {
        _lblIcon.Text = _trackBar.Value switch
        {
            0 => "✕",
            <= 30 => "♩",
            <= 70 => "♪",
            _ => "♫",
        };
    }
}
