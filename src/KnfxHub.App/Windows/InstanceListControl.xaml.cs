using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using KnfxHub.App.ViewModels;
using KnfxHub.Core.Devices;
using KnfxHub.Core.Guidance;
using Microsoft.Extensions.DependencyInjection;

namespace KnfxHub.App.Windows;

/// <summary>
/// List of phones and their instances. The expected data context
/// is an <see cref="InstanceListViewModel"/>.
///
/// Drag and drop lives here, not in the view model: XAML cannot
/// express it, and there is no selectable container in this list,
/// which is a plain <c>ItemsControl</c>. Only one kind of object
/// moves within it, the instance: devices are no longer sortable.
/// </summary>
public partial class InstanceListControl : UserControl
{
    /// <summary>
    /// Shows the reordering commands. Absent from the first-launch
    /// window, where nothing is open yet.
    /// </summary>
    public static readonly DependencyProperty ShowOrderingProperty =
        DependencyProperty.Register(
            nameof(ShowOrdering),
            typeof(bool),
            typeof(InstanceListControl),
            new PropertyMetadata(true));

    /// <summary>
    /// Shows each device's state spelled out in full, not just
    /// through the color dot.
    ///
    /// True in the startup window: it is where you choose what to
    /// launch, and knowing why a row is missing matters more than
    /// a clean list.
    /// </summary>
    public static readonly DependencyProperty ShowDeviceStatusProperty =
        DependencyProperty.Register(
            nameof(ShowDeviceStatus),
            typeof(bool),
            typeof(InstanceListControl),
            new PropertyMetadata(false));

    /// <summary>
    /// Shows each instance's action buttons. Turned off in the
    /// setup window: there you check what should open, and it is
    /// the "Save and launch" button that decides, not a button per
    /// row.
    /// </summary>
    public static readonly DependencyProperty ShowActionsProperty =
        DependencyProperty.Register(
            nameof(ShowActions),
            typeof(bool),
            typeof(InstanceListControl),
            new PropertyMetadata(true));

    private Point _origin;
    private DeviceGroupViewModel? _pendingDevice;



