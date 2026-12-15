using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace ItzCyrusMacro;

/// <summary>Lightweight animated star field and nebula background built with WPF drawing primitives.</summary>
public sealed class GalaxyBackground : FrameworkElement
{
    private readonly record struct Star(double X, double Y, double Radius, double Phase, double Speed, byte Tint);
    private readonly Star[] _stars;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private bool _animationEnabled = true;
    private int _starCount = 150;

    public GalaxyBackground()
    {
        var random = new Random(7331);
        _stars = Enumerable.Range(0, 260)
            .Select(_ => new Star(random.NextDouble(), random.NextDouble(), 0.55 + random.NextDouble() * 1.65,
                random.NextDouble() * Math.PI * 2, 0.25 + random.NextDouble() * 1.2, (byte)random.Next(170, 256)))
            .ToArray();
        IsHitTestVisible = false;
        Loaded += (_, _) => UpdateRenderingSubscription();
        Unloaded += (_, _) => CompositionTarget.Rendering -= OnRendering;
    }

    public bool AnimationEnabled
    {
        get => _animationEnabled;
        set
        {
            if (_animationEnabled == value) return;
            _animationEnabled = value;
            UpdateRenderingSubscription();
            InvalidateVisual();
        }
    }

    public int StarCount
    {
        get => _starCount;
        set
        {
            _starCount = Math.Clamp(value, 20, _stars.Length);
            InvalidateVisual();
        }
    }

    private void UpdateRenderingSubscription()
    {
        CompositionTarget.Rendering -= OnRendering;
        if (IsLoaded && _animationEnabled)
            CompositionTarget.Rendering += OnRendering;
    }

    private void OnRendering(object? sender, EventArgs e) => InvalidateVisual();

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        double width = ActualWidth;
        double height = ActualHeight;
        if (width <= 0 || height <= 0) return;

        dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(6, 8, 20)), null, new Rect(0, 0, width, height));
        double t = _clock.Elapsed.TotalSeconds;

        DrawNebula(dc, width * (0.25 + 0.025 * Math.Sin(t * 0.10)), height * 0.30,
            Math.Min(width, height) * 0.60, Color.FromArgb(48, 94, 58, 190));
        DrawNebula(dc, width * (0.78 + 0.035 * Math.Cos(t * 0.075)), height * 0.70,
            Math.Min(width, height) * 0.55, Color.FromArgb(35, 18, 123, 191));
        DrawNebula(dc, width * (0.48 + 0.03 * Math.Sin(t * 0.055 + 1)), height * 0.52,
            Math.Min(width, height) * 0.42, Color.FromArgb(24, 132, 65, 171));

        int count = Math.Min(_starCount, _stars.Length);
        for (int i = 0; i < count; i++)
        {
            Star star = _stars[i];
            double twinkle = _animationEnabled ? 0.68 + 0.32 * Math.Sin(t * star.Speed + star.Phase) : 0.88;
            double x = star.X * width;
            double y = star.Y * height;
            if (_animationEnabled)
            {
                x = (x + Math.Sin(t * 0.035 + star.Phase) * 5 + width) % width;
                y = (y + Math.Cos(t * 0.028 + star.Phase) * 3 + height) % height;
            }
            byte alpha = (byte)Math.Clamp(star.Tint * twinkle, 25, 255);
            Color color = i % 7 == 0
                ? Color.FromArgb(alpha, 167, 193, 255)
                : Color.FromArgb(alpha, 226, 235, 255);
            dc.DrawEllipse(new SolidColorBrush(color), null, new Point(x, y), star.Radius, star.Radius);
            if (i % 31 == 0)
            {
                var glow = new SolidColorBrush(Color.FromArgb((byte)(alpha * 0.24), 143, 166, 255));
                dc.DrawEllipse(glow, null, new Point(x, y), star.Radius * 3.8, star.Radius * 3.8);
            }
        }
    }

    private static void DrawNebula(DrawingContext dc, double x, double y, double radius, Color color)
    {
        var brush = new RadialGradientBrush
        {
            Center = new Point(0.5, 0.5),
            GradientOrigin = new Point(0.42, 0.38),
            RadiusX = 0.5,
            RadiusY = 0.5
        };
        brush.GradientStops.Add(new GradientStop(color, 0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(color.A * 0.35), color.R, color.G, color.B), 0.48));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1));
        dc.DrawEllipse(brush, null, new Point(x, y), radius, radius * 0.72);
    }
}
