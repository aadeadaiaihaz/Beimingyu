using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.IO;

namespace Beimingyu;

internal sealed class StartupScreen : Window
{
    public bool Failed { get; private set; }

    public StartupScreen(Personalization settings)
    {
        Title = Localization.T("北溟鱼 · 启动画面");
        Width = Math.Min(1080, SystemParameters.WorkArea.Width);
        Height = Math.Min(680, SystemParameters.WorkArea.Height);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Background = Brushes.Black;
        PreviewKeyDown += (_, e) => { e.Handled = true; Close(); };
        PreviewMouseDown += (_, e) => { e.Handled = true; Close(); };
        var timer = new DispatcherTimer();
        timer.Tick += (_, _) => { Failed = settings.StartupMode == "video"; Close(); };
        Closed += (_, _) => timer.Stop();

        if (settings.StartupMode == "image")
        {
            Content = new Image { Source = Personalization.ReadImage(settings.StartupImage), Stretch = Stretch.Uniform };
            timer.Interval = TimeSpan.FromSeconds(Math.Clamp(settings.StartupSeconds, 1, 60));
            ContentRendered += (_, _) => timer.Start();
        }
        else
        {
            string path = Personalization.ResolveFile(settings.StartupVideo);
            if (!File.Exists(path)) throw new FileNotFoundException(Localization.T("找不到启动视频。"), path);
            var player = new MediaElement
            {
                LoadedBehavior = MediaState.Manual,
                UnloadedBehavior = MediaState.Close,
                Stretch = Stretch.Uniform,
                IsMuted = settings.StartupMuted
            };
            Content = player;
            timer.Interval = TimeSpan.FromSeconds(12);
            player.MediaOpened += (_, _) => timer.Stop();
            player.MediaEnded += (_, _) => Close();
            player.MediaFailed += (_, _) => { Failed = true; Close(); };
            Closed += (_, _) => player.Close();
            ContentRendered += (_, _) =>
            {
                timer.Start();
                player.Source = new Uri(path);
                player.Play();
            };
        }
        Loaded += (_, _) => { Activate(); Focus(); Keyboard.Focus(this); };
    }
}
