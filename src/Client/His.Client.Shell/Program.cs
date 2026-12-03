// ============================================================================
// 文件职责：Avalonia 跨平台桌面客户端的进程入口 (Program.cs)
// 作用说明：程序双击启动后最先执行 Main 方法，初始化 Avalonia 图形引擎（自动适配
//          Windows / 麒麟 Linux / 统信 UOS），并注册全局异常日志捕获防止无声闪退。
// ============================================================================
using Avalonia;

namespace His.Client.Shell;

internal sealed class Program
{
    /// <summary>桌面应用程序主入口（STAThread 是 Windows 桌面 UI 线程要求）</summary>
    [STAThread]
    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            LogCrash("AppDomain.UnhandledException", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            LogCrash("TaskScheduler.UnobservedTaskException", e.Exception);
            e.SetObserved();
        };

        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            LogCrash("Main.Fatal", ex);
        }
    }

    public static void LogCrash(string source, Exception? ex)
    {
        if (ex is null) return;
        try
        {
            var logPath = Path.Combine(AppContext.BaseDirectory, "crash.log");
            File.AppendAllText(logPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{source}]\n{ex}\n\n");
        }
        catch { /* 忽略写日志失败 */ }
    }

    /// <summary>配置 Avalonia 框架（自动检测当前操作系统图形后端并加载内置字体）</summary>
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
