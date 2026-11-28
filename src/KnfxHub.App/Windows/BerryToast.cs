using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Serilog;

namespace KnfxHub.App.Windows;

/// <summary>
/// A small notice in the bottom right corner of the screen, above every
/// window and without taking the focus from the game: the berries'
/// "water now" and "ready", and the Event's new callouts. Gone after a
/// few seconds, or on a click: the left button opens what it speaks of,
/// the right one only puts it away, as read.
/// </summary>
internal static class BerryToast
{
    private static readonly List<Window> Shown = [];

    /// <summary>The application's icon, put in front of its name.</summary>
    private static readonly Lazy<ImageSource?> AppIcon = new(() =>
    {
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri("pack://application:,,,/KnfxHub;component/assets/app-window.png");
            image.DecodePixelWidth = 48;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Best effort: a failure here changes nothing the player could act on.
            System.Diagnostics.Debug.WriteLine(exception);
            return null;
        }
    });

    /// <param name="sound">
    /// False for the Event, which plays its own sound (chosen in its
    /// settings, and once for several callouts).
    /// </param>
    /// <param name="onDismiss">On a right click: the notice is put away as read.</param>
    public static void Show(string title, string text, Action? onClick = null, bool sound = true, Action? onDismiss = null)
    {
        var surface = Application.Current.TryFindResource("SurfaceBrush") as Brush ?? new SolidColorBrush(Color.FromRgb(0x22, 0x24, 0x28));
        var border = Application.Current.TryFindResource("AccentBrush") as Brush ?? Brushes.SteelBlue;
        var fore = Application.Current.TryFindResource("TextBrush") as Brush ?? Brushes.White;
        var muted = Application.Current.TryFindResource("TextMutedBrush") as Brush ?? Brushes.Gray;

        var content = new StackPanel { Margin = new Thickness(14, 10, 14, 12) };
        var header = new StackPanel { Orientation = Orientation.Horizontal };
        if (AppIcon.Value is { } icon)
        {
            header.Children.Add(new Image { Source = icon, Width = 24, Height = 24, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
        }

        header.Children.Add(new TextBlock { Text = "Knfx-Hub · " + title, FontWeight = FontWeights.SemiBold, Foreground = fore, FontSize = 13, VerticalAlignment = VerticalAlignment.Center });
        content.Children.Add(header);
        content.Children.Add(new TextBlock { Text = text, Foreground = muted, FontSize = 12, Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap });

        var window = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = true,
            Width = 320,
            SizeToContent = SizeToContent.Height,
            Cursor = System.Windows.Input.Cursors.Hand,
            Content = new Border
            {
                Background = surface,
                BorderBrush = border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Child = content,
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 12, ShadowDepth = 2, Opacity = 0.4 },
                Margin = new Thickness(8),
            },
        };

        void Close()
        {
            if (Shown.Remove(window))
            {
                window.Close();
                Place();
            }
        }

        window.MouseLeftButtonUp += (_, _) =>
        {
            Close();
            onClick?.Invoke();
        };

        window.MouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            Close();
            onDismiss?.Invoke();
        };

        Shown.Add(window);
        window.Left = -10000;
        window.Show();
        Place();

        if (sound)
        {
            // Said in the log, so a sound heard can be traced to its berry.
            Log.Information("Son Baies : {Title}, {Text}", title, text);

            // The sound and the volume set in the settings, the Event's own.
            Discord.NotificationSound.PlayChosen();
        }

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(12) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(400));
            fade.Completed += (_, _) => Close();
            window.BeginAnimation(UIElement.OpacityProperty, fade);
        };
        timer.Start();
    }

    /// <summary>Stacks the notices upward from the bottom right corner.</summary>
    private static void Place()
    {
        var area = SystemParameters.WorkArea;
        var bottom = area.Bottom - 4;

        foreach (var window in Shown)
        {
            window.UpdateLayout();
            var height = window.ActualHeight > 0 ? window.ActualHeight : 80;
            window.Left = area.Right - window.Width - 4;
            window.Top = bottom - height;
            bottom -= height;
        }
    }
}
