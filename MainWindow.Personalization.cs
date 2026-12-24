using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using Microsoft.Win32;

namespace Beimingyu;

public partial class MainWindow
{
    private Personalization currentSettings = new();
    private bool darkTheme;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    private void InitializePersonalization(Personalization settings, string message)
    {
        currentSettings = settings;
        UsageNotice.IsExpanded = settings.NoticeExpanded;
        UsageNotice.Expanded += SaveNoticeState;
        UsageNotice.Collapsed += SaveNoticeState;
        SourceInitialized += (_, _) => UpdateTitleBar();
        AboutVersion.Text = Localization.T("版本 ") + typeof(MainWindow).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        AccentChoice.ItemsSource = new[] { "#007C8F", "#4C68C1", "#814C9C", "#A34759", "#A55B31", "#3C7963", "#384C60" };
        FontChoice.ItemsSource = Fonts.SystemFontFamilies.Select(font => font.Source)
            .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        ShowPersonalSettings(settings);
        ImageSource? wallpaper = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(settings.Wallpaper))
                wallpaper = Personalization.ReadImage(settings.Wallpaper);
        }
        catch (Exception error) when (Personalization.CanReport(error))
        {
            message = Localization.T("无法载入背景图片，请重新选择。");
        }
        ApplyAppearance(settings, wallpaper);
        PersonalStatus.Text = message;
    }

    private void SaveNoticeState(object sender, RoutedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, UsageNotice)) return;
        var settings = currentSettings with { NoticeExpanded = UsageNotice.IsExpanded };
        try
        {
            settings.Save();
            currentSettings = settings;
            UsageNoticeStatus.Visibility = Visibility.Collapsed;
        }
        catch (Exception error) when (Personalization.CanReport(error))
        {
            UsageNoticeStatus.Text = Localization.T("未能保存展开状态。 ") + error.Message;
            UsageNoticeStatus.Visibility = Visibility.Visible;
        }
    }

    private void ShowPersonalSettings(Personalization settings)
    {
        LanguageChoice.SelectedIndex = settings.Language switch { "en" => 1, "ja" => 2, "ko" => 3, _ => 0 };
        AccentChoice.Text = settings.Accent ?? new Personalization().Accent;
        DarkChoice.IsChecked = settings.Theme == "dark";
        LightChoice.IsChecked = settings.Theme != "dark";
        FontChoice.Text = settings.Font ?? new Personalization().Font;
        WallpaperInput.Text = settings.Wallpaper ?? "";
        WallpaperOpacity.Value = Math.Clamp(settings.WallpaperOpacity, 0, 100);
        FitWallpaper.IsChecked = settings.WallpaperFit;
        StartupPicture.Text = settings.StartupImage ?? "";
        StartupVideo.Text = settings.StartupVideo ?? "";
        StartupSeconds.Text = Math.Clamp(settings.StartupSeconds, 1, 60).ToString();
        MuteStartup.IsChecked = settings.StartupMuted;
        StartupChoice.SelectedIndex = settings.StartupMode switch { "image" => 1, "video" => 2, _ => 0 };
        UpdateStartupOptions();
    }

    private void ApplyAppearance(Personalization settings, ImageSource? wallpaper)
    {
        ApplyTheme(settings.Theme == "dark");
        Personalization.TryAccent(settings.Accent, out Color accent);
        static double Linear(byte component)
        {
            double value = component / 255d;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
        double luminance = 0.2126 * Linear(accent.R) + 0.7152 * Linear(accent.G) + 0.0722 * Linear(accent.B);
        Resources["AccentBrush"] = new SolidColorBrush(accent);
        Resources["AccentText"] = luminance > 0.179 ? Brushes.Black : Brushes.White;
        FontFamily = new FontFamily(string.IsNullOrWhiteSpace(settings.Font) ? new Personalization().Font : settings.Font);
        WallpaperLayer.Source = wallpaper;
        WallpaperLayer.Opacity = Math.Clamp(settings.WallpaperOpacity, 0, 100) / 100d;
        WallpaperLayer.Stretch = settings.WallpaperFit ? Stretch.Uniform : Stretch.UniformToFill;
        Plot.Accent = Preview.Accent = accent;
        Plot.InvalidateVisual();
        Preview.InvalidateVisual();
    }

    private void ApplyTheme(bool dark)
    {
        darkTheme = dark;
        Resources["CanvasBrush"] = Paint.Ink(dark ? "#11191F" : "#F5F8FA");
        Resources["SurfaceBrush"] = Paint.Ink(dark ? "#19242C" : "#FFFFFF");
        Resources["ControlBrush"] = Paint.Ink(dark ? "#25333E" : "#EDF3F6");
        Resources["EdgeBrush"] = Paint.Ink(dark ? "#32444F" : "#DBE4EA");
        Resources["MainText"] = Paint.Ink(dark ? "#E9F1F4" : "#162D41");
        Resources["MutedText"] = Paint.Ink(dark ? "#A7BAC5" : "#536C7D");
        Plot.Dark = Preview.Dark = dark;
        Plot.InvalidateVisual();
        Preview.InvalidateVisual();
        UpdateTitleBar();
    }

    private void UpdateTitleBar()
    {
        IntPtr handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;
        int enabled = darkTheme ? 1 : 0;
        if (DwmSetWindowAttribute(handle, 20, ref enabled, sizeof(int)) != 0)
            DwmSetWindowAttribute(handle, 19, ref enabled, sizeof(int));
    }

    private void ThemeChanged(object sender, RoutedEventArgs e)
    {
        if (Plot == null || DarkChoice == null) return;
        ApplyTheme(DarkChoice.IsChecked == true);
        Navigate(activePage, scrollToTop: false);
        UpdateView();
    }

    private Personalization ReadPersonalSettings()
    {
        string accent = AccentChoice.Text.Trim();
        if (!Personalization.TryAccent(accent, out _))
            throw new ArgumentException(Localization.T("请输入六位十六进制主题色，例如 #007C8F。"));
        string mode = StartupChoice.SelectedIndex switch { 1 => "image", 2 => "video", _ => "off" };
        if (!int.TryParse(StartupSeconds.Text, out int seconds) || seconds is < 1 or > 60)
        {
            if (mode == "image") throw new ArgumentException(Localization.T("图片显示时长须为 1 至 60 秒。"));
            seconds = Math.Clamp(currentSettings.StartupSeconds, 1, 60);
        }
        return currentSettings with
        {
            Accent = accent,
            Language = LanguageChoice.SelectedIndex switch { 1 => "en", 2 => "ja", 3 => "ko", _ => "zh-CN" },
            Theme = DarkChoice.IsChecked == true ? "dark" : "light",
            Font = string.IsNullOrWhiteSpace(FontChoice.Text) ? new Personalization().Font : FontChoice.Text.Trim(),
            Wallpaper = WallpaperInput.Text.Trim(),
            WallpaperOpacity = (int)WallpaperOpacity.Value,
            WallpaperFit = FitWallpaper.IsChecked == true,
            StartupMode = mode,
            StartupImage = StartupPicture.Text.Trim(),
            StartupVideo = StartupVideo.Text.Trim(),
            StartupSeconds = seconds,
            StartupMuted = MuteStartup.IsChecked == true
        };
    }

    private void SavePersonal(object sender, RoutedEventArgs e)
    {
        try
        {
            var settings = ReadPersonalSettings();
            var wallpaper = settings.Wallpaper.Length > 0 ? Personalization.ReadImage(settings.Wallpaper) : null;
            if (settings.StartupMode == "image") Personalization.ReadImage(settings.StartupImage);
            if (settings.StartupMode == "video" && !File.Exists(Personalization.ResolveFile(settings.StartupVideo)))
                throw new ArgumentException(Localization.T("请选择有效的启动视频文件。"));
            settings.Save();
            bool languageChanged = settings.Language != currentSettings.Language;
            currentSettings = settings;
            if (languageChanged)
            {
                try
                {
                    string executable = Environment.ProcessPath ?? throw new InvalidOperationException();
                    var start = new System.Diagnostics.ProcessStartInfo(executable)
                    {
                        UseShellExecute = false,
                        WorkingDirectory = AppContext.BaseDirectory
                    };
                    start.ArgumentList.Add("--restart-from");
                    start.ArgumentList.Add(Environment.ProcessId.ToString());
                    using var restarted = System.Diagnostics.Process.Start(start)
                        ?? throw new InvalidOperationException();
                    Application.Current.Shutdown();
                    return;
                }
                catch (Exception error) when (Personalization.CanReport(error) || error is System.ComponentModel.Win32Exception)
                {
                    PersonalStatus.Text = Localization.T("设置已保存，请手动重新打开应用以切换语言。");
                    return;
                }
            }
            ApplyAppearance(settings, wallpaper);
            Navigate(activePage, scrollToTop: false);
            UpdateView();
            PersonalStatus.Text = Localization.T("设置已保存到 UserSettings.json。");
        }
        catch (Exception error) when (Personalization.CanReport(error))
        {
            PersonalStatus.Text = Localization.T("保存失败。 ") + error.Message;
        }
    }

    private void ResetPersonal(object sender, RoutedEventArgs e)
    {
        ShowPersonalSettings(new());
        PersonalStatus.Text = Localization.T("已填入默认设置，保存后应用。");
    }

    private void PreviewStartup(object sender, RoutedEventArgs e)
    {
        try
        {
            var settings = ReadPersonalSettings();
            if (settings.StartupMode == "off")
            {
                PersonalStatus.Text = Localization.T("请选择图片或视频作为启动画面。");
                return;
            }
            var screen = new StartupScreen(settings) { Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            screen.ShowDialog();
            if (screen.Failed) PersonalStatus.Text = Localization.T("无法播放此视频，请检查格式或 Windows 媒体组件。");
        }
        catch (Exception error) when (Personalization.CanReport(error))
        {
            PersonalStatus.Text = Localization.T("无法预览。 ") + error.Message;
        }
    }

    private TextBox MediaInput(object sender) => (((Button)sender).Tag as string) switch
    {
        "image" => StartupPicture,
        "video" => StartupVideo,
        _ => WallpaperInput
    };

    private void ChooseMedia(object sender, RoutedEventArgs e)
    {
        var input = MediaInput(sender);
        var dialog = new OpenFileDialog
        {
            Filter = input == StartupVideo ? Localization.T("视频文件") + "|*.mp4;*.m4v;*.wmv;*.avi;*.mov" : Localization.T("图片文件") + "|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == true) input.Text = dialog.FileName;
    }

    private void ClearMedia(object sender, RoutedEventArgs e) => MediaInput(sender).Clear();
    private void StartupChanged(object sender, SelectionChangedEventArgs e) => UpdateStartupOptions();

    private void UpdateStartupOptions()
    {
        if (PictureOptions == null || VideoOptions == null) return;
        PictureOptions.Visibility = StartupChoice.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
        VideoOptions.Visibility = StartupChoice.SelectedIndex == 2 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void PersonalClick(object sender, RoutedEventArgs e) => Navigate(3);
    internal void OpenPersonalization() => Navigate(3);
    private void AboutClick(object sender, RoutedEventArgs e) => Navigate(4);
}
