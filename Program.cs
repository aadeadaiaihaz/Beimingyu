using System.Windows;

namespace Beimingyu;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--restart-from" && int.TryParse(args[1], out int processId))
        {
            try
            {
                using var previous = System.Diagnostics.Process.GetProcessById(processId);
                if (!previous.WaitForExit(15000)) return;
            }
            catch (ArgumentException) { }
        }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var (settings, message) = Personalization.Load();
        Localization.SetLanguage(settings.Language);
        message = Localization.T(message);
        if (args.Length == 0 && settings.StartupMode is "image" or "video")
        {
            try
            {
                var screen = new StartupScreen(settings);
                screen.ShowDialog();
                if (screen.Failed) message = Localization.T("无法播放启动视频，已进入主界面。");
            }
            catch (Exception error) when (Personalization.CanReport(error))
            {
                message = Localization.T("无法打开启动画面，已进入主界面。");
            }
        }
        var window = new MainWindow(settings, message);
        if (args.Length == 2 && args[0] == "--restart-from")
            window.Loaded += (_, _) => window.OpenPersonalization();
        app.MainWindow = window;
        app.ShutdownMode = ShutdownMode.OnMainWindowClose;
        app.Run(window);
    }
}
