using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using KnfxHub.App.Services;
using KnfxHub.Core;
using KnfxHub.Core.Accounts;
using KnfxHub.Core.Adb;
using KnfxHub.Core.Dependencies;
using KnfxHub.Core.Devices;
using KnfxHub.Core.Hotkeys;
using KnfxHub.Core.Localization;
using KnfxHub.Core.Settings;
using KnfxHub.Core.Storage;
using KnfxHub.Core.Windows;

namespace KnfxHub.App.ViewModels;

/// <summary>
/// The main window once the game has launched. Three tabs, nothing
/// more. Every change is saved immediately and applied to windows
/// already open.
/// </summary>
public sealed partial class ConfiguratorViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly GameLauncher _launcher;
    private readonly IDialogService _dialogs;
    private readonly IAppPaths _paths;

    private readonly DiagnosticReporter _reporter;
    private bool _loading;
    private bool _movingWindows;
    private int? _pendingPercent;
    private CancellationTokenSource? _persistSize;

    public ConfiguratorViewModel(
        InstanceListViewModel instances,
        SettingsService settings,
        GameLauncher launcher,
        IDialogService dialogs,
        IAppPaths paths,
        DiagnosticReporter reporter,
        IUsbEnumerationInspector usb)
    {
        Instances = instances;
        Guides = new GuidesViewModel(done => SaveAsync(s => s.GuidesDone = done));
        Berries = new BerriesViewModel(plots => SaveAsync(s => s.Berries = plots), favorites => SaveAsync(s => s.BerryFavorites = favorites), water => SaveAsync(s => s.BerryWaterOnPlant = water), each => SaveAsync(s => s.BerryPlots = each), (water, ready) => SaveAsync(s =>
        {
            s.BerryWaterClock = water;
            s.BerryReadyClock = ready;
        }));
        Instances.RunningStateRefreshed += (_, _) => RaiseSelectionShown();
        _settings = settings;
        _launcher = launcher;
        _dialogs = dialogs;
        _paths = paths;
        _reporter = reporter;
        _usb = usb;

        // A fault outside the UI thread does not show up: it gets
        // counted, and this line is the only place where it can be
        // seen.
        _reporter.IncidentRecorded += (_, _) =>
            System.Windows.Application.Current?.Dispatcher.InvokeAsync(
                () => OnPropertyChanged(nameof(HasIncident)));

        // The shortcuts write the size and the anchor without going
        // through here: without this subscription, the slider and the
        // grid kept the value they had when opened and lied until the
        // restart.
        _settings.Changed += OnSettingsChanged;

        // What the connection absorbs depends on the number of open
        // windows. Without this subscription, the line reported the
        // cost of a single window while two were running, that is
        // half the truth, and exactly when it matters.
        _launcher.SessionChanged += OnSessionChanged;

        // Setting a window aside or moving it into the tabbed frame
        // touches no session, yet both arrangement shortcuts still
        // have to disappear.
        _launcher.ArrangeableChanged += OnArrangeableChanged;
    }

    /// <summary>
    /// True when there is something to arrange: at least two windows
    /// that the placements can move.
    ///
    /// Stacking or placing side by side makes no sense with a single
    /// window, and no more sense with windows set aside: these
    /// placements ignore them. The shortcuts therefore withdraw
    /// rather than do nothing when pressed.
    ///
    /// The tabbed frame counts as one window, which it has not always
    /// done: two accounts docked in it made both shortcuts disappear,
    /// and one docked account plus one free window did too, even
    /// though there were indeed two windows to arrange. A frame
    /// locked by a padlock does not count.
    /// </summary>
    public bool CanArrange => _launcher.ArrangeableCount > 1;

    /// <summary>
    /// The grid appears from three windows on: below that, side by
    /// side already does the job.
    /// </summary>
    public bool CanGrid => _launcher.ArrangeableCount >= 3;

    /// <summary>Fullscreen has a use from the first window on.</summary>
    public bool CanFullscreen => _launcher.ArrangeableCount >= 1;

    private void OnArrangeableChanged(object? sender, EventArgs e) =>
        System.Windows.Application.Current?.Dispatcher.InvokeAsync(() =>
        {
            OnPropertyChanged(nameof(CanArrange));
            OnPropertyChanged(nameof(CanGrid));
            OnPropertyChanged(nameof(CanFullscreen));
            RefreshFullscreenBands();
        });

    /// <summary>
    /// A window opened or closed: what the binding carries has
    /// changed.
    ///
    /// The event comes from a background thread, hence the dispatch
    /// through the dispatcher.
    /// </summary>
    private void OnSessionChanged(object? sender, Core.Scrcpy.ScrcpySession session) =>
        System.Windows.Application.Current?.Dispatcher.InvokeAsync(() =>
        {
            OnPropertyChanged(nameof(BitrateSummary));
            OnPropertyChanged(nameof(LinkSummary));
            OnPropertyChanged(nameof(DisplayFitSummary));
            OnPropertyChanged(nameof(CanArrange));
            OnPropertyChanged(nameof(CanGrid));
            OnPropertyChanged(nameof(CanFullscreen));

            // The input verdict is settled when the first window
            // opens, so this is where the remedy can appear.
            OnPropertyChanged(nameof(ShowsSimulatedMouse));

            _pendingReopen.SessionsChanged(OpenSessions());
            ReopenPending = _pendingReopen.IsPending;
            RefreshFullscreenBands();
        });

    /// <summary>
    /// Reflects a write coming from elsewhere, keyboard shortcut
    /// included.
    ///
    /// The loading guard is essential: without it, the slider
    /// resetting to the right value would retrigger a resize, and
    /// the grid a rearrangement, each one rewriting the settings in
    /// a loop.
    /// </summary>
    private void OnSettingsChanged(object? sender, AppSettingsDocument document)
    {
        RememberNames(document);

        var dispatcher = System.Windows.Application.Current?.Dispatcher;

        if (dispatcher is null)
        {
            return;
        }

        // Deliberately without await inside: two callbacks
        // interleaving on the UI thread were handing the guard back
        // and forth, and the second one lowered it while the first
        // was still writing. The slider and the quality then ran off
        // on their own, each write triggering another. The tiers
        // come from the document itself, so there is nothing to wait
        // for.
        dispatcher.InvokeAsync(() =>
        {
            // Leaving full screen saves its size here, after the windows moved.
            RefreshFullscreenBands();

            if (_loading || _movingWindows)
            {
                return;
            }

            var presets = new WindowSizePresets { Percentages = document.SizePercentages }.Sanitized();

            _loading = true;

            try
            {
                GameAnchor = document.GameAnchor;
                Quality = document.Quality;
                Zoom = document.GameZoom;
                AudioEnabled = document.AudioEnabled;
                ReadCustomQuality(document);
                SizePercent = document.CustomSizePercent > 0
                    ? document.CustomSizePercent
                    : presets.PercentageAt(document.SizeIndex);
            }
            finally
            {
                _loading = false;
            }
        });
    }

    public InstanceListViewModel Instances { get; }

    /// <summary>True while the shortcuts show as a page of the settings.</summary>
    [ObservableProperty]
    private bool _showShortcutsPage;

    /// <summary>The Guides tab: the list of guides, and the one open.</summary>
    public GuidesViewModel Guides { get; }

    /// <summary>The Berries tab: plantings and their cooldowns.</summary>
    public BerriesViewModel Berries { get; }

    // Windows tab

    /// <summary>The nine possible positions of the window block.</summary>
    public IReadOnlyList<WindowAnchor> Anchors { get; } = WindowAnchors.All;

    [ObservableProperty]
    private WindowAnchor _gameAnchor = WindowAnchor.MiddleLeft;

    /// <summary>
    /// Size of the windows, as a percentage of the usable area of
    /// the screen. It is therefore proportional to the screen in
    /// use.
    /// </summary>
    [ObservableProperty]
    private int _sizePercent = 60;

    /// <summary>
    /// Trade-off between image detail and load on the machine. The
    /// image only changes when the windows reopen: the options are
    /// fixed when scrcpy launches.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCustomQuality))]
    [NotifyPropertyChangedFor(nameof(ZoomReplacedByDensity))]
    [NotifyPropertyChangedFor(nameof(ZoomTips))]
    private StreamQuality _quality = StreamQuality.Medium;

    /// <summary>
    /// True when the custom tier is chosen. The fine settings appear
    /// only then: showing them permanently would load the panel with
    /// four lines that most people do not need to know about.
    /// </summary>
    public bool IsCustomQuality => Quality == StreamQuality.Custom;

    /// <summary>Height of the display, at the custom tier.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BitrateSummary))]
    [NotifyPropertyChangedFor(nameof(LinkSummary))]
    [NotifyPropertyChangedFor(nameof(DisplayFitSummary))]
    [NotifyPropertyChangedFor(nameof(DensityText))]
    [NotifyPropertyChangedFor(nameof(DensityChoices))]
    [NotifyPropertyChangedFor(nameof(DensityDetail))]
    [NotifyPropertyChangedFor(nameof(QualityTips))]
    [NotifyPropertyChangedFor(nameof(ZoomTips))]
    private int _customHeight = 1080;

    /// <summary>
    /// The game's layout height chosen through a density, 0 to leave it to
    /// the distance. Kept in points: the DPI shown is the one of the max
    /// definition, and a smaller window gets its own, for the same interface.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DensityText))]
    [NotifyPropertyChangedFor(nameof(DensityDetail))]
    [NotifyPropertyChangedFor(nameof(ZoomReplacedByDensity))]
    private int _customLayoutHeight;

    /// <summary>
    /// Each quality tier's tooltip, by tier name: its text, then what it
    /// sets. The custom tier's line follows the fine settings.
    /// </summary>
    public IReadOnlyDictionary<string, string> QualityTips => new Dictionary<string, string>
    {
        [nameof(StreamQuality.Low)] = Tip("QualityLowTip", QualityProfile.For(StreamQuality.Low).Describe()),
        [nameof(StreamQuality.Medium)] = Tip("QualityMediumTip", QualityProfile.For(StreamQuality.Medium).Describe()),
        [nameof(StreamQuality.Elevated)] = Tip("QualityElevatedTip", QualityProfile.For(StreamQuality.Elevated).Describe()),
        [nameof(StreamQuality.Maximum)] = Tip("QualityMaximumTip", QualityProfile.For(StreamQuality.Maximum).Describe()),
        [nameof(StreamQuality.Custom)] = Tip("QualityCustomTip", QualityProfile.For(StreamQuality.Custom, CurrentCustom).Describe()),
    };

    /// <summary>
    /// Each distance's tooltip, by tier name: its text, then its density at
    /// the chosen quality's definition.
    /// </summary>
    public IReadOnlyDictionary<string, string> ZoomTips
    {
        get
        {
            var height = QualityProfile.For(Quality, CurrentCustom).MaximumDisplayHeight;

            return new Dictionary<string, string>
            {
                [nameof(GameZoom.Widest)] = Tip("ZoomVeryFarTip", ZoomProfile.Describe(GameZoom.Widest, height)),
                [nameof(GameZoom.Wide)] = Tip("ZoomFarTip", ZoomProfile.Describe(GameZoom.Wide, height)),
                [nameof(GameZoom.SlightlyWide)] = Tip("ZoomSlightlyFarTip", ZoomProfile.Describe(GameZoom.SlightlyWide, height)),
                [nameof(GameZoom.Normal)] = Tip("ZoomNormalTip", ZoomProfile.Describe(GameZoom.Normal, height)),
                [nameof(GameZoom.Close)] = Tip("ZoomCloseTip", ZoomProfile.Describe(GameZoom.Close, height)),
            };
        }
    }

    private CustomQuality CurrentCustom => new()
    {
        MaximumDisplayHeight = CustomHeight,
        MaxFps = CustomFps,
        BitsPerPixel = CustomBitsPerPixel,
    };

    private static string Tip(string key, string values) => $"{Strings.Get(key)}\n\n{values}";

    /// <summary>The layouts offered, from the widest distance to the closest.</summary>
    private static readonly (int Layout, string? TierKey)[] SuggestedLayouts =
        [(1120, "ZoomVeryFar"), (1000, null), (900, "ZoomFar"), (800, "ZoomSlightlyFar"), (720, "ZoomNormal"), (640, null), (560, null), (460, "ZoomClose")];

    /// <summary>
    /// The density's list: the distance first, then DPIs at the max
    /// definition, the distance tiers named among them. Any other value
    /// can be typed.
    /// </summary>
    public IReadOnlyList<string> DensityChoices =>
    [
        Strings.Get("DensityFollowsDistance"),
        .. SuggestedLayouts.Select(s => s.TierKey is { } tier
            ? Strings.Format("DensityTierValue", ZoomProfile.DpiFor(CustomHeight, GameZoom.Normal, s.Layout), Strings.Get(tier))
            : Strings.Format("DensityValue", ZoomProfile.DpiFor(CustomHeight, GameZoom.Normal, s.Layout))),
    ];

    /// <summary>
    /// The density as typed or picked: a DPI for the max definition. Its
    /// first number is read; anything without one gives the distance back.
    /// </summary>
    public string DensityText
    {
        get => CustomLayoutHeight <= 0
            ? Strings.Get("DensityFollowsDistance")
            : Strings.Format("DensityValue", ZoomProfile.DpiFor(CustomHeight, GameZoom.Normal, CustomLayoutHeight));
        set
        {
            var digits = new string((value ?? string.Empty).SkipWhile(c => !char.IsAsciiDigit(c)).TakeWhile(char.IsAsciiDigit).ToArray());

            CustomLayoutHeight = int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var dpi) && dpi > 0
                ? new CustomQuality
                {
                    LayoutHeight = ZoomProfile.LayoutForDpi(
                        Math.Clamp(dpi, Core.Scrcpy.ScrcpyOptions.MinDisplayDpi, Core.Scrcpy.ScrcpyOptions.MaxDisplayDpi),
                        CustomHeight),
                }.Sanitized().LayoutHeight
                : 0;

            // Rewritten in its own form, "335 ppp", whatever was typed.
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// What the same interface asks at the smaller definitions, the ones a
    /// smaller window runs at: the answer to "and in 1080?".
    /// </summary>
    public string DensityDetail => CustomLayoutHeight <= 0
        ? string.Empty
        : Strings.Format(
            "DensityDetail",
            ZoomProfile.DpiFor(1080, GameZoom.Normal, CustomLayoutHeight),
            ZoomProfile.DpiFor(720, GameZoom.Normal, CustomLayoutHeight));

    /// <summary>True when the density typed in the custom quality takes the distance's place.</summary>
    public bool ZoomReplacedByDensity => IsCustomQuality && CustomLayoutHeight > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BitrateSummary))]
    [NotifyPropertyChangedFor(nameof(LinkSummary))]
    [NotifyPropertyChangedFor(nameof(QualityTips))]
    private int _customFps = 60;

    /// <summary>
    /// Image detail, in bits per pixel per frame.
    ///
    /// And not a bitrate in megabits, unlike what interfaces that
    /// drive only a single mirror offer: here the display resolution
    /// follows the window size, and an absolute bitrate would feast
    /// a small window and starve a large one.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BitrateSummary))]
    [NotifyPropertyChangedFor(nameof(LinkSummary))]
    [NotifyPropertyChangedFor(nameof(QualityTips))]
    private double _customBitsPerPixel = 0.09;

    /// <summary>
    /// "h264" or "h265". Nothing else is offered: measured with
    /// <c>scrcpy --list-encoders</c>, these are the only ones the
    /// reference phone encodes in hardware.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BitrateSummary))]
    [NotifyPropertyChangedFor(nameof(LinkSummary))]
    private string _customCodec = "h264";

    /// <summary>
    /// What the four numbers amount to, brought back to the only
    /// measure that matters.
    ///
    /// A bare bitrate means nothing: sixteen megabits are generous
    /// at 720p and miserable at 2160p. That is the mistake this
    /// project has already fallen into, and this sentence exists so
    /// it does not repeat itself under the user's hand.
    /// </summary>
    public string BitrateSummary => CurrentPlan.Summary;

    /// <summary>
    /// What the connection will receive, all windows combined.
    ///
    /// This is the line that sets this panel apart from a plain
    /// mirror's: KnfxHub opens several windows on a single phone over
    /// a single connection. Three accounts at twenty-five megabits
    /// ask for seventy-five, where a Wi-Fi 4 phone on 2.4 GHz
    /// delivers around sixty.
    /// </summary>
    public string LinkSummary => CurrentPlan.LinkSummary;

    /// <summary>
    /// The resolution actually requested, and whether the chosen
    /// ceiling changes anything about it.
    ///
    /// This is the answer to a discreet trap: the tier retained is
    /// the first one above the window, so raising the ceiling beyond
    /// the window size asks for nothing more. Without this line, one
    /// believes to gain detail where nothing is gained, and sometimes
    /// pays dearly to find out.
    /// </summary>
    public string DisplayFitSummary => Core.Scrcpy.DisplayFit.Describe(CustomHeight, OpenDisplay);

    private (int Width, int Height)? OpenDisplay => Core.Scrcpy.DisplayFit.FromCommandLine(
        _launcher.ActiveSessions.FirstOrDefault(s => s.IsAlive)?.CommandLine);

    private BitratePlan CurrentPlan
    {
        get
        {
            var (width, height) = Core.Scrcpy.DisplayFit.Planned(CustomHeight, OpenDisplay);

            return BitrateAdvice.Plan(
                CustomBitsPerPixel,
                width,
                height,
                CustomFps,
                CustomCodec,
                OpenWindowsOnBusiestDevice,
                QualityProfile.For(StreamQuality.Custom).CeilingKbps);
        }
    }

    /// <summary>
    /// Windows open on the phone that carries the most of them.
    ///
    /// It is that phone that decides: its connection and its encoder
    /// are the first to give way. Counting every window across every
    /// device would overstate the load on each.
    /// </summary>
    private int OpenWindowsOnBusiestDevice
    {
        get
        {
            var sessions = _launcher.ActiveSessions;

            return sessions.Count == 0
                ? 1
                : sessions
                    .GroupBy(s => s.Target.DeviceId, StringComparer.Ordinal)
                    .Max(g => g.Count());
        }
    }

    /// <summary>
    /// The heights on offer. The game displays in 16:9 and the width
    /// follows: a single list is therefore enough to describe the
    /// resolution.
    /// </summary>
    public IReadOnlyList<IntChoice> HeightChoices { get; } =
    [
        new("1280 x 720", 720),
        // Rendered 1360 x 768 in 16:9: DisplayLadder aligns each side on 8.
        new("1366 x 768", 768),
        new("1600 x 900", 900),
        new("1920 x 1080", 1080),
        new("2560 x 1440", 1440),
        new("3840 x 2160", 2160),
    ];

    /// <summary>
    /// The frame rates on offer. Ninety and a hundred and twenty are for
    /// fast screens: one account on a 13T Pro renders about a hundred
    /// frames on the virtual display (D194). A slower phone simply sends
    /// fewer, the value is a ceiling.
    /// </summary>
    public IReadOnlyList<IntChoice> FpsChoices { get; } =
    [
        new(Strings.Format("FpsChoice", 30), 30),
        new(Strings.Format("FpsChoice", 45), 45),
        new(Strings.Format("FpsChoice", 60), 60),
        new(Strings.Format("FpsChoice", 90), 90),
        new(Strings.Format("FpsChoice", 120), 120),
    ];

    /// <summary>
    /// The detail levels on offer, in bits per pixel per frame.
    ///
    /// The numbers are shown: they do not speak to everyone, but
    /// they speak to whoever chose this tier, and they make the
    /// tiers comparable with each other. The trade reference for
    /// well-made H.264 sits around 0.10, which is what "Standard"
    /// aims for.
    /// </summary>
    public IReadOnlyList<DoubleChoice> FinesseChoices { get; } =
    [
        new(Strings.Get("FinesseThrifty"), 0.06),
        new(Strings.Get("FinesseStandard"), 0.09),
        new(Strings.Get("FinesseFine"), 0.12),
        new(Strings.Get("FinesseVeryFine"), 0.16),
    ];

    /// <summary>
    /// Two codecs, not four. AV1 and VP8 only have a software
    /// encoder on the reference phone, as measured by
    /// "scrcpy --list-encoders": offering them would cost far more
    /// than they give back.
    /// </summary>
    public IReadOnlyList<TextChoice> CodecChoices { get; } =
    [
        new("H.264", "h264"),
        new(Strings.Get("CodecH265"), "h265"),
    ];

    /// <summary>
    /// The language of the interface. The empty value follows the
    /// display language of Windows, which is what the application
    /// does when told nothing.
    ///
    /// Languages are named in their own language: that is the
    /// convention, and it is the only way to be read by whoever does
    /// not understand the one currently displayed.
    /// </summary>
    public IReadOnlyList<TextChoice> LanguageChoices { get; } =
    [
        new("Windows", string.Empty),
        new("English", "en"),
        new("Français", "fr"),
        new("Español", "es"),
    ];

    [ObservableProperty]
    private string _language = string.Empty;

    /// <summary>
    /// True when the chosen language is not the one displayed, until
    /// the application has been restarted. The windows read their
    /// texts when built: retranslating them on the fly would require
    /// rebuilding all of them, for a setting touched once.
    /// </summary>
    [ObservableProperty]
    private bool _languageRestartNeeded;

    /// <summary>
    /// The language actually displayed, set at startup and unchanged
    /// since: it is the one the windows carry.
    /// </summary>
    private readonly string _languageInForce = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    partial void OnLanguageChanged(string value)
    {
        if (_loading)
        {
            return;
        }

        // The message used to appear on every change and never go
        // back down: going back to the starting language, that is
        // giving up, still left the invitation to restart, for an
        // application that had nothing left to change.
        //
        // What matters is not that the setting was touched, but that
        // the choice differs from what is displayed. "Windows" is
        // resolved the same way as at startup, so choosing it while
        // Windows already speaks that language asks for nothing
        // either.
        LanguageRestartNeeded = AppLanguage.NeedsRestart(
            value, CultureInfo.InstalledUICulture.Name, _languageInForce);

        _ = SaveAsync(settings => settings.Language = AppLanguage.Serves(value) ? value : string.Empty);
    }

    // Shortcuts tab, read only

    public ObservableCollection<HotkeySectionViewModel> Hotkeys { get; } = [];

    // Miscellaneous

    public string ProductName => ProductInfo.Name;

    public string Version => ProductInfo.Version;

    /// <summary>Display shortcut, recalled in clear in the window.</summary>
    [ObservableProperty]
    private string _toggleShortcutText = "Ctrl + P";

    /// <summary>
    /// What the update banner announces. Empty, it does not appear.
    /// </summary>
    [ObservableProperty]
    private string _updateText = string.Empty;

    /// <summary>
    /// True when the application updates itself on its own. It then
    /// downloads the release in the background and installs it on
    /// quitting, never in the middle of a session.
    /// </summary>
    [ObservableProperty]
    private bool _updatesAutomatic = true;

    partial void OnUpdatesAutomaticChanged(bool value)
    {
        // The guard was missing here, the only one among all the
        // settings: reading the preferences immediately rewrote the
        // file with what had just been found in it. No visible
        // consequence, but it is a write for nothing every time the
        // panel opens.
        if (_loading)
        {
            return;
        }

        _ = SaveAsync(settings => settings.UpdatesAutomatic = value);
    }

    /// <summary>The first start after an update opens what it brings.</summary>
    [ObservableProperty]
    private bool _showNotesAtStartup = true;

    partial void OnShowNotesAtStartupChanged(bool value)
    {
        if (_loading)
        {
            return;
        }

        _ = SaveAsync(settings => settings.ShowNotesAtStartup = value);
    }

    /// <summary>
    /// True when closing a game window also stops the game on the
    /// phone. False, the game survives its window and it reopens
    /// without having to log back in.
    /// </summary>
    [ObservableProperty]
    private bool _stopAppOnClose = true;

    partial void OnStopAppOnCloseChanged(bool value)
    {
        if (_loading)
        {
            return;
        }

        _ = SaveAsync(settings => settings.StopAppOnClose = value);
    }

    /// <summary>
    /// True when the game windows carry the battery and the play time in
    /// their title. Applied to the open windows at once, not at the next
    /// launch.
    /// </summary>
    [ObservableProperty]
    private bool _titleShowsStatus;

    partial void OnTitleShowsStatusChanged(bool value)
    {
        if (_loading)
        {
            return;
        }

        _ = ApplyTitleStatusAsync(value);
    }

    private async Task ApplyTitleStatusAsync(bool value)
    {
        // Fire and forget from the setter: a fault here was only ever
        // seen by the garbage collector.
        try
        {
            await SaveAsync(settings => settings.TitleShowsStatus = value).ConfigureAwait(true);
            _ = await _launcher.RefreshWindowTitlesAsync().ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Instances.ShowBanner(exception.Message);
        }
    }

    /// <summary>
    /// True when the phone's own screen goes dark while its accounts
    /// play on the PC. Held by its own windowless session beside the game
    /// windows, so it applies at once to the open ones (D216).
    /// </summary>
    [ObservableProperty]
    private bool _turnScreenOff;

    partial void OnTurnScreenOffChanged(bool value)
    {
        if (_loading)
        {
            return;
        }

        _ = ApplyStartupSettingAsync(
            async () =>
            {
                await _settings.SetTurnScreenOffAsync(value).ConfigureAwait(true);
                await _launcher.ApplyScreenOffAsync(value).ConfigureAwait(true);
            },
            keepsOld: _ => false);
    }

    /// <summary>
    /// True when the keyboard is presented to the phone as a
    /// plugged-in physical keyboard. The on-screen keyboard of some
    /// manufacturer overlays swallows the characters, and the window
    /// then answers the mouse without writing anything.
    /// </summary>
    [ObservableProperty]
    private bool _simulatedPhysicalKeyboard;

    /// <summary>
    /// Mouse presented to the phone as a plugged-in mouse.
    ///
    /// Last resort, and it only appears on a device whose refusal
    /// has been observed: see <see cref="ShowsSimulatedMouse" />.
    /// </summary>
    [ObservableProperty]
    private bool _simulatedPhysicalMouse;

    /// <summary>
    /// True when a device refuses input simulation, so when this
    /// mouse has a purpose.
    ///
    /// **Hidden the rest of the time, and that is the whole point.**
    /// A simulated mouse captures the machine's cursor; offering it
    /// to whoever does not have the fault would be selling a cure
    /// worse than the disease.
    /// </summary>
    public bool ShowsSimulatedMouse => _launcher.AnyInputRefused;

    partial void OnSimulatedPhysicalMouseChanged(bool value)
    {
        if (_loading)
        {
            return;
        }

        _ = ApplyStartupSettingAsync(() => _settings.SetSimulatedPhysicalMouseAsync(value));
    }

    partial void OnSimulatedPhysicalKeyboardChanged(bool value)
    {
        if (_loading)
        {
            return;
        }

        // The keyboard mode is a scrcpy startup argument: the open
        // windows wait for a reopen.
        _ = ApplyStartupSettingAsync(() => _settings.SetSimulatedPhysicalKeyboardAsync(value));
    }

    /// <summary>
    /// Rearrangement shortcut, shown next to the button. Empty when
    /// no shortcut is bound to the action.
    /// </summary>
    [ObservableProperty]
    private string _rearrangeShortcutText = string.Empty;

    /// <summary>Side by side shortcut, shown next to the button.</summary>
    [ObservableProperty]
    private string _tileShortcutText = string.Empty;

    /// <summary>Exit shortcut, shown under the Quit button.</summary>
    [ObservableProperty]
    private string _quitShortcutText = string.Empty;

    /// <summary>
    /// Apparent distance in the game, fixed when a session opens.
    /// </summary>
    [ObservableProperty]
    private GameZoom _zoom = GameZoom.Normal;

    /// <summary>True while the windows close and reopen.</summary>
    [ObservableProperty]
    private bool _isReopening;

    /// <summary>
    /// True while a window open at a startup setting's change still runs
    /// without it: the panel then offers "Reopen now" (D216).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsFullscreenBands), nameof(ShowsReopenBanner))]
    private bool _reopenPending;

    /// <summary>
    /// A game in full screen shows bands until it reopens (D223). A pending
    /// setting's line wins: the same reopen settles both.
    /// </summary>
    public bool ShowsFullscreenBands => !ReopenPending && _launcher.HasFullscreenBands;

    public bool ShowsReopenBanner => ReopenPending || ShowsFullscreenBands;

    private void RefreshFullscreenBands()
    {
        OnPropertyChanged(nameof(ShowsFullscreenBands));
        OnPropertyChanged(nameof(ShowsReopenBanner));
    }

    /// <summary>
    /// Send the phone's sound out to the PC.
    ///
    /// This is the sound of the whole device, not of one account:
    /// Android cannot isolate it by application. A single window per
    /// phone therefore carries it, otherwise the same stream would
    /// arrive in several copies.
    /// </summary>
    [ObservableProperty]
    private bool _audioEnabled;

    [ObservableProperty]
    private bool _sharpImage;

    /// <summary>The app windows resize freely, width and height apart.</summary>
    [ObservableProperty]
    private bool _freeWindowShape;

    public string Disclaimer =>
        Strings.Get("Disclaimer");

    /// <summary>Loads the state of the settings into the window.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        _loading = true;

        try
        {
            var settings = await _settings.GetAsync(cancellationToken).ConfigureAwait(true);

            // From the very first read: a fault can occur before any
            // write, and the report must already know what to
            // redact.
            RememberNames(settings);

            GameAnchor = settings.GameAnchor;

            var presets = await _settings.GetSizePresetsAsync(cancellationToken).ConfigureAwait(true);

            Quality = settings.Quality;
            Zoom = settings.GameZoom;
            UpdatesAutomatic = settings.UpdatesAutomatic;
            ShowNotesAtStartup = settings.ShowNotesAtStartup;
            StopAppOnClose = settings.StopAppOnClose;
            TurnScreenOff = settings.TurnScreenOff;
            TitleShowsStatus = settings.TitleShowsStatus;
            SimulatedPhysicalKeyboard = settings.SimulatedPhysicalKeyboard;
            SimulatedPhysicalMouse = settings.SimulatedPhysicalMouse;
            Language = settings.Language;
            AudioEnabled = settings.AudioEnabled;
            SharpImage = settings.SharpImage;
            FreeWindowShape = settings.FreeWindowShape;
            NudgeStep = Math.Clamp(settings.NudgeStep, 2, 16);
            ResizeStep = Math.Clamp(settings.ResizeStep, 2, 16);
            Guides.Restore(settings.GuidesDone, settings.GuideDone);
            Berries.Restore(settings.Berries, settings.BerryFavorites);
            Berries.PlantsEach = Math.Clamp(settings.BerryPlots, 1, 999);
            Berries.RestoreClocks(settings.BerryWaterClock, settings.BerryReadyClock);
            PcGamePath = string.IsNullOrWhiteSpace(settings.PcGamePath)
                ? GameLauncher.DetectPcGamePath() ?? string.Empty
                : settings.PcGamePath;
            PcGameAutoLaunch = settings.PcGameAutoLaunch;
            _launchPicks = settings.LaunchPicks is null ? null : [.. settings.LaunchPicks];
            PcGameCloseOnQuit = settings.PcGameCloseOnQuit;
            OnPropertyChanged(nameof(PcGameKept));
            OnPropertyChanged(nameof(PcGameLocked));
            ReadCustomQuality(settings);

            SizePercent = settings.CustomSizePercent > 0
                ? settings.CustomSizePercent
                : presets.PercentageAt(settings.SizeIndex);

            await RefreshHotkeysAsync(cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            _loading = false;
        }

        await Instances.RefreshAsync(cancellationToken).ConfigureAwait(true);
    }

    /// <summary>Rereads the shortcuts, after a change in the editor.</summary>
    public async Task RefreshHotkeysAsync(CancellationToken cancellationToken = default)
    {
        var hotkeys = await _settings.GetHotkeysAsync(cancellationToken).ConfigureAwait(true);

        Hotkeys.Clear();
        foreach (var section in HotkeySectionViewModel.Build(hotkeys))
        {
            Hotkeys.Add(section);
        }

        ToggleShortcutText = hotkeys.For(HotkeyAction.ToggleConfigurator)?.DisplayText ?? "Ctrl + P";

        // The actions on the bottom bar recall their shortcut, and
        // follow it when it is changed in the editor.
        RearrangeShortcutText = hotkeys.For(HotkeyAction.Rearrange)?.DisplayText ?? string.Empty;
        TileShortcutText = hotkeys.For(HotkeyAction.Tile)?.DisplayText ?? string.Empty;
        QuitShortcutText = hotkeys.For(HotkeyAction.Quit)?.DisplayText ?? string.Empty;

    }

    /// <summary>
    /// Refreshes what changes on its own: devices and states.
    /// </summary>
    public async Task PollAsync(CancellationToken cancellationToken)
    {
        await Instances.RefreshAsync(cancellationToken).ConfigureAwait(true);
        Instances.RefreshRunningState();
        RefreshConnection();
    }

    private readonly IUsbEnumerationInspector _usb;

    /// <summary>
    /// What the application can say about the connection, in one
    /// sentence.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsCableHelp))]
    [NotifyPropertyChangedFor(nameof(ConnectionIsHealthy))]
    [NotifyPropertyChangedFor(nameof(ShowsConnection))]
    private ConnectionVerdict _connection = ConnectionVerdict.NoDevice;

    /// <summary>
    /// False as long as the connection has never been checked.
    ///
    /// Without it, the block started from "no phone connected" and
    /// showed it when the panel opened, even before the first poll,
    /// only to contradict itself a second later. That was not a
    /// state of the connection, it was the absence of a measurement
    /// presented as a finding.
    ///
    /// Showing nothing is the only honest answer to "I do not know
    /// yet": an empty block teaches nothing, a block that is wrong
    /// undoes the trust granted to the ones that follow.
    /// </summary>
    private bool _connectionKnown;

    private string _lastUsbSummary = string.Empty;

    /// <summary>The sentence itself.</summary>
    public string ConnectionMessage => ConnectionCheck.Describe(Connection);

    /// <summary>
    /// True when the phone answers: the block then stays discreet.
    /// </summary>
    public bool ConnectionIsHealthy => Connection == ConnectionVerdict.Ready;

    /// <summary>
    /// True when the block has something to say: the connection has
    /// been checked, and what was found in it calls for an
    /// explanation.
    /// </summary>
    public bool ShowsConnection => _connectionKnown && ConnectionCheck.NeedsExplaining(Connection);

    /// <summary>True when the cable sheet has something to offer.</summary>
    public bool ShowsCableHelp => ConnectionCheck.NeedsCableHelp(Connection);

    /// <summary>
    /// Rereads the verdict.
    ///
    /// Windows's opinion is asked only when ADB sees nothing: that is
    /// the only case where it brings something, and an enumeration
    /// on every poll would cost without giving anything back.
    /// </summary>
    private void RefreshConnection()
    {
        var states = Instances.DeviceStates;

        var seen = states.Contains(AdbDeviceState.Device);
        var faults = seen ? [] : _usb.Faults();

        // Only when ADB is silent and Windows blames nothing: the one case
        // where knowing an Honor or Huawei is plugged in changes the advice.
        IReadOnlyList<UsbPresence> present = seen || faults.Count > 0 || states.Count > 0 ? [] : _usb.Present();
        var adbInterfaces = present.Any(d => d.IsDebugInterface) ? _usb.AdbInterfaces() : 0;

        var avant = Connection;
        var connuAvant = _connectionKnown;

        Connection = ConnectionCheck.Of(states, faults, toolsReady: true, present, adbInterfaces);
        _connectionKnown = true;

        OnPropertyChanged(nameof(ConnectionMessage));

        // The empty list says the real reason when there is one, not the
        // general steps: a player who reads "no device" while Windows knows
        // the driver is missing went looking in the wrong place.
        Instances.NoDeviceHelp = ConnectionCheck.NeedsExplaining(Connection)
            ? ConnectionMessage
            : Strings.Get("NoDeviceHelp");

        // What Windows holds, once per change: from a player's report, it
        // tells why adb sees nothing, without asking for a screenshot.
        if (UsbPresence.Summarize(present) is { Length: > 0 } usb && usb != _lastUsbSummary)
        {
            Serilog.Log.Information("USB vu par Windows : {Usb} ; interfaces Android : {Adb}.",
                UsbPresence.SummarizeForLog(present), adbInterfaces);
        }

        _lastUsbSummary = UsbPresence.Summarize(present);

        // The first check does not necessarily change the verdict,
        // but it changes the right to show it.
        if (!connuAvant)
        {
            OnPropertyChanged(nameof(ShowsConnection));
        }

        if (Connection != avant)
        {
            Serilog.Log.Information(
                "Liaison : {Verdict} ({Appareils} appareil(s) vu(s), {Defauts} défaut(s) USB).",
                Connection,
                states.Count,
                faults.Count);
        }
    }

    [RelayCommand]
    private async Task SetAnchorAsync(WindowAnchor anchor)
    {
        // A window chosen above the grid goes to that spot alone; with
        // none, the grid sets where all the windows gather, as before.
        if (PlacingRow is not { } row)
        {
            GameAnchor = anchor;
            return;
        }

        if (!await Instances.PlaceWindowAtAsync(row, anchor).ConfigureAwait(true))
        {
            Instances.ShowBanner(Strings.Format("PlaceWindowNotOpen", row.Name));
        }
    }

    /// <summary>
    /// The window the grid places, or null for all of them. Chosen in the
    /// list above the grid, among the open windows.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPlacingAll))]
    [NotifyPropertyChangedFor(nameof(ShownSizeLocked))]
    [NotifyPropertyChangedFor(nameof(ShownPositionLocked))]
    [NotifyPropertyChangedFor(nameof(ShownTabbed))]
    private InstanceRowViewModel? _placingRow;

    /// <summary>The tabbed frame as shown: the chosen window in it, or with "All", every open one.</summary>
    public bool ShownTabbed
    {
        get
        {
            if (PlacingRow is { } row)
            {
                return row.IsTabbed;
            }

            var open = Instances.Rows.Where(r => r.IsRunning).ToList();
            return open.Count > 0 && open.All(r => r.IsTabbed);
        }
    }

    /// <summary>Puts the chosen window, or all the open ones, in the tabbed frame, or takes them out.</summary>
    [RelayCommand]
    private void ToggleTabbed()
    {
        if (PlacingRow is { } row)
        {
            row.IsTabbed = !row.IsTabbed;
            RaiseSelectionShown();
            return;
        }

        var open = Instances.Rows.Where(r => r.IsRunning).ToList();

        if (open.Count == 0)
        {
            Instances.ShowBanner(Strings.Get("ColumnNothingOpen"));
            return;
        }

        var tabbing = !open.All(r => r.IsTabbed);

        foreach (var each in open.Where(r => r.IsTabbed != tabbing))
        {
            each.IsTabbed = tabbing;
        }

        RaiseSelectionShown();
    }

    /// <summary>
    /// The position padlock as shown: the chosen window's, or with "All",
    /// closed when every open window is held in place.
    /// </summary>
    public bool ShownPositionLocked
    {
        get
        {
            if (PlacingRow is { } row)
            {
                return row.IsLocked;
            }

            var open = Instances.Rows.Where(r => r.IsRunning).ToList();
            return open.Count > 0 && open.All(r => r.IsLocked);
        }
    }

    /// <summary>
    /// The position padlock: the chosen window, or all the open ones, held
    /// where they are, out of every automatic placement; or given back to it.
    /// </summary>
    [RelayCommand]
    private void TogglePositionLock()
    {
        if (PlacingRow is { } row)
        {
            row.IsLocked = !row.IsLocked;
            RaiseSelectionShown();
            return;
        }

        var open = Instances.Rows.Where(r => r.IsRunning).ToList();

        if (open.Count == 0)
        {
            Instances.ShowBanner(Strings.Get("ColumnNothingOpen"));
            return;
        }

        var locking = !open.All(r => r.IsLocked);

        foreach (var each in open.Where(r => r.IsLocked != locking))
        {
            each.IsLocked = locking;
        }

        RaiseSelectionShown();
    }

    /// <summary>True when "All" is chosen: no single window in the list.</summary>
    public bool IsPlacingAll => PlacingRow is null;

    /// <summary>
    /// What the list shows when "All" is chosen: the keys of the open
    /// windows, "All: F1, F2, F3".
    /// </summary>
    public string AllWindowsLabel
    {
        get
        {
            var keys = Instances.Rows
                .Where(r => r.IsRunning)
                .Select(r => r.AccountKey ?? r.Name)
                .Where(k => !string.IsNullOrWhiteSpace(k))
                .ToList();

            return keys.Count == 0
                ? Strings.Get("PlaceAllNoneOpen")
                : Strings.Format("PlaceAllLabel", string.Join(", ", keys));
        }
    }

    /// <summary>
    /// The padlock as shown: the chosen window's, or with "All", closed
    /// when every open window is locked.
    /// </summary>
    public bool ShownSizeLocked
    {
        get
        {
            if (PlacingRow is { } row)
            {
                return row.IsSizeLocked;
            }

            var open = Instances.Rows.Where(r => r.IsRunning).ToList();
            return open.Count > 0 && open.All(r => r.IsSizeLocked);
        }
    }

    private void RaiseSelectionShown()
    {
        OnPropertyChanged(nameof(AllWindowsLabel));
        OnPropertyChanged(nameof(ShownSizeLocked));
        OnPropertyChanged(nameof(ShownPositionLocked));
        OnPropertyChanged(nameof(ShownTabbed));
    }

    /// <summary>The open windows, for the list above the grid; refreshed as it opens.</summary>
    public System.Collections.ObjectModel.ObservableCollection<InstanceRowViewModel> PlaceableRows { get; } = [];

    /// <summary>Fills the list above the grid with the windows open now.</summary>
    public void RefreshPlaceableRows()
    {
        var keep = PlacingRow;

        PlaceableRows.Clear();

        foreach (var row in Instances.Rows.Where(r => r.IsRunning))
        {
            PlaceableRows.Add(row);
        }

        PlacingRow = keep is not null && PlaceableRows.Contains(keep) ? keep : null;
        RaiseSelectionShown();
    }

    /// <summary>The steps offered for the arrows, in pixels.</summary>
    public IReadOnlyList<int> NudgeSteps { get; } = [2, 4, 6, 8, 10, 12, 14, 16];

    /// <summary>One step of the arrows that move the column, in pixels.</summary>
    [ObservableProperty]
    private int _nudgeStep = 10;

    partial void OnNudgeStepChanged(int value)
    {
        if (_loading)
        {
            return;
        }

        _ = SaveAsync(s => s.NudgeStep = Math.Clamp(value, 2, 16));
    }

    [RelayCommand]
    private Task NudgeUpAsync() => NudgeAsync(0, -NudgeStep);

    [RelayCommand]
    private Task NudgeDownAsync() => NudgeAsync(0, NudgeStep);

    [RelayCommand]
    private Task NudgeLeftAsync() => NudgeAsync(-NudgeStep, 0);

    [RelayCommand]
    private Task NudgeRightAsync() => NudgeAsync(NudgeStep, 0);

    /// <summary>
    /// True when the arrows move only the window chosen above the grid;
    /// false, the whole column of open windows.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NudgeColumn))]
    private bool _nudgeOneWindow;

    /// <summary>The other side of <see cref="NudgeOneWindow" />, for its radio button.</summary>
    public bool NudgeColumn
    {
        get => !NudgeOneWindow;
        set => NudgeOneWindow = !value;
    }

    /// <summary>Moves the open windows together, or the chosen one, by one step.</summary>
    private async Task NudgeAsync(int dx, int dy)
    {
        if (NudgeOneWindow)
        {
            if (PlacingRow is not { } row)
            {
                Instances.ShowBanner(Strings.Get("NudgeChooseWindow"));
                return;
            }

            if (row.IsManaged)
            {
                row.IsManaged = false;
                await Task.Delay(150).ConfigureAwait(true);
            }

            if (await _launcher.NudgeWindowsAsync(dx, dy, row.Key).ConfigureAwait(true) == 0)
            {
                Instances.ShowBanner(Strings.Format("PlaceWindowNotOpen", row.Name));
            }

            return;
        }

        await SetOpenWindowsAsideAsync().ConfigureAwait(true);

        if (await _launcher.NudgeWindowsAsync(dx, dy).ConfigureAwait(true) == 0)
        {
            Instances.ShowBanner(Strings.Get("ColumnNothingOpen"));
        }
    }

    /// <summary>One step of the resize arrows, in pixels.</summary>
    [ObservableProperty]
    private int _resizeStep = 10;

    partial void OnResizeStepChanged(int value)
    {
        if (_loading)
        {
            return;
        }

        _ = SaveAsync(s => s.ResizeStep = Math.Clamp(value, 2, 16));
    }

    /// <summary>
    /// True when the resize arrows change only the window chosen in the
    /// list; false, every open window.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ResizeColumn))]
    private bool _resizeOneWindow;

    /// <summary>The other side of <see cref="ResizeOneWindow" />, for its radio button.</summary>
    public bool ResizeColumn
    {
        get => !ResizeOneWindow;
        set => ResizeOneWindow = !value;
    }

    // The arrows move the right edge (left, right) or the bottom (up,
    // down); the top left corner stays put.
    [RelayCommand]
    private Task WiderAsync() => ResizeAsync(ResizeStep, 0);

    [RelayCommand]
    private Task NarrowerAsync() => ResizeAsync(-ResizeStep, 0);

    [RelayCommand]
    private Task TallerAsync() => ResizeAsync(0, ResizeStep);

    [RelayCommand]
    private Task ShorterAsync() => ResizeAsync(0, -ResizeStep);

    /// <summary>Resizes the open windows together, or the chosen one, by one step.</summary>
    private async Task ResizeAsync(int dw, int dh)
    {
        string? onlyKey = null;
        string? name = null;

        if (ResizeOneWindow)
        {
            if (PlacingRow is not { } row)
            {
                Instances.ShowBanner(Strings.Get("NudgeChooseWindow"));
                return;
            }

            if (row.IsManaged)
            {
                row.IsManaged = false;
                await Task.Delay(150).ConfigureAwait(true);
            }

            onlyKey = row.Key;
            name = row.Name;
        }
        else
        {
            await SetOpenWindowsAsideAsync().ConfigureAwait(true);
        }

        var (resized, locked) = await _launcher.ResizeWindowsAsync(dw, dh, onlyKey).ConfigureAwait(true);

        if (resized > 0)
        {
            return;
        }

        if (locked > 0)
        {
            Instances.ShowBanner(Strings.Get("ResizeLocked"));
        }
        else if (name is not null)
        {
            Instances.ShowBanner(Strings.Format("PlaceWindowNotOpen", name));
        }
        else
        {
            Instances.ShowBanner(Strings.Get("ColumnNothingOpen"));
        }
    }

    /// <summary>
    /// Sets the open windows aside, as their padlock would, so the
    /// automatic placements leave where they are put alone.
    /// </summary>
    private async Task SetOpenWindowsAsideAsync()
    {
        var setAside = false;

        foreach (var row in Instances.Rows.Where(r => r.IsRunning && r.IsManaged))
        {
            row.IsManaged = false;
            setAside = true;
        }

        if (setAside)
        {
            await Task.Delay(150).ConfigureAwait(true);
        }
    }

    /// <summary>The open windows in a column against the left edge.</summary>
    [RelayCommand]
    private Task ColumnLeftAsync() => ColumnAsync(right: false);

    /// <summary>The open windows in a column against the right edge.</summary>
    [RelayCommand]
    private Task ColumnRightAsync() => ColumnAsync(right: true);

    /// <summary>The open windows side by side against the top edge.</summary>
    [RelayCommand]
    private Task RowTopAsync() => RowAsync(bottom: false);

    /// <summary>The open windows side by side against the bottom edge.</summary>
    [RelayCommand]
    private Task RowBottomAsync() => RowAsync(bottom: true);

    private async Task RowAsync(bool bottom)
    {
        await SetOpenWindowsAsideAsync().ConfigureAwait(true);

        if (await _launcher.RowAsync(bottom).ConfigureAwait(true) == 0)
        {
            Instances.ShowBanner(Strings.Get("ColumnNothingOpen"));
        }
    }

    /// <summary>
    /// Sets the open windows aside, as their padlock would, so the
    /// automatic placements leave the column alone, then lines them up.
    /// </summary>
    private async Task ColumnAsync(bool right)
    {
        await SetOpenWindowsAsideAsync().ConfigureAwait(true);

        if (await _launcher.ColumnAsync(right).ConfigureAwait(true) == 0)
        {
            Instances.ShowBanner(Strings.Get("ColumnNothingOpen"));
        }
    }

    /// <summary>
    /// The size padlock beside the window list: locks the chosen window at
    /// its size now, or frees it. Locked, it can still be moved.
    /// </summary>
    [RelayCommand]
    private async Task ToggleSizeLockAsync()
    {
        if (PlacingRow is { } row)
        {
            await Instances.ToggleSizeLockCommand.ExecuteAsync(row).ConfigureAwait(true);
            RaiseSelectionShown();
            return;
        }

        // "All": every open window locked at once, or freed at once when
        // they all already are.
        var open = Instances.Rows.Where(r => r.IsRunning).ToList();

        if (open.Count == 0)
        {
            Instances.ShowBanner(Strings.Get("ColumnNothingOpen"));
            return;
        }

        var locking = !open.All(r => r.IsSizeLocked);

        foreach (var each in open.Where(r => r.IsSizeLocked != locking))
        {
            await Instances.ToggleSizeLockCommand.ExecuteAsync(each).ConfigureAwait(true);
        }

        RaiseSelectionShown();
    }

    // ---- The PC game ---------------------------------------------------

    /// <summary>Where PokeMMO.exe is, found or chosen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PcGamePathShown))]
    private string _pcGamePath = string.Empty;

    partial void OnPcGamePathChanged(string value) => _ = SaveAsync(s => s.PcGamePath = value);

    /// <summary>The path, or a word saying none is chosen.</summary>
    public string PcGamePathShown => string.IsNullOrWhiteSpace(PcGamePath) ? Strings.Get("PcGameNoPath") : PcGamePath;

    /// <summary>True to start the PC game with KnfxHub.</summary>
    [ObservableProperty]
    private bool _pcGameAutoLaunch;

    partial void OnPcGameAutoLaunchChanged(bool value) => _ = SaveAsync(s => s.PcGameAutoLaunch = value);

    /// <summary>True to close the PC game when KnfxHub quits.</summary>
    [ObservableProperty]
    private bool _pcGameCloseOnQuit;

    partial void OnPcGameCloseOnQuitChanged(bool value) => _ = SaveAsync(s => s.PcGameCloseOnQuit = value);

    /// <summary>Where the PC game is kept, in words.</summary>
    public string PcGameKept => _launcher.PcGameRect is { } rect
        ? Strings.Format("PcGameKeptAt", rect.Width, rect.Height, rect.X, rect.Y)
        : Strings.Get("PcGameNotKept");

    [RelayCommand]
    private void ChoosePcGame()
    {
        if (_dialogs.AskWhichFileToRead(Strings.Get("PcGameFileFilter"), Strings.Get("PcGameChooseTitle")) is { } path)
        {
            PcGamePath = path;
        }
    }

    // ---- "Tout lancer" and its menu --------------------------------------

    private const string PcPick = "pc";

    /// <summary>The pause between two launches of "Tout lancer".</summary>
    private static readonly TimeSpan LaunchGap = TimeSpan.FromSeconds(2);

    private List<string>? _launchPicks;

    /// <summary>The menu's lines: each connected tablet's account, then the PC game.</summary>
    public System.Collections.ObjectModel.ObservableCollection<LaunchChoice> LaunchChoices { get; } = [];

    public bool HasLaunchChoices => LaunchChoices.Count > 0;

    /// <summary>The menu beside "Tout lancer": read afresh each time it opens.</summary>
    [ObservableProperty]
    private bool _isLaunchMenuOpen;

    partial void OnIsLaunchMenuOpenChanged(bool value)
    {
        if (value)
        {
            RefreshLaunchChoices();
        }
    }

    private void RefreshLaunchChoices()
    {
        LaunchChoices.Clear();

        // Each line named after its tablet. Two tablets of the same model get
        // "(1)", "(2)" in the devices page's order.
        var connected = Instances.Rows.Where(r => r.IsDeviceConnected).ToList();
        static string ModelOf(InstanceRowViewModel r) => r.Device?.Name ?? r.Instance.DeviceName;
        var devices = connected.Select(r => r.DeviceId).Distinct(StringComparer.Ordinal).ToList();

        foreach (var row in connected)
        {
            var model = ModelOf(row);
            var twins = devices.Where(d => connected.First(r => r.DeviceId == d) is var first && ModelOf(first) == model).ToList();
            var label = twins.Count > 1 ? $"{model} ({twins.IndexOf(row.DeviceId) + 1})" : model;

            // Never "PokeMMO": a second account on the same tablet is just numbered.
            var accounts = connected.Where(r => r.DeviceId == row.DeviceId).ToList();

            if (accounts.Count > 1)
            {
                label += $" · compte {accounts.IndexOf(row) + 1}";
            }

            LaunchChoices.Add(new LaunchChoice(row.Key, label, IsPicked(row.Key), OnLaunchPicked));
        }

        if (!string.IsNullOrWhiteSpace(PcGamePath))
        {
            LaunchChoices.Add(new LaunchChoice(PcPick, "PokeMMO PC", IsPicked(PcPick), OnLaunchPicked));
        }

        OnPropertyChanged(nameof(HasLaunchChoices));
    }

    // Never chosen yet: every tablet, as before the menu, and not the PC game.
    private bool IsPicked(string key) => _launchPicks is null ? key != PcPick : _launchPicks.Contains(key);

    private void OnLaunchPicked()
    {
        // Ticks of what is not listed now (a tablet unplugged) are kept.
        var shown = LaunchChoices.Select(l => l.Key).ToHashSet(StringComparer.Ordinal);
        List<string> picks = [.. (_launchPicks ?? []).Where(k => !shown.Contains(k))];
        picks.AddRange(LaunchChoices.Where(l => l.IsChecked).Select(l => l.Key));
        _launchPicks = picks;
        _ = SaveAsync(s => s.LaunchPicks = [.. picks]);
    }

    /// <summary>Opens, all at once, what is ticked in the menu and not open yet.</summary>
    [RelayCommand]
    private async Task LaunchPickedAsync()
    {
        var rows = Instances.Rows.Where(r => !r.IsRunning && IsPicked(r.Key)).ToList();
        var pc = IsPicked(PcPick) && !string.IsNullOrWhiteSpace(PcGamePath) && !_launcher.IsPcGameOpen;

        if (rows.Count == 0 && !pc)
        {
            Instances.ShowBanner(Strings.Get("NothingToLaunch"));
            return;
        }

        // One at a time, each finished before the next, with a breath between:
        // several at once overloaded the tablets and the link to them.
        var first = true;

        foreach (var row in rows)
        {
            if (!first)
            {
                await Task.Delay(LaunchGap).ConfigureAwait(true);
            }

            first = false;

            // Unplugged or opened by hand meanwhile: skipped.
            if (row.IsRunning || !row.IsDeviceConnected)
            {
                continue;
            }

            await Instances.LaunchInstanceCommand.ExecuteAsync(row).ConfigureAwait(true);
        }

        // The PC game last, once the tablets are under way.
        if (pc && !_launcher.IsPcGameOpen)
        {
            if (!first)
            {
                await Task.Delay(LaunchGap).ConfigureAwait(true);
            }

            await LaunchPcGameAsync().ConfigureAwait(true);
        }

        // Once all are open and have settled, each window goes back to its
        // usual place, as set (the PC game puts itself back when it is kept).
        if (rows.Count > 0)
        {
            await Task.Delay(LaunchGap).ConfigureAwait(true);
            _ = await _launcher.ArrangeAsync().ConfigureAwait(true);
        }
    }

    [RelayCommand]
    private async Task LaunchPcGameAsync()
    {
        switch (await _launcher.LaunchPcGameAsync().ConfigureAwait(true))
        {
            case GameLauncher.PcGameResult.NoPath:
                Instances.ShowBanner(Strings.Get("PcGameNeedsPath"));
                break;
            case GameLauncher.PcGameResult.Failed:
                Instances.ShowBanner(Strings.Get("PcGameFailed"));
                break;
        }
    }

    [RelayCommand]
    private async Task FitPcGameLeftAsync()
    {
        if (await _launcher.FitPcGameLeftAsync().ConfigureAwait(true) == GameLauncher.PcGameResult.NotOpen)
        {
            Instances.ShowBanner(Strings.Get("PcGameNotOpen"));
        }

        OnPropertyChanged(nameof(PcGameKept));
    }

    [RelayCommand]
    private async Task RememberPcGameAsync()
    {
        if (await _launcher.RememberPcGameAsync().ConfigureAwait(true) == GameLauncher.PcGameResult.NotOpen)
        {
            Instances.ShowBanner(Strings.Get("PcGameNotOpen"));
        }

        OnPropertyChanged(nameof(PcGameKept));
    }

    [RelayCommand]
    private async Task ForgetPcGameAsync()
    {
        await _launcher.ForgetPcGameAsync().ConfigureAwait(true);
        OnPropertyChanged(nameof(PcGameKept));
        OnPropertyChanged(nameof(PcGameLocked));
    }

    /// <summary>True when the PC game is padlocked in place.</summary>
    public bool PcGameLocked => _launcher.IsPcGameLocked;

    /// <summary>Closes or opens the PC game's padlock.</summary>
    [RelayCommand]
    private async Task TogglePcGameLockAsync()
    {
        if (await _launcher.SetPcGameLockAsync(!_launcher.IsPcGameLocked).ConfigureAwait(true) == GameLauncher.PcGameResult.NotOpen)
        {
            Instances.ShowBanner(Strings.Get("PcGameNotOpen"));
        }

        OnPropertyChanged(nameof(PcGameKept));
        OnPropertyChanged(nameof(PcGameLocked));
    }

    /// <summary>Back to placing all the windows together.</summary>
    [RelayCommand]
    private void PlaceAll() => PlacingRow = null;

    /// <summary>
    /// Writes the settings to a file, to carry them elsewhere.
    ///
    /// The file itself, as it is on disk: what gets read back is
    /// exactly what was written.
    /// </summary>
    [RelayCommand]
    private async Task ExportSettingsAsync()
    {
        var path = _dialogs.AskWhereToSave(
            SettingsBackup.SuggestedFileName,
            Strings.Get("SettingsFileFilter"),
            Strings.Get("ExportSettings"));

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            var content = await _settings.ExportAsync().ConfigureAwait(true);

            await File.WriteAllTextAsync(path, content).ConfigureAwait(true);

            _dialogs.ShowInformation(Strings.Format("SettingsExported", path));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowWarning(exception.Message);
        }
    }

    /// <summary>
    /// Restores settings written elsewhere, after confirmation.
    ///
    /// The action replaces everything: the accounts, the profiles,
    /// the shortcuts. It is therefore confirmed, and it plainly
    /// refuses a file it cannot read rather than apply half of it.
    /// </summary>
    [RelayCommand]
    private async Task ImportSettingsAsync()
    {
        var path = _dialogs.AskWhichFileToRead(
            Strings.Get("SettingsFileFilter"),
            Strings.Get("ImportSettings"));

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        if (!_dialogs.Confirm(Strings.Get("ImportSettingsConfirm"), Strings.Get("ImportSettings")))
        {
            return;
        }

        try
        {
            var content = await File.ReadAllTextAsync(path).ConfigureAwait(true);

            var verdict = await _settings.ImportAsync(content).ConfigureAwait(true);

            var message = verdict switch
            {
                BackupVerdict.Usable => Strings.Get("SettingsImported"),
                BackupVerdict.TooNew => Strings.Get("SettingsFileTooNew"),
                BackupVerdict.Foreign => Strings.Get("SettingsFileForeign"),
                _ => Strings.Get("SettingsFileUnreadable"),
            };

            if (verdict == BackupVerdict.Usable)
            {
                // The whole document was replaced: the panel only rereads
                // it on its first opening, the shortcuts stayed registered
                // and the accounts cached, all on the old values until a
                // restart.
                await _launcher.ReloadHotkeysAsync().ConfigureAwait(true);
                Instances.InvalidateInstances();
                await LoadAsync().ConfigureAwait(true);

                _dialogs.ShowInformation(message);
            }
            else
            {
                _dialogs.ShowWarning(message);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowWarning(exception.Message);
        }
    }

    /// <summary>
    /// Stacks the windows onto the active one, or onto the first.
    /// </summary>
    [RelayCommand]
    private async Task RearrangeAsync() => await _launcher.StackOnActiveAsync().ConfigureAwait(true);

    [RelayCommand]
    private async Task ArrangeAsync(CancellationToken cancellationToken)
    {
        var moved = await _launcher.ArrangeAsync(cancellationToken).ConfigureAwait(true);

        if (moved == 0)
        {
            Instances.ShowBanner(Strings.Get("NothingToRearrange"));
        }
    }

    /// <summary>The panel's twin of the fullscreen shortcut, asked on 2026-10-17.</summary>
    [RelayCommand]
    private async Task FullscreenAsync() => await _launcher.ToggleFullscreenAsync().ConfigureAwait(true);

    /// <summary>
    /// Places the windows side by side, the active one on the right.
    /// </summary>
    [RelayCommand]
    private async Task TileAsync()
    {
        var placed = await _launcher.TileAsync().ConfigureAwait(true);

        if (placed == 0)
        {
            Instances.ShowBanner(Strings.Get("NothingToTile"));
        }
    }

    /// <summary>
    /// Places the windows in a grid, in the order of the list.
    /// </summary>
    [RelayCommand]
    private async Task GridAsync()
    {
        var placed = await _launcher.GridAsync().ConfigureAwait(true);

        if (placed == 0)
        {
            Instances.ShowBanner(Strings.Get("NothingToTile"));
        }
    }

    /// <summary>
    /// Gives the report the names the person has chosen, so it can
    /// redact them. Neither account names nor profile names can be
    /// guessed by a pattern, and nothing stops someone from putting
    /// their in-game nickname there.
    ///
    /// The phones' identities too, open or not: the report only knew those
    /// of open sessions, and a USB serial number, logged by a failed ADB
    /// command, left with the report of a phone whose game would not open.
    /// </summary>
    private void RememberNames(AppSettingsDocument document) =>
        _reporter.Names =
        [
            .. document.LaunchProfiles.Select(p => p.Name),
            .. document.Instances.Select(i => i.UserName),
            .. document.Instances.Select(i => i.CustomName ?? string.Empty),
            .. document.Instances.Select(i => i.DeviceId),
        ];

    /// <summary>
    /// True when a fault has been recorded without being shown. The
    /// line that announces it can be ignored: it is not a dialog
    /// box, so a fault that repeats blocks nothing.
    /// </summary>
    public bool HasIncident => _reporter.Incidents > 0;

    /// <summary>
    /// Opens the report window, with or without an incident behind
    /// it.
    ///
    /// A problem is not always a crash: a window that will not open,
    /// a missing account, a guide that fails to load can also be
    /// told, and it must be possible to do so without waiting for a
    /// fault.
    /// </summary>
    [RelayCommand]
    private void ReportProblem()
    {
        var title = Strings.Get("ReportProblem");

        new Windows.ProblemWindow(_dialogs, title, _reporter.Compose(title), detail: null)
        {
            Logs = _paths.LogsDirectory,
        }.ShowDialog();
    }

    /// <summary>
    /// Opens the community server in the browser. Nothing to build here,
    /// so no event: the model hands the address over itself.
    /// </summary>
    [RelayCommand]
    private void Discord() => _dialogs.OpenUrl(ProductInfo.DiscordUrl);

    [RelayCommand]
    private void Changelog() =>
        _dialogs.OpenUrl(KnfxHub.Core.Updates.ReleaseNotes.ChangelogUrl(Strings.Spoken.TwoLetterISOLanguageName));

    /// <summary>Shows what the pending version brings.</summary>
    [RelayCommand]
    private void UpdateNotes() => UpdateNotesRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Requested from the update banner, same reason.</summary>
    public event EventHandler? UpdateNotesRequested;

    [RelayCommand]
    private void OpenLogs() => _dialogs.OpenFolder(_paths.LogsDirectory);

    /// <summary>
    /// Saves one setting of the panel. Most callers fire and forget from a
    /// setter: a write that threw left the switch on a value never saved,
    /// and only the garbage collector saw it. The banner says it instead.
    /// </summary>
    private async Task SaveAsync(Action<AppSettingsDocument> mutate)
    {
        if (_loading)
        {
            return;
        }

        try
        {
            await _settings.UpdateAsync(mutate).ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Instances.ShowBanner(exception.Message);
        }
    }

    partial void OnGameAnchorChanged(WindowAnchor value)
    {
        // The rearrangement follows the loading guard, like saving
        // does: without it, reading the settings back at startup
        // would rearrange every window and erase their remembered
        // geometry before the user has even touched anything.
        if (_loading)
        {
            return;
        }

        _ = ApplyAnchorAsync(value);
    }

    /// <summary>
    /// Saves the chosen corner, then rearranges the windows.
    ///
    /// The write is awaited: the rearrangement reads the settings
    /// back to get the corner from them, and launching both at once
    /// made it read the old value back. Clicking a cell then did
    /// nothing visible.
    /// </summary>
    private async Task ApplyAnchorAsync(WindowAnchor value)
    {
        await SaveAsync(s => s.GameAnchor = value).ConfigureAwait(true);
        await _launcher.ArrangeAsync().ConfigureAwait(true);
    }

    partial void OnSizePercentChanged(int value)
    {
        if (_loading)
        {
            return;
        }

        _ = FollowSliderAsync(value);
        _ = PersistSizeSoonAsync(value);
    }

    /// <summary>
    /// Follows the slider as closely as possible. One move at a
    /// time: the notches arrive faster than the windows can move,
    /// and stacking them would leave the size trailing behind the
    /// slider. Only the last value received during a move is applied
    /// afterward.
    /// </summary>
    private async Task FollowSliderAsync(int percent)
    {
        if (_movingWindows)
        {
            _pendingPercent = percent;
            return;
        }

        _movingWindows = true;

        try
        {
            var next = percent;

            while (true)
            {
                await _launcher.ApplyPercentAsync(next, persist: false).ConfigureAwait(true);

                if (_pendingPercent is not { } queued)
                {
                    break;
                }

                _pendingPercent = null;
                next = queued;
            }
        }
        finally
        {
            _movingWindows = false;
        }
    }

    /// <summary>
    /// Writes the size once the slider has settled. Otherwise every
    /// notch would trigger a full rewrite of the settings file.
    /// </summary>
    private async Task PersistSizeSoonAsync(int percent)
    {
        _persistSize?.Cancel();
        _persistSize?.Dispose();

        var cancellation = new CancellationTokenSource();
        _persistSize = cancellation;

        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(400), cancellation.Token).ConfigureAwait(true);

            await _launcher.ApplyPercentAsync(percent, persist: true, cancellation.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // The slider moved again: it is the next value that counts.
        }
    }

    partial void OnQualityChanged(StreamQuality value)
    {
        if (_loading)
        {
            return;
        }

        _ = ApplyStartupSettingAsync(() => _settings.SetQualityAsync(value));
    }

    partial void OnZoomChanged(GameZoom value)
    {
        if (_loading)
        {
            return;
        }

        _ = ApplyStartupSettingAsync(() => _settings.SetZoomAsync(value));
    }

    partial void OnCustomHeightChanged(int value) => SaveCustomQuality();

    partial void OnCustomFpsChanged(int value) => SaveCustomQuality();

    partial void OnCustomBitsPerPixelChanged(double value) => SaveCustomQuality();

    partial void OnCustomCodecChanged(string value) => SaveCustomQuality();

    partial void OnCustomLayoutHeightChanged(int value) => SaveCustomQuality();

    /// <summary>
    /// Restores the four fine values from the settings. Called
    /// under the loading guard, like the quality and the distance.
    /// </summary>
    private void ReadCustomQuality(AppSettingsDocument document)
    {
        var custom = document.CustomQuality.Sanitized();

        CustomHeight = custom.MaximumDisplayHeight;
        CustomFps = custom.MaxFps;
        CustomBitsPerPixel = custom.BitsPerPixel;
        CustomCodec = custom.VideoCodec;
        CustomLayoutHeight = custom.LayoutHeight;
    }

    /// <summary>
    /// Remembers the four fine values, and only offers to reopen the
    /// windows if the custom tier is the one in force.
    ///
    /// Setting them while another tier is checked changes nothing
    /// about the image: a reopen in that case would be for nothing.
    /// </summary>
    private void SaveCustomQuality()
    {
        if (_loading)
        {
            return;
        }

        var custom = new CustomQuality
        {
            MaximumDisplayHeight = CustomHeight,
            MaxFps = CustomFps,
            BitsPerPixel = CustomBitsPerPixel,
            VideoCodec = CustomCodec,
            LayoutHeight = CustomLayoutHeight,
        }.Sanitized();

        if (Quality == StreamQuality.Custom)
        {
            _ = ApplyStartupSettingAsync(() => _settings.SetCustomQualityAsync(custom));
            return;
        }

        _ = SaveAsync(settings => settings.CustomQuality = custom);
    }

    partial void OnAudioEnabledChanged(bool value)
    {
        if (_loading)
        {
            return;
        }

        // On, a windowless relay carries the sound at once; off, only a
        // window carrying it keeps it until reopened (D216).
        _ = ApplyStartupSettingAsync(
            async () =>
            {
                await _settings.SetAudioEnabledAsync(value).ConfigureAwait(true);
                await _launcher.ApplySoundToPcAsync(value).ConfigureAwait(true);
            },
            keepsOld: s => !value && s.CarriesAudio);
    }

    /// <summary>
    /// Applied like the quality: the display's resolution is fixed when a
    /// session opens, so the open windows wait for a reopen.
    /// </summary>
    partial void OnFreeWindowShapeChanged(bool value)
    {
        if (_loading)
        {
            return;
        }

        _launcher.FreeWindowShape = value;
        _ = SaveAsync(s => s.FreeWindowShape = value);
    }

    partial void OnSharpImageChanged(bool value)
    {
        if (_loading)
        {
            return;
        }

        _ = ApplyStartupSettingAsync(() => _settings.SetSharpImageAsync(value));
    }

    /// <summary>
    /// Saves a setting read when a session opens.
    ///
    /// The windows used to reopen at once so the change could be seen,
    /// but a reopen restarts the game on the phone and logs every
    /// account out (D216). What lives outside the game windows now
    /// applies at once: the sound relay and the screen-off session. What
    /// lives in them (quality, custom quality, distance, sharper image,
    /// simulated keyboard and mouse, and the sound switched off for the
    /// window carrying it) waits for "Reopen now"; <paramref name="keepsOld" />
    /// names the open windows that still run with the old value, all of
    /// them by default. A window opened meanwhile reads the new setting.
    ///
    /// The setting is saved first, always: a change made while the
    /// windows were reopening used to be dropped without a word. That
    /// reopen then runs again once, see <see cref="CoalescedRun" />.
    /// </summary>
    private async Task ApplyStartupSettingAsync(
        Func<Task> write,
        Func<Core.Scrcpy.ScrcpySession, bool>? keepsOld = null)
    {
        // Fire and forget from the setter, like the title's: a write that
        // threw left the switch on a value never saved, and said nothing.
        try
        {
            await write().ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Instances.ShowBanner(exception.Message);
            return;
        }

        if (_pendingReopen.SettingChanged(OpenSessions().Where(keepsOld ?? (_ => true)), _reopen.IsRunning))
        {
            await ReopenNowAsync().ConfigureAwait(true);
            return;
        }

        ReopenPending = _pendingReopen.IsPending;
    }

    /// <summary>
    /// The reopen a startup setting used to run by itself: same
    /// coalescing, same pause and sound handling in the launcher.
    /// </summary>
    [RelayCommand]
    private async Task ReopenNowAsync()
    {
        _pendingReopen.Reopening();
        ReopenPending = false;
        IsReopening = true;

        try
        {
            await _reopen.RunAsync(async () =>
            {
                var report = await _launcher.ReopenAsync().ConfigureAwait(true);

                if (report.Problems.Count > 0)
                {
                    _dialogs.ShowWarning(string.Join(Environment.NewLine, report.Problems));
                }
            }).ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Instances.ShowBanner(exception.Message);
        }
        finally
        {
            // A change during the reopen returns at once, while the reopen
            // goes on: the line saying so stays until the last pass ends.
            IsReopening = _reopen.IsRunning;
        }
    }

    /// <summary>The open game windows, tool windows aside.</summary>
    private IEnumerable<Core.Scrcpy.ScrcpySession> OpenSessions() =>
        _launcher.ActiveSessions.Where(s => s.IsAlive && !s.Target.IsTransient);

    private readonly PendingReopen _pendingReopen = new();

    private readonly CoalescedRun _reopen = new();


}
