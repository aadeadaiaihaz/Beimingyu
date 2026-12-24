using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Beimingyu;

public partial class MainWindow : Window
{
    static readonly string[] Labels = [Localization.T("关闭"), Localization.T("基础降噪"), Localization.T("通透"), Localization.T("抗风噪"), Localization.T("自适应")];
    static readonly string[] Icons =
    [
        "M5 5 L19 19 M19 5 L5 19",
        "M2 10 V14 M6 6 V18 M10 3 V21 M14 7 V17 M18 5 V19 M22 10 V14",
        "M2 9 Q8 12 2 15 M7 6 Q16 12 7 18 M22 9 Q16 12 22 15 M17 6 Q8 12 17 18",
        "M2 8 H14 A3 3 0 1 0 11 5 M3 12 H20 A2 2 0 1 0 18 10 M2 16 H14 A3 3 0 1 1 11 19",
        "M2 12 H5 L8 5 L12 19 L16 8 L19 12 H22"
    ];
    readonly DispatcherTimer monitor = new() { Interval = TimeSpan.FromSeconds(6) };
    Task polling = Task.CompletedTask;
    Edge2? device;
    ulong? address;
    bool usb, busy, editing, dirty, closed, valid = true;
    Equalizer draft = Equalizer.Flat();
    int selected;
    int activePage;

