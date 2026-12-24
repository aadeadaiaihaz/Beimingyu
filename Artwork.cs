using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Beimingyu;

internal static class Paint
{
    public static Color ColorOf(string color) => (Color)ColorConverter.ConvertFromString(color);
    public static SolidColorBrush Ink(string color) => new(ColorOf(color));
    public static LinearGradientBrush Fade(string start, string end, double angle = 90) =>
        new(ColorOf(start), ColorOf(end), angle);
}

internal class Sea : FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h), 19, 19));
        dc.DrawRectangle(Paint.Fade("#E3F4F6", "#AFDDE7", 8), null, new Rect(0, 0, w, h));
        double scale = h / 210;
        dc.PushTransform(new TranslateTransform(w - 560 * scale, 0));
        dc.PushTransform(new ScaleTransform(scale, scale));
        void Shape(string path, Brush fill) => dc.DrawGeometry(fill, null, Geometry.Parse(path));
        dc.DrawEllipse(Paint.Ink("#FFEBC9"), null, new Point(420, 98), 60, 60);
        Shape("M-1200 204 Q100 224 205 134 Q260 94 300 121 Q348 146 402 123 Q469 84 580 64 L580 220 H-1200Z", Paint.Ink("#70FFFFFF"));
        Shape("M-1200 214 Q160 198 228 141 C303 82 387 184 479 115 Q520 80 580 78 L580 220 H-1200Z", Paint.Ink("#82C4D4"));
        // A breaching whale with a pale underside and a swept pectoral fin.
        dc.PushTransform(new RotateTransform(-14, 334, 110));
        Shape("M162 139 C191 132 217 143 239 128 C283 97 272 45 386 48 C415 49 444 62 451 76 Q449 98 419 111 C377 137 336 126 307 130 C270 136 218 162 169 145 Z", Paint.Fade("#245477", "#0E8097", 65));
        Shape("M451 76 Q413 105 346 103 Q309 108 265 135 C318 115 364 147 422 109 Q447 97 451 76Z", Paint.Ink("#E4F7F5"));
        Shape("M184 143 C167 120 139 118 122 120 Q144 127 148 146 Q142 157 117 165 C144 170 171 160 184 143Z", Paint.Ink("#236482"));
        Shape("M324 100 Q335 95 349 104 Q322 146 271 153 Q302 133 324 100Z", Paint.Fade("#176783", "#144660"));
        Shape("M258 109 Q255 90 249 87 Q270 86 278 94Z", Paint.Ink("#215475"));
        dc.DrawEllipse(Paint.Ink("#D3EEF0"), null, new Point(391, 88), 2, 2);
        for (int i = 0; i < 5; i++)
        {
            double x = 353 + i * 10;
            var line = FormattableString.Invariant($"M{x} 106 q15 6 36 {3 - i * 2}");
            dc.DrawGeometry(null, new Pen(Paint.Ink("#89BDCB"), 0.85), Geometry.Parse(line));
        }
        dc.Pop();
        Shape("M-1000 230 Q45 218 155 175 C234 138 291 144 362 164 C475 198 462 107 580 115 L580 220 H-1000Z", Paint.Fade("#57B1C4", "#308BA7", 0));
        Shape("M-1000 235 Q100 225 193 193 C322 141 362 235 482 164 Q524 142 580 138 V220 H-1000Z", Paint.Fade("#217E9D", "#154566", 8));
        for (int i = 0; i < 13; i++)
        {
            dc.PushTransform(new TranslateTransform(0, i * 4));
            dc.DrawGeometry(null, new Pen(Paint.Ink("#50E0FFFF"), 0.8),
                Geometry.Parse("M-120 220 C96 226 189 133 309 169 S503 115 580 134"));
            dc.Pop();
        }
        var random = new Random(29);
        for (int i = 0; i < 68; i++)
        {
            double x = 118 + random.NextDouble() * 163;
            double y = 163 + random.NextDouble() * 30 - Math.Sin((x - 118) / 163 * Math.PI) * random.NextDouble() * 42;
            double radius = 0.5 + random.NextDouble() * 1.5;
            dc.DrawEllipse(Paint.Ink("#BDFFFFFF"), null, new Point(x, y), radius, radius);
        }
        Shape("M129 71 Q141 66 147 72 Q152 65 164 66 Q151 69 148 76 Q142 71 129 71 M169 51 Q176 48 183 51 Q188 46 196 46 Q188 48 183 54 Q178 50 169 51", Paint.Ink("#498399"));
        dc.Pop();
        dc.Pop();
        dc.DrawRectangle(new LinearGradientBrush(new GradientStopCollection
        {
            new(Paint.ColorOf("#E3F4F6"),0),new(Paint.ColorOf("#E3F4F6"),0.29),
            new(Paint.ColorOf("#00E3F4F6"),0.61)
        }, 0), null, new Rect(0, 0, w, h));
        dc.Pop();
    }
}

