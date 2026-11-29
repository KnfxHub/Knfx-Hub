using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

using Microsoft.Extensions.DependencyInjection;

using PkmHub.App.Services;
using PkmHub.App.ViewModels;
using PkmHub.Core.Settings;
using PkmHub.Core.Windows;
using PkmHub.Infrastructure.Adb;

using Serilog;

namespace PkmHub.App.Windows;

/// <summary>
/// The configurator: a floating window, above the game windows, that the
/// shortcut shows or hides. Closing it does not quit the application.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design", "CA1001", Justification = "The Event's reader is disposed when the window closes, as a window ends.")]
public partial class ConfiguratorWindow : Window
{
    private readonly ConfiguratorViewModel _viewModel;
    private readonly GameLauncher _launcher;
    private readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromSeconds(3) };

    private bool _quitting;

    public ConfiguratorWindow(
        ConfiguratorViewModel viewModel,
        GameLauncher launcher,
        WindowPlacements placements,
        AdbDeviceWatch adbWatch)
    {
        _viewModel = viewModel;
        _launcher = launcher;
        _placements = placements;
        _adbWatch = adbWatch;

        InitializeComponent();

        // Where the settings were opened from, to go back there on a second
        // click of their icon.
        TabDevices.Checked += (_, _) => _beforeSettings = TabDevices;
        TabGuide.Checked += (_, _) => _beforeSettings = TabGuide;
        TabBerries.Checked += (_, _) => _beforeSettings = TabBerries;
        TabSwarms.Checked += (_, _) => _beforeSettings = TabSwarms;
        TabCapture.Checked += (_, _) => _beforeSettings = TabCapture;
        DataContext = viewModel;

        // The Capture tab: a calculator, with nothing to read or save.
        CapturePage.DataContext = new CaptureViewModel();

        // The Essaims tab: its own model, reading from the start so the sound
        // and the badge come wherever the player is in the app.
        SwarmsPage.DataContext = _swarms;
        Loaded += (_, _) => _swarms.Start();

        // The top bar: the four tabs, or in their place the way back
        // (in a guide, and in the settings).
        foreach (var tab in new[] { TabDevices, TabGuide, TabBerries, TabSwarms, TabCapture, TabGeneral })
        {
            tab.Checked += (_, _) => UpdateTopBar();
        }
        _viewModel.Guides.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(GuidesViewModel.IsPageShown))
            {
                UpdateTopBar();
            }
        };
        PageScroll.LayoutUpdated += (_, _) => FillPage();
        Closed += (_, _) => _swarms.Dispose();
        TabSwarms.Checked += (_, _) => _swarms.MarkSeen();
        _swarms.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(PkmHub.App.Discord.SwarmsViewModel.Unseen))
            {
                return;
            }

            // Seen at once only when the Event tab is in front of the player.
            if (IsActive && TabSwarms.IsChecked == true && _swarms.Unseen > 0)
            {
                _swarms.MarkSeen();
                return;
            }

            ShowUnseenOnTaskbar(_swarms.Unseen);
        };

        // Back to the window on the Event tab: what came is seen, the badge goes.
        Activated += (_, _) =>
        {
            if (TabSwarms.IsChecked == true && _swarms.Unseen > 0)
            {
                _swarms.MarkSeen();
            }
        };

        Loaded += async (_, _) => await _viewModel.LoadAsync(CancellationToken.None).ConfigureAwait(true);

        // The top line never cuts its buttons: the window can't be made
        // narrower than they need, with the same gap between each.
        Loaded += (_, _) => Dispatcher.BeginInvoke(new Action(KeepTopBarWhole), DispatcherPriority.Loaded);
        Loaded += (_, _) => Dispatcher.BeginInvoke(new Action(FitToTablets), DispatcherPriority.Loaded);
        // The size it settles at on startup, once fitted: what the button beside the gear brings back.
        Loaded += (_, _) => Dispatcher.BeginInvoke(new Action(() => _originalSize = new Size(ActualWidth, ActualHeight)), DispatcherPriority.ApplicationIdle);
        TabDevices.Checked += (_, _) => Dispatcher.BeginInvoke(new Action(FitToTablets), DispatcherPriority.Loaded);

        // The berries' clock: their cooldowns, and a notice when one comes due,
        // whether this window shows or not.
        _viewModel.Berries.Notify += (title, text) => BerryToast.Show(title, text, ShowBerries);

        // A new swarm, alpha or pheno: a notice too, without a second sound.
        _swarms.CalloutArrived += (kind, text) => BerryToast.Show(kind, text, ShowEvent, sound: false, onDismiss: _swarms.MarkOneSeen);
        var berryClock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        berryClock.Tick += (_, _) => TickBerries();
        berryClock.Start();

        // The session timer and the screens turned off after a minute, on any
        // tab and with the panel hidden: the sweep, which also moves them on,
        // only runs while the Devices panel shows (2026-11-28).
        var sessionClock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        sessionClock.Tick += (_, _) => _viewModel.Instances.TickSessionClock();
        sessionClock.Start();

        // The rematch waits of the guides (Ho-Oh, Red), brought up to date every hour.
        var guidesClock = new DispatcherTimer { Interval = TimeSpan.FromHours(1) };
        guidesClock.Tick += (_, _) => _viewModel.Guides.Tick();
        guidesClock.Start();

        // Once at start, after the settings are read: berries that ripened
        // while PkmHub was closed are announced straight away.
        _ = Dispatcher.BeginInvoke(new Action(TickBerries), DispatcherPriority.ApplicationIdle);
        TabBerries.Checked += (_, _) => TickBerries();

        // A guide opened as a page stretches the window down the same way,
        // and gives the height back on the way out to the list (2026-11-24).
        _viewModel.Guides.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(GuidesViewModel.IsPageShown) && TabGuide.IsChecked == true && IsLoaded)
            {
                ApplyGuidesSize();
            }

            // A guide, or the list, opens at its top: it kept where the list
            // was scrolled to, and a raid opened halfway down (2026-11-25).
            if (e.PropertyName == nameof(GuidesViewModel.Open))
            {
                StopGlide();
                PageScroll.ScrollToTop();
                _ = Dispatcher.BeginInvoke(new Action(PageScroll.ScrollToTop), DispatcherPriority.Loaded);
            }
        };
        TabGuide.Unchecked += (_, _) =>
        {
            _heightBeforeCatalog = null;

            // Back to the size it had before the Guides tab.
            if (_guidesBase is { } size)
            {
                Width = size.Width;
                Height = size.Height;
                _guidesBase = null;
            }
        };

        // The Guides tab: its sizes always worked out from the window as it
        // was before it, so the list and each guide open the same way every
        // time, whatever was open before (2026-11-25).
        TabGuide.Checked += (_, _) =>
        {
            _guidesBase ??= new Size(ActualWidth, ActualHeight);
            ApplyGuidesSize();
        };
        TabBerries.Unchecked += (_, _) => _heightBeforeCatalog = null;

        // The Capture tab opens as tall as a raid's page, 320 px more than the
        // other tabs, and gives the size back on the way out (2026-11-29).
        TabCapture.Checked += (_, _) =>
        {
            _captureBase ??= new Size(ActualWidth, ActualHeight);
            _heightBeforeCatalog = null;

            var area = SystemParameters.WorkArea;
            var wanted = Math.Min(Math.Min(MaxHeight, area.Height), _captureBase.Value.Height + 320);
            Height = wanted;

            if (Top + wanted > area.Bottom)
            {
                Top = Math.Max(area.Top, area.Bottom - wanted);
            }
        };
        TabCapture.Unchecked += (_, _) =>
        {
            if (_captureBase is { } size)
            {
                Width = size.Width;
                Height = size.Height;
                _captureBase = null;
            }
        };

        // Every tab opens at its top: the page scrolls as one, and the
        // settings opened where the last tab had been left (2026-11-28).
        foreach (var tab in new[] { TabGeneral, TabDevices, TabGuide, TabBerries, TabSwarms, TabCapture })
        {
            tab.Checked += (_, _) => ScrollPageToTop();
        }

        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ConfiguratorViewModel.ShowShortcutsPage))
            {
                ScrollPageToTop();
            }
        };

        // Opening "Toutes les baies" stretches the window down a little, to
        // show a few berries without scrolling; closing it gives it back.
        _viewModel.Berries.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(BerriesViewModel.IsCatalogShown) or nameof(BerriesViewModel.IsFavoritesShown)
                && TabBerries.IsChecked == true && IsLoaded)
            {
                // Deferred: switching menus closes one and opens the other in a row.
                _ = Dispatcher.BeginInvoke(new Action(() =>
                    StretchForCatalog(_viewModel.Berries.IsCatalogShown || _viewModel.Berries.IsFavoritesShown)),
                    DispatcherPriority.Background);
            }
        };

        // Leaving the page, by "← Appareils" or another tab, forgets the
        // search and goes back to the list of plantings.
        TabBerries.Unchecked += (_, _) => _viewModel.Berries.HideCatalogCommand.Execute(null);

        // Escape hides the panel, as its cross does; the app keeps running.
        // Whatever already used the key (a list, a name being typed, a
        // tablet being moved) keeps it.
        KeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Escape && !e.Handled
                && System.Windows.Input.Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase)
            {
                e.Handled = true;
                Close();
            }
        };

        // The polling follows visibility, not loading. It used to never stop:
        // the close button hides instead of closing, so OnClosing returned
        // control before Stop, and Toggle hides without going through there
        // at all. A hidden panel therefore kept polling the phone.
        //
        // What this cost, measured: one tick triggers up to seven calls to
        // adb.exe, at fifty-five milliseconds each. Over a four-hour evening
        // with the panel hidden, that is thousands of launches for a window
        // nobody is looking at, each one waking up the phone's package
        // manager.
        IsVisibleChanged += async (_, e) =>
        {
            if (e.NewValue is not true)
            {
                _poll.Stop();
                return;
            }

            _poll.Start();

            // Before anything is awaited: what each account is doing, and
            // for how long, is read from state the launcher already holds
            // and costs nothing. Left to the sweep below, the session
            // times would be up to a tick stale on the one frame the
            // reader is actually looking at.
            _viewModel.Instances.RefreshRunningState();

            // And right away, without waiting for the first tick: that one
            // comes three seconds later, and during those three seconds the
            // panel would have nothing to say about the connection, when
            // that is the very first thing one comes here to read.
            await PollSafelyAsync().ConfigureAwait(true);
        };

        _poll.Interval = _viewModel.Instances.PollInterval;
        _poll.Tick += async (_, _) =>
        {
            // The rate follows the quality tier, which can change while
            // running: set once and for all at startup, it kept its original
            // value until the next run, and the setting had no effect at
            // all.
            if (_poll.Interval != _viewModel.Instances.PollInterval)
            {
                _poll.Interval = _viewModel.Instances.PollInterval;
            }

            await PollSafelyAsync().ConfigureAwait(true);
        };

        // The dead time after a connection absorbs the burst: Windows
        // broadcasts the change several times while it enumerates, and it
        // has to be allowed to finish anyway before ADB has anything to see.
        // One second, one single poll.
        _afterDeviceChange.Tick += async (_, _) =>
        {
            // A sweep under way read the devices before the change, and
            // RefreshAsync drops a call made during it: the change then
            // waited for the next periodic tick. The timer keeps running and
            // asks again in a second.
            if (_viewModel.Instances.IsBusy)
            {
                return;
            }

            _afterDeviceChange.Stop();

            Log.Information("Changement de périphériques signalé par Windows : balayage.");

            await PollSafelyAsync().ConfigureAwait(true);
        };
    }

    private readonly DispatcherTimer _afterDeviceChange = new() { Interval = TimeSpan.FromSeconds(1) };

    /// <summary>
    /// The same signal for what Windows does not see: a phone joining or
    /// leaving over Wi-Fi, or going offline. ADB tells it the moment it
    /// knows, and it goes through the same timer, burst absorbed included.
    /// </summary>
    private readonly AdbDeviceWatch _adbWatch;

    /// <summary>
    /// A bounded poll, and it is the pace that demands it. The poll only
    /// catches ADB failures; any other would escape an "async void" lambda,
    /// reach the dispatcher's safety net, and open an error window every
    /// three seconds. A lasting failure would then make the application
    /// unusable by its own message. The log keeps it, the next tick
    /// retries.
    /// </summary>
    private async Task PollSafelyAsync()
    {
        try
        {
            await _viewModel.PollAsync(CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Log.Warning(exception, "Le balayage du panneau a échoué.");
        }
    }

    /// <summary>
    /// Native handle, kept once and for all. It is read from the hotkey
    /// thread, which is not allowed to query a WPF window.
    /// </summary>
    public nint Handle { get; private set; }

    private readonly WindowPlacements _placements;

    /// <summary>
    /// True when the window has recovered a remembered placement. The
    /// default placement, which moves it away from the game block, then
    /// gives way to it.
    /// </summary>
    public bool Placed { get; private set; }

    /// <summary>
    /// Puts the window back where it was, and says whether it was.
    /// </summary>
    public bool RestorePlacement(AppSettingsDocument document)
    {
        // Before 0.8.4 the panel could be maximized, and its saved place
        // is then the whole screen: it would reopen maximized with no
        // title bar to bring it back. Its default place is better.
        if (document.WindowPlacements.TryGetValue(WindowPlacements.Configurator, out var saved)
            && saved.Maximized)
        {
            Placed = false;

            return Placed;
        }

        Placed = _placements.Restore(this, WindowPlacements.Configurator, document);

        return Placed;
    }

    /// <summary>Remembers where the window is.</summary>
    public Task SavePlacementAsync() =>
        _placements.SaveAsync(this, WindowPlacements.Configurator);

    /// <summary>
    /// Plug in a phone, and the poll starts right away.
    ///
    /// The periodic poll follows the panel's visibility, for the good
    /// reasons stated above: one tick triggers up to seven launches of
    /// adb.exe, and thousands per evening for a window nobody is looking
    /// at. But with the panel hidden, nothing was watching either: a
    /// plugged-in cable was only seen once the panel came back. Recorded
    /// on a real case, a connection left no log line at all.
    ///
    /// This message costs nothing as long as nothing happens: Windows
    /// broadcasts it, we query nobody. It therefore gives the hidden panel
    /// exactly what it was missing, without taking back what the
    /// measurement had removed.
    /// </summary>
    private nint OnWindowMessage(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == WmDeviceChange && (int)wParam == DbtDevNodesChanged)
        {
            _afterDeviceChange.Stop();
            _afterDeviceChange.Start();
        }

        return 0;
    }

    /// <summary>
    /// Shows or hides the window, depending on its state. A minimized panel
    /// is still meant to be shown, but out of sight: Ctrl+P brings it back.
    /// </summary>
    public void Toggle()
    {
        if (_shown && WindowState != WindowState.Minimized)
        {
            Vanish();
            return;
        }

        Reveal();
    }

    /// <summary>
    /// Whether the panel is meant to be on screen.
    ///
    /// **Intent, not state.** During the hundred and twenty
    /// milliseconds of a vanish the window is still visible, so a second
    /// Ctrl+P read from <see cref="UIElement.IsVisible" /> would start a
    /// second vanish instead of bringing the panel back.
    /// </summary>
    private bool _shown;

    /// <summary>
    /// Shows the panel, or brings back one that is on its way out.
    /// </summary>
    public void Reveal()
    {
        _shown = true;

        // Stopping raises the vanish's completion, which is why that
        // handler asks whether the panel is still meant to be away:
        // without the question it would hide the window we are in the
        // middle of asking for.
        Vanishing.Stop(this);

        if (!IsVisible)
        {
            Opacity = 0;
            Show();
        }

        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
        ((Storyboard)Resources["Reveal"]).Begin(this, true);
    }

    /// <summary>
    /// Takes the panel away, and only hides it once it has gone.
    ///
    /// **Animate first, hide last.** Visibility is what starts and stops
    /// the device sweep, so hiding before the animation would leave
    /// nothing to look at while it played, and the poll would keep
    /// running a hundred and twenty milliseconds longer either way,
    /// which against a three second interval is nothing.
    /// </summary>
    public void Vanish()
    {
        _shown = false;
        Vanishing.Begin(this, true);
    }

    /// <summary>
    /// Hides the panel at once, with no animation.
    ///
    /// For the startup path that shows the window only to make it lay
    /// itself out, and then takes it back before anyone has seen it:
    /// that one must not be visible at all, let alone fade.
    /// </summary>
    public void HideNow()
    {
        _shown = false;
        Vanishing.Stop(this);
        BeginAnimation(OpacityProperty, null);
        Opacity = 1;
        Hide();
    }

    /// <summary>
    /// Shows the window invisibly, so that it lays itself out and its
    /// scaling can be measured, without anything appearing.
    /// </summary>
    public void PrepareHidden()
    {
        Opacity = 0;
        Show();
    }

    /// <summary>
    /// The storyboard that takes the panel away, with its completion
    /// wired once.
    ///
    /// The completion is gated twice. Stopping a storyboard raises it
    /// too, so without the first question it would hide the window that
    /// had just been asked for; and a quit in mid-animation would call
    /// Hide on a window already closed.
    /// </summary>
    private Storyboard Vanishing
    {
        get
        {
            if (_vanishing is null)
            {
                _vanishing = (Storyboard)Resources["Vanish"];

                _vanishing.Completed += (_, _) =>
                {
                    if (!_shown && !_quitting)
                    {
                        Hide();
                    }
                };
            }

            return _vanishing;
        }
    }

    private Storyboard? _vanishing;

    /// <summary>
    /// Places the window in a free corner, opposite the game block, so
    /// that it does not cover the game windows.
    /// </summary>
    public void PlaceAwayFrom(WindowAnchor gameAnchor)
    {
        // A remembered placement wins: it comes from a deliberate move,
        // whereas this one is only a reasonable default.
        if (Placed)
        {
            return;
        }

        var work = _launcher.WorkArea();
        if (work is not { } area)
        {
            return;
        }

        var scale = VisualTreeHelper.GetDpi(this);
        var width = (int)Math.Round(Width * scale.DpiScaleX);
        var height = (int)Math.Round(Height * scale.DpiScaleY);

        var rect = WindowLayoutCalculator.Place(area, width, height, WindowAnchors.Opposite(gameAnchor));

        // A small margin keeps the window from sticking to the screen edge.
        const int margin = 12;

        Left = (rect.X + (rect.X > area.X ? -margin : margin)) / scale.DpiScaleX;
        Top = (rect.Y + margin) / scale.DpiScaleY;
    }

    /// <summary>
    /// Quits the application. The session state is saved beforehand, and
    /// the wait is necessary: otherwise the shutdown would race against
    /// the write.
    /// </summary>
    private async void OnQuit(object sender, RoutedEventArgs e)
    {
        _quitting = true;

        await ((App)Application.Current).RequestQuitAsync().ConfigureAwait(true);
    }

    private void OnHide(object sender, RoutedEventArgs e) => Vanish();

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    /// <summary>
    /// Minimized, the panel stays visible to WPF: its sweep kept running,
    /// some ninety adb launches a minute for a window nobody saw (measured
    /// on 2026-10-17). It stops as when hidden, and comes back with the panel.
    /// </summary>
    protected override async void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);

        if (WindowState == WindowState.Minimized)
        {
            _poll.Stop();
            return;
        }

        if (IsVisible && !_poll.IsEnabled)
        {
            _poll.Start();
            await PollSafelyAsync().ConfigureAwait(true);
        }
    }

    private void OnHeightDrag(object sender, DragDeltaEventArgs e) =>
        Height = Math.Clamp(ActualHeight + e.VerticalChange, MinHeight, MaxHeight);

    /// <summary>
    /// A grip on an edge or a corner: its Tag says which sides move
    /// (L, R, T, B). The left and top sides move the window too, so the
    /// opposite side stays where it is.
    /// </summary>
    private void OnEdgeDrag(object sender, DragDeltaEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not string edges)
        {
            return;
        }

        if (edges.Contains('R', StringComparison.Ordinal))
        {
            Width = Math.Clamp(ActualWidth + e.HorizontalChange, MinWidth, MaxWidth);
        }

        if (edges.Contains('B', StringComparison.Ordinal))
        {
            Height = Math.Clamp(ActualHeight + e.VerticalChange, MinHeight, MaxHeight);
        }

        if (edges.Contains('L', StringComparison.Ordinal))
        {
            var width = Math.Clamp(ActualWidth - e.HorizontalChange, MinWidth, MaxWidth);
            Left += ActualWidth - width;
            Width = width;
        }

        if (edges.Contains('T', StringComparison.Ordinal))
        {
            var height = Math.Clamp(ActualHeight - e.VerticalChange, MinHeight, MaxHeight);
            Top += ActualHeight - height;
            Height = height;
        }
    }

    /// <summary>
    /// The density takes effect as soon as it is picked, or typed and
    /// confirmed with Enter. Its binding waits for the focus to leave, so
    /// that a value being typed is not rewritten under the cursor, and
    /// the focus stays on the list after a pick: the choice was lost when
    /// the panel closed first. A player saw "nothing applies".
    /// </summary>
    private void OnDensityPicked(object sender, EventArgs e) =>
        ((System.Windows.Controls.ComboBox)sender).GetBindingExpression(System.Windows.Controls.ComboBox.TextProperty)?.UpdateSource();

    private void OnDensityKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            OnDensityPicked(sender, e);
        }
    }


    /// <summary>The list of windows to place reads the open ones as it opens.</summary>
    private void OnPlaceableOpened(object sender, EventArgs e) => _viewModel.RefreshPlaceableRows();

    /// <summary>Back to the devices, the main page, from the guides or the settings.</summary>
    /// <summary>The narrowest the window may go: the top line's buttons side by side, plus the window's own edges.</summary>
    private void KeepTopBarWhole()
    {
        if (TopBar.ActualWidth <= 0)
        {
            return;
        }

        TopBar.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var edges = ActualWidth - TopBar.ActualWidth;
        var needed = Math.Ceiling(TopBar.DesiredSize.Width + edges);
        TopBar.InvalidateMeasure();

        if (needed > MinWidth)
        {
            MinWidth = needed;

            if (Width < needed)
            {
                Width = needed;
            }
        }
    }

    /// <summary>A tablet came or went: the window follows.</summary>
    private void OnDevicesSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.HeightChanged)
        {
            _ = Dispatcher.BeginInvoke(new Action(FitToTablets), DispatcherPriority.Loaded);
        }
    }

    /// <summary>
    /// On the tablets page, the window ends under the last tablet with the
    /// same margin as on the sides, so the bottom bar rises when one is
    /// unplugged. Past the screen's height, the page scrolls instead.
    /// </summary>
    private void FitToTablets()
    {
        if (TabDevices.IsChecked != true || PageScroll.Content is not UIElement content
            || DevicesList.ActualHeight <= 0 || PageScroll.ActualHeight <= 0)
        {
            return;
        }

        // As much room under the last tablet as on its sides: the space
        // between the window's left edge and the list.
        var side = DevicesList.TranslatePoint(new Point(0, 0), this).X;
        var gap = side > 0 ? side : 14;

        var bottom = DevicesList.TranslatePoint(new Point(0, DevicesList.ActualHeight), content).Y;
        var chrome = ActualHeight - PageScroll.ActualHeight;
        var screen = SystemParameters.WorkArea.Height;
        var wanted = Math.Clamp(Math.Ceiling(chrome + bottom + gap), MinHeight, Math.Min(MaxHeight, screen));

        if (Math.Abs(wanted - ActualHeight) >= 1)
        {
            Height = wanted;

            // Kept on the screen when it grows.
            if (Top + wanted > SystemParameters.WorkArea.Bottom)
            {
                Top = Math.Max(SystemParameters.WorkArea.Top, SystemParameters.WorkArea.Bottom - wanted);
            }
        }
    }

    private void TickBerries() => _viewModel.Berries.Tick();

    private double? _heightBeforeCatalog;

    private Size? _originalSize;

    private readonly PkmHub.App.Discord.SwarmsViewModel _swarms = new();


    /// <summary>
    /// The button beside the gear: the window's original size, on the
    /// devices page, its width as it opened and its height showing the
    /// tablets with as much room under them as on their sides.
    /// </summary>
    private void OnOriginalSize(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Normal;
        }

        // Only shown on the devices page: the other pages keep their own sizes.
        if (TabDevices.IsChecked != true)
        {
            return;
        }

        if (_originalSize is { } size)
        {
            Width = Math.Max(MinWidth, size.Width);
        }

        var area = SystemParameters.WorkArea;

        if (Left + Width > area.Right)
        {
            Left = Math.Max(area.Left, area.Right - Width);
        }

        // Measured once the page and the new width are laid out.
        _ = Dispatcher.BeginInvoke(new Action(FitToTablets), DispatcherPriority.Loaded);
    }

    /// <summary>
    /// A raid open: the window is made wide enough for the longest player's
    /// team to hold on one line, centred, with the page's own margins.
    /// </summary>
    private Size? _guidesBase;

    /// <summary>The window's size before the Capture tab, given back on leaving it.</summary>
    private Size? _captureBase;

    /// <summary>
    /// From the size before the Guides tab: the list grown to show every
    /// guide whole; a guide 320 px taller, and a raid wide enough for its
    /// longest team on one line.
    /// </summary>
    private void ApplyGuidesSize()
    {
        if (_guidesBase is not { } size)
        {
            return;
        }

        Width = size.Width;
        Height = size.Height;
        _heightBeforeCatalog = null;

        if (_viewModel.Guides.IsPageShown)
        {
            var area = SystemParameters.WorkArea;
            var wanted = Math.Min(Math.Min(MaxHeight, area.Height), size.Height + 320);
            Height = wanted;

            if (Top + wanted > area.Bottom)
            {
                Top = Math.Max(area.Top, area.Bottom - wanted);
            }

            _ = Dispatcher.BeginInvoke(new Action(FitRaidTeams), DispatcherPriority.Loaded);
        }

        // The list keeps the size of the other tabs: only a raid's page grows (2026-11-25).
    }

    private void FitRaidTeams()
    {
        if (TabGuide.IsChecked != true || _viewModel.Guides.Open is not { } guide || guide.AllTeams.Count == 0)
        {
            return;
        }

        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var plain = new Typeface(FontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var bold = new Typeface(FontFamily, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        double Measure(string text, Typeface face) =>
            new FormattedText(text, System.Globalization.CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, face, FontSize, Brushes.White, dpi).WidthIncludingTrailingWhitespace;

        var longest = guide.AllTeams.Max(t => Measure(t.Label, bold) + Measure("  " + t.MembersText, plain));

        // The header card's border and padding on both sides, and a little air.
        var needed = longest + (2 * 11) + 24;
        var missing = needed - PageScroll.ViewportWidth;

        if (missing > 0.5)
        {
            var area = SystemParameters.WorkArea;
            Width = Math.Min(Math.Min(MaxWidth, area.Width), ActualWidth + Math.Ceiling(missing));

            if (Left + Width > area.Right)
            {
                Left = Math.Max(area.Left, area.Right - Width);
            }
        }
    }

    /// <summary>
    /// Each tab reaches the bottom of the window, with the same margin there as
    /// on the sides (2026-11-25): the guides' tiles grow, the berries' card and
    /// the events' list stretch down. A page longer than the window is left as is.
    /// </summary>
    private void FillPage()
    {
        if (!IsLoaded)
        {
            return;
        }

        FrameworkElement? filler =
            TabGuide.IsChecked == true && _viewModel.Guides.IsListShown ? GuidesPage.GuideTiles
            : TabBerries.IsChecked == true && PlotsCard.IsVisible ? PlotsCard
            : TabSwarms.IsChecked == true && SwarmsPage.ListCard.IsVisible ? SwarmsPage.ListCard
            : null;

        if (filler is null || !filler.IsVisible)
        {
            return;
        }

        var side = filler.TranslatePoint(new Point(0, 0), this).X;
        var slack = PageScroll.ViewportHeight - PageScroll.ExtentHeight - side;
        if (filler.MinHeight <= 0 && slack <= 1)
        {
            return;
        }

        var wanted = Math.Max(0, filler.ActualHeight + slack);

        if (Math.Abs(wanted - filler.MinHeight) > 1)
        {
            filler.MinHeight = Math.Floor(wanted);
        }
    }


    /// <summary>
    /// The four tabs, except in a guide: the way back to the list (2026-11-25).
    /// </summary>
    private void UpdateTopBar()
    {
        var inGuide = TabGuide.IsChecked == true && _viewModel.Guides.IsPageShown;
        GuideBack.Visibility = inGuide ? Visibility.Visible : Visibility.Collapsed;
        TabsPanel.Visibility = inGuide ? Visibility.Collapsed : Visibility.Visible;
    }


    /// <summary>PokeMMO Hub's berry helper, where the berries' times and yields come from.</summary>
    private void OnBerriesSource(object sender, RoutedEventArgs e) =>
        AppHost.Services.GetRequiredService<IDialogService>().OpenUrl("https://pokemmohub.com/tools/berries");

    /// <summary>The player's own notification sound: a .wav or .mp3 file from this PC.</summary>
    private void OnPickSound(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Son des notifications",
            Filter = "Sons (*.wav;*.mp3)|*.wav;*.mp3",
        };

        if (dialog.ShowDialog(this) == true)
        {
            _swarms.SoundFile = dialog.FileName;
        }
    }

    /// <summary>
    /// A red badge with the count on PkmHub's own taskbar icon while events
    /// wait unseen, as a phone's app icon does (2026-11-25). Never on the
    /// tablets' windows.
    /// </summary>
    private void ShowUnseenOnTaskbar(int count)
    {
        TaskbarItemInfo ??= new System.Windows.Shell.TaskbarItemInfo();

        if (count <= 0)
        {
            TaskbarItemInfo.Overlay = null;
            return;
        }

        const int size = 32;
        var dpi = VisualTreeHelper.GetDpi(this);
        var visual = new DrawingVisual();

        using (var draw = visual.RenderOpen())
        {
            draw.DrawEllipse(new SolidColorBrush(Color.FromRgb(0xE5, 0x48, 0x4D)), new Pen(Brushes.White, 2),
                new Point(size / 2.0, size / 2.0), (size / 2.0) - 1, (size / 2.0) - 1);
            var text = new FormattedText(count > 9 ? "9+" : count.ToString(System.Globalization.CultureInfo.InvariantCulture),
                System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                count > 9 ? 15 : 19, Brushes.White, dpi.PixelsPerDip);
            draw.DrawText(text, new Point((size - text.Width) / 2, (size - text.Height) / 2));
        }

        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        TaskbarItemInfo.Overlay = bitmap;
    }

    private void StretchForCatalog(bool open)
    {
        var area = SystemParameters.WorkArea;

        if (open)
        {
            if (_heightBeforeCatalog is not null)
            {
                return;
            }

            _heightBeforeCatalog = ActualHeight;
            var wanted = Math.Min(Math.Min(MaxHeight, area.Height), ActualHeight + 320);
            Height = wanted;

            if (Top + wanted > area.Bottom)
            {
                Top = Math.Max(area.Top, area.Bottom - wanted);
            }
        }
        else if (_heightBeforeCatalog is { } before)
        {
            Height = before;
            _heightBeforeCatalog = null;
        }
    }

    /// <summary>A click on an Event notice: the window, on the Event page.</summary>
    private void ShowEvent()
    {
        Show();

        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
        TabSwarms.IsChecked = true;
    }

    /// <summary>A click on a berry notice: the window, on the Berries page.</summary>
    private void ShowBerries()
    {
        Show();

        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
        TabBerries.IsChecked = true;
    }

    // ---- Scrolling a page by dragging --------------------------------
    //
    // Held down and moved more than a few pixels, the click turns into a
    // drag of the page, a hand for cursor; a plain click still clicks.
    // Dragging from a button or a box does not press it: the page takes
    // the mouse from it.

    private const double PanThreshold = 8;

    private Point? _panFrom;
    private double _panOffset;
    private bool _panning;

    // Released while moving, the page glides on and slows down, as on a
    // phone: the speed of the last moments, in pixels per millisecond.
    private double _velocity;
    private double _lastY;
    private long _lastTick;
    private long _glideTick;
    private bool _gliding;

    /// <summary>How much speed is left after each millisecond of gliding.</summary>
    private const double GlideFriction = 0.995;

    private void OnPanStart(object sender, MouseButtonEventArgs e)
    {

        // The scroll bar keeps its own drag.
        if (e.OriginalSource is DependencyObject source && IsInScrollBar(source))
        {
            return;
        }

        StopGlide();
        _panFrom = e.GetPosition(PageScroll);
        _panOffset = PageScroll.VerticalOffset;
        _panning = false;
        _velocity = 0;
        _lastY = _panFrom.Value.Y;
        _lastTick = Environment.TickCount64;
    }

    private void OnPanMove(object sender, MouseEventArgs e)
    {
        if (_panFrom is not { } from || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var y = e.GetPosition(PageScroll).Y;
        var dy = y - from.Y;

        if (!_panning)
        {
            if (Math.Abs(dy) < PanThreshold)
            {
                return;
            }

            _panning = true;
            PageScroll.CaptureMouse();
            Mouse.OverrideCursor = Cursors.Hand;
        }

        // The page follows the hand: pulled up, it goes down.
        PageScroll.ScrollToVerticalOffset(_panOffset - dy);

        // The speed, smoothed over the last moves.
        var now = Environment.TickCount64;
        var elapsed = Math.Max(1, now - _lastTick);
        _velocity = (0.6 * ((y - _lastY) / elapsed)) + (0.4 * _velocity);
        _lastY = y;
        _lastTick = now;

        e.Handled = true;
    }

    private void OnPanEnd(object sender, MouseButtonEventArgs e)
    {
        var wasPanning = _panning;

        // Held still before letting go: no glide.
        var still = Environment.TickCount64 - _lastTick > 80;
        StopPan();

        // A drag is not a click on what was under the mouse.
        if (wasPanning)
        {
            e.Handled = true;

            if (!still && Math.Abs(_velocity) > 0.05)
            {
                StartGlide();
            }
        }
    }

    private void OnPanLost(object sender, MouseEventArgs e) => StopPan();

    /// <summary>
    /// The wheel scrolls the page wherever the pointer is: a text box or a
    /// dropdown on the page kept it for itself, and the page stood still
    /// (2026-11-25). An open dropdown's own list still scrolls on its own.
    /// </summary>
    private void OnWheelStopsGlide(object sender, MouseWheelEventArgs e)
    {
        StopGlide();

        if (e.Handled || e.OriginalSource is not DependencyObject source
            || PresentationSource.FromDependencyObject(source) != PresentationSource.FromVisual(PageScroll))
        {
            return;
        }

        PageScroll.ScrollToVerticalOffset(PageScroll.VerticalOffset - (e.Delta * 0.4));
        e.Handled = true;
    }

    private void StopPan()
    {
        _panFrom = null;

        if (_panning)
        {
            _panning = false;
            Mouse.OverrideCursor = null;

            if (PageScroll.IsMouseCaptured)
            {
                PageScroll.ReleaseMouseCapture();
            }
        }
    }

    private void StartGlide()
    {
        _glideTick = Environment.TickCount64;

        if (!_gliding)
        {
            _gliding = true;
            System.Windows.Media.CompositionTarget.Rendering += OnGlide;
        }
    }

    private void StopGlide()
    {
        if (_gliding)
        {
            _gliding = false;
            System.Windows.Media.CompositionTarget.Rendering -= OnGlide;
        }
    }

    private void OnGlide(object? sender, EventArgs e)
    {
        var now = Environment.TickCount64;
        var elapsed = Math.Max(1, now - _glideTick);
        _glideTick = now;

        var before = PageScroll.VerticalOffset;
        PageScroll.ScrollToVerticalOffset(before - (_velocity * elapsed));
        _velocity *= Math.Pow(GlideFriction, elapsed);

        // Slow enough, or against the top or the bottom: it stops.
        if (Math.Abs(_velocity) < 0.02
            || (_velocity > 0 && before <= 0)
            || (_velocity < 0 && before >= PageScroll.ScrollableHeight))
        {
            StopGlide();
        }
    }

    /// <summary>
    /// Where a drag already means something, the page does not take it: the
    /// scroll bar, a text box being typed or selected in, a slider, a list
    /// that opens. Everything else, buttons included, scrolls.
    /// </summary>
    private bool IsInScrollBar(DependencyObject element)
    {
        for (var current = element; current is not null; current = current is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D
                 ? System.Windows.Media.VisualTreeHelper.GetParent(current)
                 : LogicalTreeHelper.GetParent(current))
        {
            if (current is ScrollBar or System.Windows.Controls.TextBox or System.Windows.Controls.PasswordBox
                or System.Windows.Controls.Slider or System.Windows.Controls.ComboBox or Thumb)
            {
                return true;
            }

            // Up to the page itself: a text box's own inner scroller is not it.
            if (ReferenceEquals(current, PageScroll))
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>The Guides tab clicked again inside a guide: back to the list of guides.</summary>
    private void OnGuidesTabDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (TabGuide.IsChecked == true && _viewModel.Guides.Open is not null)
        {
            _viewModel.Guides.BackCommand.Execute(null);
            e.Handled = true;
        }
    }

    /// <summary>To the top now, and again once the new page is laid out.</summary>
    private void ScrollPageToTop()
    {
        StopGlide();
        PageScroll.ScrollToTop();
        _ = Dispatcher.BeginInvoke(new Action(PageScroll.ScrollToTop), DispatcherPriority.Loaded);
    }

    /// <summary>The page the settings were opened from: devices, guides or berries.</summary>
    private System.Windows.Controls.RadioButton? _beforeSettings;

    /// <summary>
    /// The settings icon, clicked again while they show: back where the
    /// player was, the guide or the berries still open as they were, rather
    /// than through the devices first.
    /// </summary>
    private void OnSettingsIconDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (TabGeneral.IsChecked == true)
        {
            (_beforeSettings ?? TabDevices).IsChecked = true;
            e.Handled = true;
        }
    }

    /// <summary>Opens the shortcuts as a page of the settings.</summary>
    private void OnShortcutsOpen(object sender, RoutedEventArgs e) => _viewModel.ShowShortcutsPage = true;

    /// <summary>Back to the settings, from the shortcuts page or on coming back to the tab.</summary>
    private void OnShortcutsBack(object sender, RoutedEventArgs e) => _viewModel.ShowShortcutsPage = false;

    /// <summary>Stacking, side by side and the grid, under the fullscreen key.</summary>
    private void OnArrangeMenu(object sender, RoutedEventArgs e) => ArrangeMenu.IsOpen = true;

    /// <summary>The command runs on its own: the menu only has to close.</summary>
    private void OnArrangeChosen(object sender, RoutedEventArgs e) => ArrangeMenu.IsOpen = false;

    /// <summary>Opens the hotkey editor, then rereads what changed.</summary>
    private async void OnEditHotkeys(object sender, RoutedEventArgs e)
    {
        var editor = AppHost.Services.GetRequiredService<HotkeyEditorWindow>();
        editor.Owner = this;
        editor.ShowDialog();

        await _viewModel.RefreshHotkeysAsync(CancellationToken.None).ConfigureAwait(true);
    }

    /// <summary>
    /// Opens the panel on the devices tab. Used on first launch, where
    /// it is the only place that has anything to say.
    /// </summary>
    public void ShowDevices()
    {
        Reveal();

        TabDevices.IsChecked = true;
    }

    /// <summary>
    /// Opens the pairing window, as the button would.
    ///
    /// Deferred: called during startup, it would block what follows on its
    /// modal loop, and quest tracking as well as the update would wait
    /// until pairing a phone was finished.
    /// </summary>
    public void BeginPairing() =>
        _ = Dispatcher.BeginInvoke(
            DispatcherPriority.ApplicationIdle,
            () => OnAddDevice(this, new RoutedEventArgs()));

    /// <summary>Opens the add window, then refreshes the list.</summary>
    private async void OnAddDevice(object sender, RoutedEventArgs e)
    {
        var dialog = AppHost.Services.GetRequiredService<AddDeviceWindow>();
        dialog.Owner = this;
        dialog.ShowDialog();

        await _viewModel.PollAsync(CancellationToken.None).ConfigureAwait(true);
    }

    private void OnHeaderDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            DragMove();
        }
    }

    /// <summary>
    /// Message that Windows broadcasts when the device tree changes. It
    /// reaches top-level windows without prior registration, and a hidden
    /// window receives it just like the others.
    /// </summary>
    private const int WmDeviceChange = 0x0219;

    private const int DbtDevNodesChanged = 0x0007;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        Handle = new WindowInteropHelper(this).Handle;

        if (PresentationSource.FromVisual(this) is HwndSource source)
        {
            source.AddHook(OnWindowMessage);
        }

        _adbWatch.Changed += () => Dispatcher.BeginInvoke(() =>
        {
            _afterDeviceChange.Stop();
            _afterDeviceChange.Start();
        });

        // For the life of the application, like this window: an idle socket
        // holds nothing back when the process exits.
        _ = _adbWatch.RunAsync(CancellationToken.None);
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // The close button hides, it does not quit: the game keeps running.
        if (!_quitting && Application.Current is not App { IsQuitting: true })
        {
            e.Cancel = true;
            Vanish();
            return;
        }

        // Stop the clock before the base call: a vanish still in flight
        // would otherwise raise its completion against a closed window.
        _vanishing?.Stop(this);

        _poll.Stop();
        base.OnClosing(e);
    }
}