    internal MainWindow(Personalization settings, string settingsMessage)
    {
        InitializeComponent();
        InitializePersonalization(settings, settingsMessage);
        foreach (int mode in new[] { 0, 2, 1, 3, 4 })
        {
            var panel = new StackPanel();
            var drawing = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(Icons[mode]),
                StrokeThickness = 1.8,
                StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Width = 24,
                Height = 24,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            drawing.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, new System.Windows.Data.Binding("Foreground")
            { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Button), 1) });
            panel.Children.Add(drawing);
            panel.Children.Add(new TextBlock
            {
                Text = Labels[mode], Margin = new Thickness(2, 8, 2, 0),
                TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 140
            });
            var button = Tile(panel, mode);
            button.Click += async (_, _) => await Execute(() => device!.ChangeMode(mode), Localization.T("耳机返回的模式为") + Labels[mode]);
            Modes.Children.Add(button);
        }
        for (int i = 0; i < 5; i++)
        {
            var tile = Tile("", i);
            tile.Click += (_, _) => Choose((int)tile.Tag);
            Bands.Children.Add(tile);
        }
        Plot.Pick = Choose;
        Plot.DragBand = (hz, gain) =>
        {
            if (!valid) return;
            Frequency.Text = hz.ToString();
            Gain.Text = gain.ToString("0.0", CultureInfo.InvariantCulture);
        };
        Preview.Pick = i => { Navigate(1); Choose(i); };
        Navigate(0);
        Choose(0);
        UpdateView();
        monitor.Tick += (_, _) => { if (!busy) polling = Scan(false); };
        Loaded += async (_, _) => { await Scan(true); if (!closed) monitor.Start(); };
        Closed += (_, _) => { closed = true; monitor.Stop(); if (!busy) device?.Dispose(); };
    }

    static Button Tile(object content, int value) => new()
    {
        Content = content,
        Tag = value,
        Margin = new Thickness(4, 0, 4, 0),
        Padding = new Thickness(5, 12, 5, 12)
    };

    void Highlight(Button button, bool on, bool nav = false)
    {
        button.Background = on ? (Brush)Resources["AccentBrush"] : nav ? Brushes.Transparent : (Brush)Resources["ControlBrush"];
        button.Foreground = (Brush)Resources[on ? "AccentText" : "MainText"];
        button.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
    }

    void Navigate(int page, bool scrollToTop = true)
    {
        activePage = page;
        var pages = new[] { Home, EqPage, LinkPage, PersonalPage, AboutPage };
        var buttons = new[] { HomeNav, EqNav, LinkNav, PersonalNav, AboutNav };
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].Visibility = i == page ? Visibility.Visible : Visibility.Collapsed;
            Highlight(buttons[i], i == page, true);
        }
        TitleText.Text = new[] { Localization.T("设备概览"), Localization.T("均衡器"), Localization.T("连接管理"), Localization.T("设置与个性化"), Localization.T("关于") }[page];
        Sync.Visibility = page < 3 ? Visibility.Visible : Visibility.Collapsed;
        DeviceFooter.Visibility = page < 3 ? Visibility.Visible : Visibility.Collapsed;
        if (scrollToTop) Scroll.ScrollToTop();
    }
    void HomeClick(object sender, RoutedEventArgs e) => Navigate(0);
    void EqClick(object sender, RoutedEventArgs e) => Navigate(1);
    void LinkClick(object sender, RoutedEventArgs e) => Navigate(2);
    async void Reload(object sender, RoutedEventArgs e) => await Scan(true);
    void OpenHub(object sender, RoutedEventArgs e) => Launch("https://hub.moondroplab.com/");
    void OpenBluetooth(object sender, RoutedEventArgs e) => Launch("ms-settings:bluetooth");
    void Launch(string uri)
    {
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
        catch { Notice.Text = Localization.T("无法打开链接，请检查系统默认应用"); }
    }

    async Task Scan(bool force)
    {
        if (busy || closed) return;
        busy = true;
        if (force) Sync.IsEnabled = false;
        if (force) Notice.Text = Localization.T("正在检查 USB 和蓝牙连接…");
        try
        {
            var current = await Task.Run(() => (Usb: UsbHid.Find() != null, Address: Bluetooth.Find()));
            bool changed = address != current.Address || usb != current.Usb;
            usb = current.Usb;
            address = current.Address;
            if (force || changed)
            {
                if (!dirty && device?.Curve != null) draft = device.Curve;
                device?.Dispose();
                device = null;
                UpdateView();
                if (address is ulong found)
                {
                    Notice.Text = Localization.T("正在读取耳机设置…");
                    device = await Task.Run(() =>
                    {
                        var edge = new Edge2(new Bluetooth(found));
                        try { edge.Load(); return edge; }
                        catch { edge.Dispose(); throw; }
                    });
                    if (!dirty) ResetDraft();
                    Notice.Text = dirty ? Localization.T("已连接，保留了本地草稿。撤销修改可载入耳机曲线。") : Localization.T("已读取耳机设置");
                }
                else Notice.Text = usb ? Localization.T("USB 有线优先。可先编辑 EQ 草稿，拔线连上蓝牙后写入耳机。") : Localization.T("请在 Windows 蓝牙设置中连接 EDGE 2");
            }
            else if (device != null)
            {
                await Task.Run(device.Refresh);
            }
        }
        catch (Exception error) { Disconnect(error); }
        finally { Finish(); }
    }

    void Disconnect(Exception error)
    {
        device?.Dispose();
        device = null;
        string reason = error is TimeoutException ? Localization.T("耳机未应答") : error.Message;
        Notice.Text = Localization.F("控制连接失败 · {0}。请退出手机端应用后重新读取。", reason);
    }

    void Finish()
    {
        busy = false;
        if (closed) { device?.Dispose(); return; }
        UpdateView();
    }

    async Task Execute(Action action, string success, bool writing = false)
    {
        var target = device;
        await polling;
        if (busy || device == null || target != device) return;
        busy = true;
        UpdateView();
        Notice.Text = Localization.T("正在等待耳机确认…");
        try
        {
            await Task.Run(action);
            if (writing) ResetDraft();
            Notice.Text = success;
        }
        catch (InvalidOperationException e) { Notice.Text = e.Message; }
        catch (Exception e) { Disconnect(e); }
        finally { Finish(); }
    }

    static string PresetName(int id) => id switch
    {
        63 => Localization.T("自定义"),
        0 => Localization.T("默认"),
        >= 1 and <= 4 => Localization.F("预设 {0}", id),
        _ => Localization.T("未知预设")
    };

    void UpdateView()
    {
        Sync.IsEnabled = !busy;
        Indicator.Fill = Paint.Ink(device != null ? "#199D83" : usb ? "#C88826" : "#8297AA");
        Connection.Text = device != null ? (usb ? Localization.T("USB-C  ·  蓝牙控制") : Localization.T("蓝牙已连接")) +
            (device.Battery >= 0 ? Localization.F("   /   电量 {0}%", device.Battery) : "") : usb ? Localization.T("USB-C  ·  已检测到设备") : Localization.T("等待连接");
        UsbState.Text = usb ? Localization.T("已识别 EDGE 2 的 USB 接口。有线模式下可编辑 EQ 草稿。") : Localization.T("未检测到 EDGE 2 的 USB 接口");
        BluetoothState.Text = device != null ? Localization.F("控制已连接    /    固件 {0}", device.Firmware) :
            address.HasValue ? Localization.T("蓝牙已连接，控制通道未就绪") : Localization.T("等待连接");
        ModeLabel.Text = device?.Mode is >= 0 and < 5 ? Labels[device.Mode] : Localization.T("等待耳机状态");
        foreach (Button tile in Modes.Children)
        {
            Highlight(tile, device?.Mode == (int)tile.Tag);
            tile.IsEnabled = !busy && device?.Mode >= 0;
        }
        PresetInfo.Text = device?.Presets.Length > 0 ? Localization.T("点击即可切换") : Localization.T("连接蓝牙后读取预设");
        var ids = device?.Presets ?? [];
        if (!PresetList.Children.Cast<Button>().Select(button => (byte)(int)button.Tag).SequenceEqual(ids))
        {
            PresetList.Children.Clear();
            foreach (byte id in ids)
            {
                var tile = Tile(PresetName(id), id);
                tile.Padding = new Thickness(15, 8, 15, 8);
                tile.Click += async (_, _) => await Execute(() => device!.Select(id), Localization.T("耳机已切换到") + PresetName(id));
                PresetList.Children.Add(tile);
            }
        }
        PresetList.Visibility = ids.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (Button tile in PresetList.Children)
        {
            tile.IsEnabled = !busy;
            Highlight(tile, (int)tile.Tag == device?.Active);
        }
        Redraw();
    }

    void Choose(int index)
    {
        if (!valid) return;
        selected = index;
        editing = true;
        var band = draft.Bands[index];
        Frequency.Text = band.Hz.ToString();
        Gain.Text = band.Gain.ToString("0.0##", CultureInfo.InvariantCulture);
        Quality.Text = band.Q.ToString("0.0###", CultureInfo.InvariantCulture);
        Preamp.Text = (draft.Preamp / 60d).ToString("0.0##", CultureInfo.InvariantCulture);
        editing = false;
        valid = true;
        Redraw();
    }

    static bool Number(string input, double min, double max, out double value) =>
        double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value >= min && value <= max;

    void Edit(object sender, TextChangedEventArgs e)
    {
        if (editing || !IsInitialized) return;
        dirty = true;
        valid = false;
        if (int.TryParse(Frequency.Text, out int hz) && hz is >= 20 and <= 20000 &&
            Number(Gain.Text, -12, 3, out double gain) && Number(Quality.Text, 0.2, 10, out double q) &&
            Number(Preamp.Text, -12, 0, out double preamp))
        {
            var bands = draft.Bands.ToArray();
            bands[selected] = Band.Create(hz, q, gain);
            draft = new((short)Math.Round(preamp * 60), bands);
            valid = true;
        }
        Redraw();
    }

    void Redraw()
    {
        Plot.Curve = draft;
        Plot.Selected = selected;
        Plot.InvalidateVisual();
        Preview.Curve = draft;
        Preview.InvalidateVisual();
        HomePreset.Text = dirty ? Localization.T("本地草稿") : device?.Curve == null ? Localization.T("离线预览") :
            device.Active == 63 ? Localization.T("自定义") : Localization.T("自定义曲线  ·  当前为") + PresetName(device.Active);
        DraftInfo.Text = dirty ? Localization.T("本地草稿") : device?.Curve == null ? Localization.T("离线预览") : Localization.T("耳机自定义曲线");
        foreach (Button tile in Bands.Children)
        {
            int i = (int)tile.Tag;
            var b = draft.Bands[i];
            tile.Content = $"{b.Hz} Hz\n{b.Gain:+0.0;-0.0;0.0} dB";
            Highlight(tile, selected == i);
        }
        Hint.Text = valid ? device == null ? Localization.T("可拖动圆点调节频率和增益。连接蓝牙后可写入，关闭窗口会清除草稿。") :
            Localization.T("可拖动圆点调节频率和增益。写入会覆盖耳机的自定义曲线并启用它。") :
            Localization.T("频率 20–20000 Hz，增益 −12 至 +3 dB，Q 值 0.2–10，前级 −12 至 0 dB。");
        Hint.Foreground = valid ? (Brush)Resources["MutedText"] : Paint.Ink(darkTheme ? "#FFB394" : "#B75029");
        Write.IsEnabled = !busy && valid && dirty && device?.Curve != null && device.Presets.Contains((byte)63);
    }

    void ResetDraft()
    {
        draft = device?.Curve ?? Equalizer.Flat();
        dirty = false;
        valid = true;
        Choose(selected);
    }
    void Undo(object sender, RoutedEventArgs e) => ResetDraft();

    async void ApplyClick(object sender, RoutedEventArgs e)
    {
        var snapshot = draft;
        EqPage.IsEnabled = false;
        try { await Execute(() => device!.Apply(snapshot), Localization.T("自定义曲线已写入并回读确认"), true); }
        finally { EqPage.IsEnabled = true; }
    }
}
