using System;
using System.Windows.Forms;
using MusicPlayer.WinForms.Forms;

namespace MusicPlayer.WinForms;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
