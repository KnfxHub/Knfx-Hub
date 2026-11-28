using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using KnfxHub.Core.Windows;

namespace KnfxHub.App.Windows;

/// <summary>
/// A glowing outline drawn around game windows on the screen, over
/// everything and letting every click through: the list shows which
/// windows belong to the tablet under the pointer.
/// </summary>
internal sealed class WindowHighlight
{
    private const int Thickness = 4;

    private readonly List<Window> _frames = [];
    private readonly Brush _brush;

    public WindowHighlight(Brush brush)
    {
        _brush = brush;
    }

    /// <summary>Outlines these rectangles, in screen pixels; none hides the outline.</summary>
    public void Show(IReadOnlyList<ScreenRect> rects)
    {
        while (_frames.Count < rects.Count)
        {
            _frames.Add(NewFrame());
        }

        for (var i = 0; i < _frames.Count; i++)
        {
            var frame = _frames[i];

            if (i >= rects.Count)
            {
                frame.Hide();
                continue;
            }

            var rect = rects[i];

            if (!frame.IsVisible)
            {
                frame.Show();
            }

            var handle = new WindowInteropHelper(frame).Handle;

            _ = SetWindowPos(
                handle,
                HwndTopmost,
                rect.X - Thickness,
                rect.Y - Thickness,
                rect.Width + (Thickness * 2),
                rect.Height + (Thickness * 2),
                SwpNoActivate | SwpShowWindow);
        }
    }

    public void Hide()
    {
        foreach (var frame in _frames)
        {
            frame.Hide();
        }
    }

    public void Close()
    {
        foreach (var frame in _frames)
        {
            frame.Close();
        }

        _frames.Clear();
    }

    private Window NewFrame()
    {
        var frame = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = true,
            Focusable = false,
            IsHitTestVisible = false,
            Width = 10,
            Height = 10,
            Left = -20000,
            Top = -20000,
            Content = new Border
            {
                BorderBrush = _brush,
                BorderThickness = new Thickness(Thickness),
                CornerRadius = new CornerRadius(6),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = (_brush as SolidColorBrush)?.Color ?? Colors.DodgerBlue,
                    BlurRadius = 14,
                    ShadowDepth = 0,
                    Opacity = 0.9,
                },
            },
        };

        frame.SourceInitialized += (_, _) =>
        {
            // Clicks go through to the game, and the outline never takes the focus.
            var handle = new WindowInteropHelper(frame).Handle;
            var style = GetWindowLong(handle, GwlExStyle);
            _ = SetWindowLong(handle, GwlExStyle, style | WsExTransparent | WsExToolWindow | WsExNoActivate | WsExLayered);
        };

        return frame;
    }

    private const int GwlExStyle = -20;
    private const int WsExTransparent = 0x00000020;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExLayered = 0x00080000;
    private const int WsExNoActivate = 0x08000000;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;
    private static readonly nint HwndTopmost = -1;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint handle, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(nint handle, int index, int value);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(nint handle, nint after, int x, int y, int width, int height, uint flags);
}
