using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace ItzCyrusMacro;

/// <summary>
/// Transparent, mouse-click-through crosshair overlay spanning the virtual desktop.
/// It does not inject into games, read game memory, or alter game processes.
/// </summary>
public sealed class CrosshairOverlayWindow : Window
{
    private const int GwlExStyle = -20;
    private const long WsExTransparent = 0x00000020L;
    private const long WsExToolWindow = 0x00000080L;
    private const long WsExNoActivate = 0x08000000L;
    private static readonly IntPtr HwndTopmost = new(-1);
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpShowWindow = 0x0040;

    private readonly Canvas _canvas = new();
    private string _shape = "Classic Plus";
    private Color _color = Color.FromRgb(167, 139, 250);
    private double _size = 12;
    private double _gap = 5;
    private double _thickness = 2;
    private double _opacity = 0.95;
    private double _offsetX;
    private double _offsetY;

    public CrosshairOverlayWindow()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;

        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = Math.Max(1, SystemParameters.VirtualScreenWidth);
        Height = Math.Max(1, SystemParameters.VirtualScreenHeight);

        _canvas.IsHitTestVisible = false;
        Content = _canvas;
        SizeChanged += (_, _) => Redraw();
        Loaded += (_, _) => Redraw();
    }

    public void ApplySettings(string shape, Color color, double size, double gap,
        double thickness, double opacity, double offsetX, double offsetY)
    {
        _shape = shape;
        _color = color;
        _size = Math.Clamp(size, 3, 60);
        _gap = Math.Clamp(gap, 0, 30);
        _thickness = Math.Clamp(thickness, 1, 8);
        _opacity = Math.Clamp(opacity, 0.1, 1);
        _offsetX = Math.Clamp(offsetX, -1000, 1000);
        _offsetY = Math.Clamp(offsetY, -1000, 1000);
        Redraw();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        long style = GetWindowLongPtr(hwnd, GwlExStyle).ToInt64();
        style |= WsExTransparent | WsExToolWindow | WsExNoActivate;
        SetWindowLongPtr(hwnd, GwlExStyle, new IntPtr(style));
        SetWindowPos(hwnd, HwndTopmost, 0, 0, 0, 0,
            SwpNoMove | SwpNoSize | SwpNoActivate | SwpShowWindow);
    }

    private void Redraw()
    {
        if (!IsLoaded && _canvas.ActualWidth <= 0) return;
        _canvas.Children.Clear();
        // Anchor the reticle to the primary display even when the virtual desktop spans multiple monitors.
        double centerX = SystemParameters.PrimaryScreenWidth / 2 - SystemParameters.VirtualScreenLeft + _offsetX;
        double centerY = SystemParameters.PrimaryScreenHeight / 2 - SystemParameters.VirtualScreenTop + _offsetY;
        var brush = new SolidColorBrush(_color) { Opacity = _opacity };
        var glow = new DropShadowEffect
        {
            Color = _color,
            BlurRadius = 7,
            ShadowDepth = 0,
            Opacity = 0.68
        };

        void AddLine(double x1, double y1, double x2, double y2, double? width = null)
        {
            var line = new Line
            {
                X1 = centerX + x1,
                Y1 = centerY + y1,
                X2 = centerX + x2,
                Y2 = centerY + y2,
                Stroke = brush,
                StrokeThickness = width ?? _thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Effect = glow,
                IsHitTestVisible = false
            };
            _canvas.Children.Add(line);
        }

        void AddDot(double radius)
        {
            var dot = new Ellipse
            {
                Width = radius * 2,
                Height = radius * 2,
                Fill = brush,
                Effect = glow,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(dot, centerX - radius);
            Canvas.SetTop(dot, centerY - radius);
            _canvas.Children.Add(dot);
        }

        void AddCircle(double radius, bool filled = false)
        {
            var circle = new Ellipse
            {
                Width = radius * 2,
                Height = radius * 2,
                Stroke = brush,
                StrokeThickness = _thickness,
                Fill = filled ? brush : Brushes.Transparent,
                Effect = glow,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(circle, centerX - radius);
            Canvas.SetTop(circle, centerY - radius);
            _canvas.Children.Add(circle);
        }

        switch (_shape)
        {
            case "Dot":
                AddDot(Math.Max(2, _thickness * 1.15));
                break;
            case "Circle":
                AddCircle(_size);
                break;
            case "Circle + Dot":
                AddCircle(_size);
                AddDot(Math.Max(1.7, _thickness * 0.9));
                break;
            case "Diamond":
            {
                var diamond = new Polygon
                {
                    Points = new PointCollection
                    {
                        new(centerX, centerY - _size),
                        new(centerX + _size, centerY),
                        new(centerX, centerY + _size),
                        new(centerX - _size, centerY)
                    },
                    Stroke = brush,
                    StrokeThickness = _thickness,
                    Fill = Brushes.Transparent,
                    Effect = glow,
                    IsHitTestVisible = false
                };
                _canvas.Children.Add(diamond);
                AddDot(Math.Max(1.2, _thickness * 0.65));
                break;
            }
            case "Square":
            {
                var square = new Rectangle
                {
                    Width = _size * 1.8,
                    Height = _size * 1.8,
                    Stroke = brush,
                    StrokeThickness = _thickness,
                    Fill = Brushes.Transparent,
                    Effect = glow,
                    IsHitTestVisible = false
                };
                Canvas.SetLeft(square, centerX - square.Width / 2);
                Canvas.SetTop(square, centerY - square.Height / 2);
                _canvas.Children.Add(square);
                AddDot(Math.Max(1.2, _thickness * 0.65));
                break;
            }
            case "Diagonal Cross":
                AddLine(-_size, -_size, -_gap, -_gap);
                AddLine(_gap, _gap, _size, _size);
                AddLine(-_size, _size, -_gap, _gap);
                AddLine(_gap, -_gap, _size, -_size);
                break;
            case "T-Shape":
                AddLine(-_size, 0, -_gap, 0);
                AddLine(_gap, 0, _size, 0);
                AddLine(0, -_size, 0, -_gap);
                AddDot(Math.Max(1, _thickness * 0.55));
                break;
            case "Tactical Ring":
                AddCircle(_size * 0.8);
                AddLine(-_size * 1.65, 0, -_size * 1.05, 0);
                AddLine(_size * 1.05, 0, _size * 1.65, 0);
                AddLine(0, -_size * 1.65, 0, -_size * 1.05);
                AddLine(0, _size * 1.05, 0, _size * 1.65);
                AddDot(Math.Max(1, _thickness * 0.55));
                break;
            default: // Classic Plus
                AddLine(-(_gap + _size), 0, -_gap, 0);
                AddLine(_gap, 0, _gap + _size, 0);
                AddLine(0, -(_gap + _size), 0, -_gap);
                AddLine(0, _gap, 0, _gap + _size);
                break;
        }
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter,
        int x, int y, int width, int height, uint flags);
}
