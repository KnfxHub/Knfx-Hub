using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using KnfxHub.App.Services;

namespace KnfxHub.App.Windows;

/// <summary>
/// A small restart button in each game window's title bar, just left of
/// its minimize button: the same restart as the tablet row's arrow. Each
/// is a tiny window owned by the game window, so it stays with it, above
/// it only, and follows it as it moves.
/// </summary>
internal sealed class TitleRestartButtons
{
    private readonly GameLauncher _launcher;
    private readonly Dictionary<nint, (Window Button, string Key)> _buttons = [];
    private readonly Dictionary<nint, (FrameworkElement Wifi, Path[] Arcs, FrameworkElement Usb)> _wifi = [];
    private readonly Dictionary<nint, (bool Wifi, int? Bars)> _links = [];
    private readonly DispatcherTimer _follow;

    public TitleRestartButtons(GameLauncher launcher)
    {
        _launcher = launcher;

        // Following the windows: often enough that a window being dragged
        // keeps its button, cheap enough to be forgotten.
        _follow = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(40) };
        _follow.Tick += (_, _) => Follow();
        _follow.Start();
    }

    /// <summary>Matches the buttons to the windows open now. Called with the watch.</summary>
    public void Refresh()
    {
        IReadOnlyList<(nint Handle, string Key, bool Wifi, int? WifiBars)> targets;

        try
        {
            targets = _launcher.TitleButtonTargets();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Best effort: a failure here changes nothing the player could act on.
            System.Diagnostics.Debug.WriteLine(exception);
            return;
        }

        var wanted = targets.ToDictionary(t => t.Handle, t => t.Key);

        _links.Clear();

        foreach (var target in targets)
        {
            _links[target.Handle] = (target.Wifi, target.WifiBars);
        }

        foreach (var gone in _buttons.Keys.Where(h => !wanted.ContainsKey(h)).ToList())
        {
            _buttons[gone].Button.Close();
            _buttons.Remove(gone);
            _wifi.Remove(gone);
        }

        foreach (var (handle, key) in wanted)
        {
            if (_buttons.TryGetValue(handle, out var held))
            {
                if (held.Key != key)
                {
                    _buttons[handle] = (held.Button, key);
                }

                continue;
            }

            var button = Create(handle, key);

            if (button is not null)
            {
                _buttons[handle] = (button, key);
            }
        }

        Follow();
    }

    public void Close()
    {
        _follow.Stop();

        foreach (var (button, _) in _buttons.Values)
        {
            button.Close();
        }

        _buttons.Clear();
        _wifi.Clear();
    }

    private Window? Create(nint owner, string key)
    {
        // As quiet as the title's own text and Windows' buttons: a soft grey
        // and fine strokes. Bright white and thick, they outshone the title (2026-11-24).
        var accent = new SolidColorBrush(Color.FromArgb(0xB4, 0xFF, 0xFF, 0xFF));
        accent.Freeze();
        // The hover of Windows' own title buttons: a faint white wash.
        var hover = new SolidColorBrush(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF));
        hover.Freeze();

        var icon = new Path
        {
            // The row's own arrow that loops back.
            Data = Geometry.Parse("M 11.5,4.5 A 4.5,4.5 0 1 0 12,8.5 M 11.5,1.8 V 4.5 H 8.8"),
            Stroke = accent,
            StrokeThickness = 1.15,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,

            // Stretched to its box, so the arrow sits in the middle of the
            // hover square: drawn as is, it leant to the bottom right.
            Stretch = Stretch.Uniform,
            Width = 12,
            Height = 12,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var face = new Border
        {
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(4),
            Width = 26,
            Height = 22,
            Child = icon,
            Cursor = System.Windows.Input.Cursors.Hand,
            ToolTip = KnfxHub.Core.Localization.Strings.Get("RestartTip"),
        };

        face.MouseEnter += (_, _) => face.Background = hover;
        face.MouseLeave += (_, _) => face.Background = Brushes.Transparent;

        // The Wi-Fi as the tablets draw it: a dot and three arcs, lit up
        // to its strength. Hidden over USB.
        var muted = Application.Current.TryFindResource("TextMutedBrush") as Brush ?? Brushes.Gray;
        Path Arc(string data) => new()
        {
            Data = Geometry.Parse(data),
            Stroke = accent,
            StrokeThickness = 1.2,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
        };
        Path[] arcs =
        [
            Arc("M 5.88,10.88 A 3,3 0 0 1 10.12,10.88"),
            Arc("M 3.76,8.76 A 6,6 0 0 1 12.24,8.76"),
            Arc("M 1.64,6.64 A 9,9 0 0 1 14.36,6.64"),
        ];
        var canvas = new Canvas { Width = 16, Height = 15 };
        canvas.Children.Add(new Ellipse { Width = 2.6, Height = 2.6, Fill = accent, Margin = new Thickness(6.7, 11.7, 0, 0) });

        foreach (var arc in arcs)
        {
            canvas.Children.Add(arc);
        }

        var wifi = new Viewbox
        {
            Child = canvas,
            Width = 13,
            Height = 12,
            Margin = new Thickness(0, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed,
            ToolTip = "Wi-Fi",
        };
        // USB: the usual trident.
        var plug = new Canvas { Width = 16, Height = 16 };
        Path Line(string data) => new()
        {
            Data = Geometry.Parse(data),
            Stroke = accent,
            StrokeThickness = 1.0,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
        };
        plug.Children.Add(Line("M 8,2.8 V 12.2"));
        plug.Children.Add(new Path { Data = Geometry.Parse("M 8,0.6 L 9.7,3.2 H 6.3 Z"), Fill = accent });
        plug.Children.Add(Line("M 8,10.2 L 4.6,8.2 V 6.2"));
        plug.Children.Add(new Rectangle { Width = 2.2, Height = 2.2, Fill = accent, Margin = new Thickness(3.5, 4.2, 0, 0) });
        plug.Children.Add(Line("M 8,8.6 L 11.4,6.6 V 5.2"));
        plug.Children.Add(new Ellipse { Width = 2.4, Height = 2.4, Fill = accent, Margin = new Thickness(10.2, 3, 0, 0) });
        plug.Children.Add(new Ellipse { Width = 3.2, Height = 3.2, Fill = accent, Margin = new Thickness(6.4, 12.2, 0, 0) });

        var usb = new Viewbox
        {
            Child = plug,
            Width = 13,
            Height = 13,
            Margin = new Thickness(0, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = Visibility.Collapsed,
            ToolTip = "USB",
        };

        _wifi[owner] = (wifi, arcs, usb);
        _ = muted;

        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        face.Width = 26;
        row.Children.Add(wifi);
        row.Children.Add(usb);
        row.Children.Add(face);

        var window = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)),
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = false,
            Width = 49,
            Height = 22,
            Left = -20000,
            Top = -20000,
            Content = row,
        };

        face.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;

            if (_buttons.TryGetValue(owner, out var current))
            {
                _ = _launcher.RestartByKeyAsync(current.Key);
            }
        };

        try
        {
            var helper = new WindowInteropHelper(window) { Owner = owner };
            window.SourceInitialized += (_, _) =>
            {
                var handle = new WindowInteropHelper(window).Handle;
                var style = GetWindowLong(handle, GwlExStyle);
                _ = SetWindowLong(handle, GwlExStyle, style | WsExToolWindow | WsExNoActivate);
            };
            window.Show();
            _ = helper;
            return window;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Best effort: a failure here changes nothing the player could act on.
            System.Diagnostics.Debug.WriteLine(exception);
            window.Close();
            return null;
        }
    }

    /// <summary>Puts each button in its window's title bar, or hides it while the window cannot show it.</summary>
    private void Follow()
    {
        foreach (var (owner, (button, _)) in _buttons)
        {
            var handle = new WindowInteropHelper(button).Handle;

            if (handle == 0)
            {
                continue;
            }

            if (!IsWindow(owner) || !IsWindowVisible(owner) || IsIconic(owner) || !GetWindowRect(owner, out var rect))
            {
                _ = ShowWindow(handle, SwHide);
                continue;
            }

            var shown = ShowWifi(owner);
            var scale = GetDpiForWindow(owner) / 96.0;

            if (scale <= 0)
            {
                scale = 1;
            }

            // Windows' title bar: an invisible 7-pixel border, then three
            // 46-pixel buttons, about 31 pixels high, all at 96 dpi.
            var width = (int)Math.Round((shown ? 49 : 28) * scale);
            var height = (int)Math.Round(22 * scale);
            var zoomed = IsZoomed(owner);
            var border = zoomed ? 0 : (int)Math.Round(7 * scale);
            var top = zoomed ? Math.Max(rect.Top, rect.Top + (int)Math.Round(7 * scale)) : rect.Top;
            var caption = (int)Math.Round(31 * scale);

            var x = rect.Right - border - (int)Math.Round(3 * 46 * scale) - width - (int)Math.Round(4 * scale);
            var y = top + Math.Max(0, (caption - height) / 2);

            _ = SetWindowPos(handle, 0, x, y, width, height, SwpNoActivate | SwpNoZOrder | SwpShowWindow);
        }
    }

    /// <summary>Shows the USB plug or the Wi-Fi fan, lit to its strength; true while one is shown.</summary>
    private bool ShowWifi(nint owner)
    {
        if (!_wifi.TryGetValue(owner, out var wifi))
        {
            return false;
        }

        if (!_links.TryGetValue(owner, out var link))
        {
            wifi.Wifi.Visibility = Visibility.Collapsed;
            wifi.Usb.Visibility = Visibility.Collapsed;
            return false;
        }

        if (!link.Wifi)
        {
            wifi.Wifi.Visibility = Visibility.Collapsed;
            wifi.Usb.Visibility = Visibility.Visible;
            return true;
        }

        wifi.Usb.Visibility = Visibility.Collapsed;

        // Not read yet: the fan, all lit, rather than nothing.
        var strength = link.Bars ?? 4;

        // Four bars of strength over three arcs: the dot alone at one.
        var lit = Math.Clamp(strength - 1, 0, 3);

        for (var i = 0; i < wifi.Arcs.Length; i++)
        {
            wifi.Arcs[i].Opacity = i < lit ? 1 : 0.3;
        }

        wifi.Wifi.Visibility = Visibility.Visible;
        return true;
    }

    private const int GwlExStyle = -20;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExNoActivate = 0x08000000;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;
    private const int SwHide = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(nint handle, out Rect rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindow(nint handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(nint handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(nint handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsZoomed(nint handle);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(nint handle, int command);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint handle, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(nint handle, int index, int value);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(nint handle, nint after, int x, int y, int width, int height, uint flags);
}
