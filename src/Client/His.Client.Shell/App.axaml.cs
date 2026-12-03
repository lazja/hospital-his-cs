// ============================================================================
// 文件职责：Avalonia 应用程序生命周期管理 (App.axaml.cs)
// 作用说明：加载全局主题样式 (App.axaml)，并在应用就绪后创建主窗口 MainWindow，
//          将界面 (View) 与逻辑/状态 (MainWindowViewModel) 通过 DataContext 绑定起来。
// ============================================================================
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using His.Client.Shell.ViewModels;
using His.Client.Shell.Views;

namespace His.Client.Shell;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        var vm = new MainWindowViewModel();

        // 拦截 UI 线程未处理异常，避免整个窗口直接闪退
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            Program.LogCrash("UIThread.UnhandledException", e.Exception);
            vm.StatusMessage = $"界面操作异常：{e.Exception.Message}（详情见 crash.log）";
            e.Handled = true;
        };

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = vm
            };
        }
        base.OnFrameworkInitializationCompleted();
    }
}