    public InstanceListControl()
    {
        InitializeComponent();

        // Hidden or closed, the panel takes its outline with it.
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible)
            {
                ClearHover();
            }
        };
        Unloaded += (_, _) =>
        {
            ClearHover();
            _highlight?.Close();
            _highlight = null;
        };
    }

    public bool ShowDeviceStatus
    {
        get => (bool)GetValue(ShowDeviceStatusProperty);
        set => SetValue(ShowDeviceStatusProperty, value);
    }

    public bool ShowOrdering
    {
        get => (bool)GetValue(ShowOrderingProperty);
        set => SetValue(ShowOrderingProperty, value);
    }

    public bool ShowActions
    {
        get => (bool)GetValue(ShowActionsProperty);
        set => SetValue(ShowActionsProperty, value);
    }

    private InstanceListViewModel? ViewModel => DataContext as InstanceListViewModel;

    /// <summary>
    /// The alert line's Help link: one help opens straight away; several are
    /// offered in a small panel of the theme's colours, one line each, the
    /// app named, so a second problem is not hidden behind the first.
    /// </summary>
    private void OnProblemHelp(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: InstanceRowViewModel { Device: { } device } } link)
        {
            return;
        }

        if (device.Helps.Count == 1)
        {
            OpenHelp(device.Helps[0], device.DeviceId);
            return;
        }

        var menu = new Popup
        {
            PlacementTarget = link,
            Placement = PlacementMode.Bottom,
            StaysOpen = false,
            AllowsTransparency = true,
        };

        var items = new StackPanel();

        foreach (var help in device.Helps)
        {
            var item = new Button
            {
                Content = help.Help == HealthHelp.Input
                    ? Core.Localization.Strings.Get("HelpMenuInput")
                    : Core.Localization.Strings.Format("HelpMenuBattery", help.App ?? string.Empty),
                HorizontalContentAlignment = HorizontalAlignment.Left,
            };
            item.SetResourceReference(StyleProperty, "QuietButton");
            item.Click += (_, _) =>
            {
                menu.IsOpen = false;
                OpenHelp(help, device.DeviceId);
            };
            _ = items.Children.Add(item);
        }

        var panel = new Border { Margin = new Thickness(8), Padding = new Thickness(4), BorderThickness = new Thickness(1), Child = items };
        panel.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
        panel.SetResourceReference(Border.BorderBrushProperty, "BevelBrush");
        panel.SetResourceReference(Border.CornerRadiusProperty, "Radius");

        menu.Child = panel;
        menu.IsOpen = true;
    }

    /// <summary>The click setting of the phone, or the battery page of the app the finding names.</summary>
    private void OpenHelp(HealthFinding finding, string deviceId)
    {
        Window help;

        if (finding.Help == HealthHelp.Input)
        {
            help = AppHost.Services.GetRequiredService<InputHelpWindow>();
        }
        else
        {
            help = AppHost.Services.GetRequiredService<SleepHelpWindow>();

            if (help.DataContext is SleepHelpViewModel sleep && finding.App is { } app)
            {
                sleep.App = app;
                sleep.DeviceId = deviceId;
            }
        }

        help.Owner = Window.GetWindow(this);
        _ = help.ShowDialog();
    }

    // ---- The tablet under the pointer -----------------------------------

    private WindowHighlight? _highlight;
    private DeviceGroupViewModel? _hovered;
    private System.Windows.Threading.DispatcherTimer? _leaveTimer;

    /// <summary>
    /// The pointer on a tablet: its frame lights up in the list, and its
    /// game windows get a glowing outline on the screen, so one can tell
    /// which window is which tablet.
    /// </summary>
    private void OnTabletEnter(object sender, MouseEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: InstanceRowViewModel { Device: { } device } }
            || ViewModel is not { } model
            || _heldDevice is not null)
        {
            return;
        }

        _leaveTimer?.Stop();

        if (ReferenceEquals(_hovered, device))
        {
            return;
        }

        if (_hovered is { } previous)
        {
            previous.IsHovered = false;
        }

        _hovered = device;
        device.IsHovered = true;

        try
        {
            _highlight ??= new WindowHighlight(TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue);
            _highlight.Show(model.WindowRectsOf(device.DeviceId));
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // An outline that cannot show changes nothing else.
            System.Diagnostics.Debug.WriteLine(exception);
        }
    }

    /// <summary>Leaving a row: the outline waits a moment, in case the pointer only crosses to the next row of the same tablet.</summary>
    private void OnTabletLeave(object sender, MouseEventArgs e)
    {
        _leaveTimer ??= CreateLeaveTimer();
        _leaveTimer.Stop();
        _leaveTimer.Start();
    }

    private System.Windows.Threading.DispatcherTimer CreateLeaveTimer()
    {
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            ClearHover();
        };
        return timer;
    }

    private void ClearHover()
    {
        if (_hovered is { } device)
        {
            device.IsHovered = false;
        }

        _hovered = null;
        _highlight?.Hide();
    }

    /// <summary>How long a tablet's name must be held before it lifts off.</summary>
    private static readonly TimeSpan LongPress = TimeSpan.FromMilliseconds(350);

    private System.Windows.Threading.DispatcherTimer? _holdTimer;

    /// <summary>The gap the held tablet would land in, 0 before the first block.</summary>
    private int? _deviceGap;

    /// <summary>The blocks of the list, a run of one tablet's rows each, top to bottom, with their rows' containers.</summary>
    private List<(string DeviceId, double Top, double Bottom, List<FrameworkElement> Parts)> _blocks = [];

    /// <summary>Where the held tablet's block stands among the blocks.</summary>
    private int _heldBlock = -1;

    /// <summary>
    /// A tablet's name pressed: held long enough without moving, the
    /// tablet lifts off and follows the pointer.
    /// </summary>
    private void OnDeviceDragPressed(object sender, MouseButtonEventArgs e)
    {
        CancelHold();

        if (sender is not FrameworkElement { DataContext: InstanceRowViewModel { Device: { } device } })
        {
            return;
        }

        _pendingDevice = device;
        _origin = e.GetPosition(this);
        _holdTimer = new System.Windows.Threading.DispatcherTimer { Interval = LongPress };
        _holdTimer.Tick += (_, _) =>
        {
            CancelHold(keepDevice: true);

            if (_pendingDevice is { } held && Mouse.LeftButton == MouseButtonState.Pressed)
            {
                _pendingDevice = null;
                StartDeviceDrag(held);
            }
        };
        _holdTimer.Start();
    }

    private void OnDeviceDragReleased(object sender, MouseButtonEventArgs e)
    {
        CancelHold();
        _pendingDevice = null;
    }

    /// <summary>Moving before the hold is up is an ordinary gesture: no lift-off.</summary>
    private void OnDeviceDragMoved(object sender, MouseEventArgs e)
    {
        if (_holdTimer is null)
        {
            return;
        }

        var moved = e.GetPosition(this) - _origin;

        if (Math.Abs(moved.X) > 6 || Math.Abs(moved.Y) > 6)
        {
            CancelHold();
            _pendingDevice = null;
        }
    }

    private void CancelHold(bool keepDevice = false)
    {
        _holdTimer?.Stop();
        _holdTimer = null;

        if (!keepDevice)
        {
            _pendingDevice = null;
        }
    }

    private DeviceGroupViewModel? _heldDevice;

    /// <summary>Where the pointer was in the list when the tablet lifted.</summary>
    private double _liftY;

    /// <summary>The closed hand shown while a tablet is held, drawn once.</summary>
    private static Cursor? _grabCursor;

    /// <summary>
    /// Lifts the tablet itself: it rises above the others with a shadow and
    /// follows the pointer, held by the list rather than by Windows'
    /// drag-and-drop, whose loop moved things by fits.
    /// </summary>
    private void StartDeviceDrag(DeviceGroupViewModel device)
    {
        if (ViewModel is not { } model)
        {
            return;
        }

        _blocks = Blocks();
        _heldBlock = _blocks.FindIndex(b => string.Equals(b.DeviceId, device.DeviceId, StringComparison.Ordinal));

        if (_heldBlock < 0)
        {
            return;
        }

        ClearHover();

        foreach (var part in _blocks[_heldBlock].Parts)
        {
            Panel.SetZIndex(part, 100);
            part.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 16,
                ShadowDepth = 3,
                Opacity = 0.55,
                Color = Colors.Black,
            };
            Lift(part).Y = 0;
        }

        _liftY = Mouse.GetPosition(RowsList).Y;
        _heldDevice = device;
        _deviceGap = null;
        model.IsReordering = true;
        device.IsDragging = true;

        Mouse.OverrideCursor = GrabCursor();
        MouseMove += OnHeldMove;
        MouseLeftButtonUp += OnHeldUp;
        LostMouseCapture += OnHeldLost;
        PreviewKeyDown += OnHeldKey;

        if (!CaptureMouse())
        {
            EndDeviceDrag();
        }
    }

    /// <summary>The element's own move, made live and without animation.</summary>
    private static TranslateTransform Lift(FrameworkElement part)
    {
        if (part.RenderTransform is not TranslateTransform move || move.IsFrozen)
        {
            move = new TranslateTransform();
            part.RenderTransform = move;
        }

        move.BeginAnimation(TranslateTransform.YProperty, null);
        return move;
    }

    private void OnHeldMove(object sender, MouseEventArgs e)
    {
        if (_heldBlock < 0 || _heldBlock >= _blocks.Count)
        {
            return;
        }

        var pointer = e.GetPosition(RowsList);
        var offset = pointer.Y - _liftY;

        foreach (var part in _blocks[_heldBlock].Parts)
        {
            if (part.RenderTransform is TranslateTransform move)
            {
                move.Y = offset;
            }
        }

        // The gap follows the held tablet's middle, not the pointer: where
        // it was grabbed no longer matters.
        var held = _blocks[_heldBlock];
        var middle = ((held.Top + held.Bottom) / 2) + offset;

        if (GapAt(middle) is { } spot && spot.Gap != _deviceGap)
        {
            _deviceGap = spot.Gap;
            ShiftFor(spot.Gap);
        }
    }

    private async void OnHeldUp(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;

        var device = _heldDevice;
        var gap = _deviceGap;
        var blocks = _blocks;
        var held = _heldBlock;
        var model = ViewModel;

        EndDeviceDrag();

        if (device is null || model is null || gap is not { } at || blocks.Count == 0
            || at == held || at == held + 1)
        {
            return;
        }

        // The gap before a block: above that tablet. After the last: below it.
        var (target, above) = at < blocks.Count ? (blocks[at].DeviceId, true) : (blocks[^1].DeviceId, false);

        try
        {
            await model.MoveDeviceToAsync(device.DeviceId, target, above).ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            model.ShowBanner(exception.Message);
        }
    }

    /// <summary>The pointer taken away, by another window or the system: the tablet goes back.</summary>
    private void OnHeldLost(object sender, MouseEventArgs e)
    {
        if (_heldDevice is not null)
        {
            _deviceGap = null;
            EndDeviceDrag();
        }
    }

    /// <summary>Escape puts the tablet back where it was.</summary>
    private void OnHeldKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            _deviceGap = null;
            EndDeviceDrag();
        }
    }

    /// <summary>Lets go of the tablet: the pointer, the cursor and every block back to normal. Never leaves the mouse held.</summary>
    private void EndDeviceDrag()
    {
        MouseMove -= OnHeldMove;
        MouseLeftButtonUp -= OnHeldUp;
        LostMouseCapture -= OnHeldLost;
        PreviewKeyDown -= OnHeldKey;
        Mouse.OverrideCursor = null;

        var device = _heldDevice;
        _heldDevice = null;

        if (IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }

        ResetShifts();
        _heldBlock = -1;

        if (device is not null)
        {
            device.IsDragging = false;
        }

        if (ViewModel is { } model)
        {
            model.IsReordering = false;
        }
    }

    /// <summary>
    /// A closed hand, as a real cursor: drawn once from a small shape into
    /// a 32-pixel cursor file. Windows has no grabbing hand of its own.
    /// </summary>
    private static Cursor GrabCursor()
    {
        if (_grabCursor is not null)
        {
            return _grabCursor;
        }

        try
        {
            const int Size = 32;
            var fist = Geometry.Parse(
                "M 5,7.5 A 1.8,1.8 0 0 1 8.4,6.6 A 1.8,1.8 0 0 1 11.8,6.6 A 1.8,1.8 0 0 1 15.2,6.6 A 1.8,1.8 0 0 1 18.4,8 "
                + "L 18.4,14 C 18.4,18 15.8,20.5 12,20.5 L 10.5,20.5 C 7.5,20.5 5.6,18.8 4.6,16.4 L 2.6,12.2 "
                + "A 1.7,1.7 0 0 1 5.4,10.6 L 5.8,11.2 Z "
                + "M 8.4,6.6 L 8.4,10 M 11.8,6.6 L 11.8,10 M 15.2,6.6 L 15.2,10");

            var visual = new DrawingVisual();

            using (var context = visual.RenderOpen())
            {
                context.PushTransform(new ScaleTransform(1.3, 1.3));
                context.DrawGeometry(Brushes.White, new Pen(Brushes.Black, 1.2) { LineJoin = PenLineJoin.Round }, fist);
                context.Pop();
            }

            var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(Size, Size, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            var pixels = new byte[Size * Size * 4];
            bitmap.CopyPixels(pixels, Size * 4, 0);

            using var file = new System.IO.MemoryStream();
            using (var writer = new System.IO.BinaryWriter(file, System.Text.Encoding.ASCII, leaveOpen: true))
            {
                var maskRow = 4;
                var imageBytes = 40 + (Size * Size * 4) + (Size * maskRow);

                // Cursor file header, one image, hotspot on the knuckles.
                writer.Write((short)0);
                writer.Write((short)2);
                writer.Write((short)1);
                writer.Write((byte)Size);
                writer.Write((byte)Size);
                writer.Write((byte)0);
                writer.Write((byte)0);
                writer.Write((short)14);
                writer.Write((short)12);
                writer.Write(imageBytes);
                writer.Write(22);

                // The image: a 32-bit bitmap, bottom row first, then an empty mask.
                writer.Write(40);
                writer.Write(Size);
                writer.Write(Size * 2);
                writer.Write((short)1);
                writer.Write((short)32);
                writer.Write(0);
                writer.Write(Size * Size * 4);
                writer.Write(0);
                writer.Write(0);
                writer.Write(0);
                writer.Write(0);

                for (var y = Size - 1; y >= 0; y--)
                {
                    writer.Write(pixels, y * Size * 4, Size * 4);
                }

                writer.Write(new byte[Size * maskRow]);
            }

            file.Position = 0;
            _grabCursor = new Cursor(file);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Best effort: a failure here changes nothing the player could act on.
            _grabCursor = Cursors.Hand;
        }

        return _grabCursor;
    }

    /// <summary>Each run of one tablet's rows, with where it stands in the list.</summary>
    private List<(string DeviceId, double Top, double Bottom, List<FrameworkElement> Parts)> Blocks()
    {
        var blocks = new List<(string DeviceId, double Top, double Bottom, List<FrameworkElement> Parts)>();

        for (var i = 0; i < RowsList.Items.Count; i++)
        {
            if (RowsList.Items[i] is not InstanceRowViewModel row
                || RowsList.ItemContainerGenerator.ContainerFromIndex(i) is not FrameworkElement container
                || !container.IsVisible)
            {
                continue;
            }

            var bounds = container.TransformToAncestor(RowsList).TransformBounds(new Rect(container.RenderSize));

            if (blocks.Count > 0 && !row.IsRunStart && string.Equals(blocks[^1].DeviceId, row.DeviceId, StringComparison.Ordinal))
            {
                blocks[^1].Parts.Add(container);
                blocks[^1] = (row.DeviceId, blocks[^1].Top, bounds.Bottom, blocks[^1].Parts);
            }
            else
            {
                blocks.Add((row.DeviceId, bounds.Top, bounds.Bottom, [container]));
            }
        }

        return blocks;
    }

    /// <summary>
    /// Makes room for the held tablet where it would land: the tablets
    /// between its old place and the gap slide up or down by its height,
    /// smoothly, as the pointer moves.
    /// </summary>
    private void ShiftFor(int gap)
    {
        if (_heldBlock < 0 || _heldBlock >= _blocks.Count)
        {
            return;
        }

        var held = _blocks[_heldBlock];

        // Its height with the space after it: the step every other block takes.
        var step = _heldBlock + 1 < _blocks.Count
            ? _blocks[_heldBlock + 1].Top - held.Top
            : held.Bottom - held.Top + 10;

        for (var k = 0; k < _blocks.Count; k++)
        {
            if (k == _heldBlock)
            {
                continue;
            }

            double offset = 0;

            if (gap > _heldBlock + 1 && k > _heldBlock && k < gap)
            {
                offset = -step;
            }
            else if (gap < _heldBlock && k >= gap && k < _heldBlock)
            {
                offset = step;
            }

            foreach (var part in _blocks[k].Parts)
            {
                Slide(part, offset);
            }
        }
    }

    private static void Slide(FrameworkElement part, double offset)
    {
        if (part.RenderTransform is not TranslateTransform move || move.IsFrozen)
        {
            move = new TranslateTransform();
            part.RenderTransform = move;
        }

        var animation = new System.Windows.Media.Animation.DoubleAnimation(offset, TimeSpan.FromMilliseconds(140))
        {
            EasingFunction = new System.Windows.Media.Animation.QuadraticEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut },
        };

        move.BeginAnimation(TranslateTransform.YProperty, animation);
    }

    /// <summary>Every block back in its own place, at once: the list sorts itself next.</summary>
    private void ResetShifts()
    {
        foreach (var part in _blocks.SelectMany(b => b.Parts))
        {
            if (part.RenderTransform is TranslateTransform move && !move.IsFrozen)
            {
                move.BeginAnimation(TranslateTransform.YProperty, null);
                move.Y = 0;
            }

            part.Opacity = 1;
            part.Effect = null;
            Panel.SetZIndex(part, 0);
        }

        _blocks = [];
    }

    /// <summary>The gap nearest the pointer, and where its line goes.</summary>
    private (int Gap, double Y)? GapAt(double y)
    {
        if (_blocks.Count == 0)
        {
            return null;
        }

        var gap = _blocks.Count(b => (b.Top + b.Bottom) / 2 < y);

        var lineY = gap == 0 ? _blocks[0].Top - 3
            : gap == _blocks.Count ? _blocks[^1].Bottom + 3
            : (_blocks[gap - 1].Bottom + _blocks[gap].Top) / 2;

        return (gap, lineY);
    }

    /// <summary>
    /// Applies the name being typed, or gives it up.
    ///
    /// The field writes on lost focus, which is what a TextBox does by
    /// default, and nothing was bound to Enter. Applying a new name
    /// therefore meant clicking somewhere else, and pressing Enter looked
    /// like the rename had been ignored.
    /// </summary>
    private void OnRenameKey(object sender, KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (sender is not TextBox field
            || BindingOperations.GetBindingExpression(field, TextBox.TextProperty) is not { } binding)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            binding.UpdateSource();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            // Puts the stored name back in the field. Without it, giving up
            // on a half typed name means remembering the old one and typing
            // it again.
            binding.UpdateTarget();
            e.Handled = true;
        }
    }

    /// <summary>
    /// Opens the steps to follow on the phone that is not answering.
    ///
    /// Here rather than in the view model, as everywhere else a window
    /// is opened in this application. The brand travels with it: the
    /// help otherwise asks discovery, which on an unreachable phone
    /// would answer with somebody else's brand or with nothing.
    /// </summary>
    private void OnDeviceHelp(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: DeviceGroupViewModel device })
        {
            return;
        }

        var help = AppHost.Services.GetRequiredService<HelpWindow>();

        help.OpenFor(device.Manufacturer);
        // At the top: the row says to open wireless debugging, the first
        // step, and opening on the fixes further down hid it (2026-10-26).
        help.OpenOn(OfflineAdvice.HelpOpensOnCable(device.Connection));
        help.Owner = Window.GetWindow(this);
        help.ShowDialog();
    }
}
