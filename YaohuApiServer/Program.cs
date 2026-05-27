using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Owin.Hosting;
using YaohuApiServer.Configuration;

namespace YaohuApiServer;

class Program
{
    public static AppConfig Config { get; private set; } = new();

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetConsoleWindow();

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    static void Main(string[] args)
    {
        // 隐藏控制台窗口（后台静默运行）
        var handle = GetConsoleWindow();
        if (handle != IntPtr.Zero)
            ShowWindow(handle, 0); // SW_HIDE = 0

        var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
        if (File.Exists(configPath))
        {
            Config = System.Text.Json.JsonSerializer.Deserialize<AppConfig>(
                File.ReadAllText(configPath)) ?? new AppConfig();
        }

        var url = string.Format("http://localhost:{0}", Config.Server.Port);

        using (WebApp.Start<Startup>(url))
        {
            System.Threading.Thread.Sleep(System.Threading.Timeout.Infinite);
        }
    }
}