internal class ResponsePlot : FrameworkElement
{
    public Color Accent { get; set; } = Paint.ColorOf("#007C8F");
    public bool Dark { get; set; }
    public Equalizer? Curve { get; set; }
    public int Selected { get; set; } = -1;
    public Action<int>? Pick { get; set; }
    public Action<int, double>? DragBand { get; set; }
    double X(double hz) => 41 + Math.Log10(hz / 20) / 3 * (ActualWidth - 62);
    double Y(double db) => 10 + (6 - db) / 21 * (ActualHeight - 36);

    public ResponsePlot()
    {
        MouseLeftButtonDown += (_, e) =>
        {
            if (Curve == null) return;
            var p = e.GetPosition(this);
            int index = Enumerable.Range(0, 5).MinBy(i => Math.Abs(X(Curve.Bands[i].Hz) - p.X));
            Pick?.Invoke(index);
            if (DragBand != null && Selected == index && Math.Abs(X(Curve.Bands[index].Hz) - p.X) < 16)
                CaptureMouse();
        };
        MouseLeftButtonUp += (_, _) => ReleaseMouseCapture();
        MouseMove += (_, e) =>
        {
            if (!IsMouseCaptured || Curve == null || Selected < 0) return;
            var p = e.GetPosition(this);
            int frequency = (int)Math.Round(20 * Math.Pow(1000, Math.Clamp((p.X - 41) / (ActualWidth - 62), 0, 1)));
            double target = 6 - (p.Y - 10) * 21 / (ActualHeight - 36);
            var current = Curve.Bands[Selected];
            var moved = Curve.Bands.ToArray();
            moved[Selected] = current with { Hz = frequency, GainRaw = 0 };
            double others = Response(Curve with { Bands = moved }, frequency);
            DragBand?.Invoke(frequency, Math.Round(Math.Clamp(target - others, -12, 3), 1));
        };
    }

    // Magnitude of cascaded peaking biquads, using a 48 kHz design rate.
    public static double Response(Equalizer eq, double hz)
    {
        const double omega = 2 * Math.PI / 48000;
        double total = eq.Preamp / 60d;
        foreach (var band in eq.Bands)
        {
            double a = Math.Pow(10, band.Gain / 40);
            double diff = Math.Cos(omega * hz) - Math.Cos(omega * band.Hz);
            double slope = Math.Sin(omega * band.Hz) * Math.Sin(omega * hz) / (2 * band.Q);
            total += 10 * Math.Log10((diff * diff + slope * slope * a * a) / (diff * diff + slope * slope / (a * a)));
        }
        return total;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth < 80 || ActualHeight < 45) return;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        var line = new Pen(Paint.Ink(Dark ? "#344750" : "#E5EBF0"), 1);
        void Label(string caption, double x, double y)
        {
            var text = new FormattedText(caption, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Segoe UI"), 11, Paint.Ink(Dark ? "#A7BAC5" : "#63768A"), VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(text, new Point(x - text.Width / 2, y - 7));
        }
        foreach (int db in new[] { 6, 0, -6, -12 })
        {
            dc.DrawLine(db == 0 ? new Pen(Paint.Ink(Dark ? "#697F8A" : "#B7C9D5"), 1) : line, new Point(41, Y(db)), new Point(X(20000), Y(db)));
            Label(db > 0 ? "+6" : db.ToString(), 16, Y(db));
        }
        foreach (int hz in new[] { 20, 50, 100, 200, 500, 1000, 2000, 5000, 10000, 20000 })
        {
            dc.DrawLine(line, new Point(X(hz), 10), new Point(X(hz), Y(-15)));
            Label(hz < 1000 ? hz.ToString() : hz / 1000 + "k", X(hz), ActualHeight - 10);
        }
        if (Curve is null) return;
        double HeightAt(double f) => Y(Math.Clamp(Response(Curve, f), -15, 6));
        var path = new PathFigure { StartPoint = new Point(X(20), HeightAt(20)) };
        for (int i = 1; i <= 400; i++)
        {
            double hz = 20 * Math.Pow(1000, i / 400d);
            path.Segments.Add(new LineSegment(new Point(X(hz), HeightAt(hz)), true));
        }
        var fill = path.Clone();
        fill.Segments.Add(new LineSegment(new Point(X(20000), Y(-15)), false));
        fill.Segments.Add(new LineSegment(new Point(X(20), Y(-15)), false));
        var accent = new SolidColorBrush(Accent);
        var fillBrush = new LinearGradientBrush(Color.FromArgb(72, Accent.R, Accent.G, Accent.B),
            Color.FromArgb(2, Accent.R, Accent.G, Accent.B), 90);
        dc.DrawGeometry(fillBrush, null, new PathGeometry([fill]));
        dc.DrawGeometry(null, new Pen(accent, 2.4), new PathGeometry([path]));
        for (int i = 0; i < 5; i++)
        {
            double hz = Curve.Bands[i].Hz;
            var center = new Point(X(hz), HeightAt(hz));
            if (Selected == i) dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(48, Accent.R, Accent.G, Accent.B)), null, center, 12, 12);
            dc.DrawEllipse(Selected == i ? accent : Brushes.White, new Pen(accent, 2), center, 5, 5);
        }
    }
}
