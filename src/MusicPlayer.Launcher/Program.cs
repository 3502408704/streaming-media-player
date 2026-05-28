using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MusicPlayer.Launcher;

static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var apiDir = Path.Combine(baseDir, "服务端");
        var apiExe = Path.Combine(apiDir, "YaohuApiServer.exe");
        var playerExe = Path.Combine(baseDir, "MusicPlayer.WinForms.exe");
        var port = 8910;

        if (!File.Exists(playerExe))
        {
            MessageBox.Show($"找不到主程序：\n{playerExe}\n\n请重新安装。", "悦音播放器 - 错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        if (!File.Exists(apiExe))
        {
            MessageBox.Show($"找不到服务端：\n{apiExe}\n\n请重新安装。", "悦音播放器 - 错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Process? apiProcess = null;
        var apiError = new StringBuilder();

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = apiExe,
                WorkingDirectory = apiDir,
                WindowStyle = ProcessWindowStyle.Hidden,
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            
            try { apiProcess = Process.Start(psi); }
            catch (Exception ex)
            {
                MessageBox.Show($"无法启动服务端：\n{ex.Message}", "悦音播放器 - 错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (apiProcess == null) return;

            var ready = false;
            using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) })
            {
                for (int i = 0; i < 60; i++)
                {
                    if (apiProcess.HasExited) break;
                    try
                    {
                        var resp = http.GetAsync($"http://localhost:{port}/api/music/platforms").Result;
                        if (resp.IsSuccessStatusCode) { ready = true; break; }
                    }
                    catch { }
                    Thread.Sleep(500);
                }
            }

            if (!ready)
                MessageBox.Show($"服务端启动失败，无法连接 http://localhost:{port}", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);

            var playerPsi = new ProcessStartInfo
            {
                FileName = playerExe,
                WorkingDirectory = baseDir,
                UseShellExecute = false,
            };
            
            using (var playerProcess = Process.Start(playerPsi))
                playerProcess?.WaitForExit();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"启动失败：{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            if (apiProcess != null && !apiProcess.HasExited)
            {
                try { apiProcess.Kill(); apiProcess.WaitForExit(3000); } catch { }
            }
        }
    }
}
