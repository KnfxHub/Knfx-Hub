using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using PkmHub.App.Services;
using PkmHub.Core.Accounts;
using PkmHub.Core.Adb;
using PkmHub.Core.Android;
using PkmHub.Core.Devices;
using PkmHub.Core.Localization;
using PkmHub.Core.Sessions;
using PkmHub.Core.Settings;
using PkmHub.Core.Storage;

namespace PkmHub.App.ViewModels;

/// <summary>
/// List of phones and their instances, shared by the startup window and
/// by the Devices tab of the configurator. It updates on its own:
/// plugging in a phone is enough to make it appear.
/// </summary>
public sealed partial class InstanceListViewModel : ObservableObject
{
    private readonly GameLauncher _launcher;
    private readonly SettingsService _settings;
    private readonly IDialogService _dialogs;
    private readonly IAppPaths _paths;

    public InstanceListViewModel(
        GameLauncher launcher,
        SettingsService settings,
        IDialogService dialogs,
        IAppIconProvider icons,
        IAppPaths paths)
    {
        _launcher = launcher;
        _settings = settings;
        _dialogs = dialogs;
        _icons = icons;
        _paths = paths;

        // Closing a game window has to show at once. Waiting for the sweep
        // left the list announcing, for up to three seconds, a window that
        // no longer existed.
        _launcher.SessionChanged += OnSessionChanged;
        _launcher.DeviceBusyChanged += OnDeviceBusyChanged;
        _launcher.LaunchingChanged += OnLaunchingChanged;
        _launcher.LitPanelsChanged += OnLitPanelsChanged;
    }

    private void OnLitPanelsChanged(object? sender, EventArgs args)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;

        if (dispatcher is null)
        {
            return;
        }

        _ = dispatcher.BeginInvoke(() =>
        {
            foreach (var view in _devices.Values)
            {
                RefreshScreen(view);
            }

            OnPropertyChanged(nameof(AllScreensDark));
        });
    }

    /// <summary>What the line under a phone says about its screen.</summary>
    private void RefreshScreen(DeviceGroupViewModel view)
    {
        // What the tablet itself reports wins: locked by its button or a
        // double tap, the bulb shows it dark and offers to light it.
        if (_launcher.IsKnownDark(view.DeviceId) is { } dark)
        {
            view.IsPanelLit = !dark;
            view.IsScreenHeld = dark;
        }
        else
        {
            view.IsPanelLit = _launcher.LitPanels.Contains(view.Serial);
            view.IsScreenHeld = _launcher.HoldsScreenOff(view.DeviceId) || _launcher.IsSleptIdle(view.DeviceId);
        }
        view.IsPlaying = _launcher.IsPlaying(view.DeviceId);
        view.IsScreenSwitching = _launcher.IsSwitchingPanel(view.DeviceId);
    }

    /// <summary>Sessions already seen running: a window opening is told apart from one updating.</summary>
    private readonly HashSet<string> _seenRunning = new(StringComparer.Ordinal);

    private void OnSessionChanged(object? sender, Core.Scrcpy.ScrcpySession session)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;

        if (dispatcher is null)
        {
            return;
        }

        // A game window just opened: with the automatic switch-off ticked,
        // its tablet's screen is checked a moment later.
        if (session.State == Core.Scrcpy.ScrcpySessionState.Running && !session.Target.IsTransient)
        {
            lock (_seenRunning)
            {
                if (_seenRunning.Add(session.Id))
                {
                    _ = _launcher.DarkenAfterOpeningAsync(session.Target.DeviceId);
                }
            }
        }
        else if (!session.IsAlive)
        {
            lock (_seenRunning)
            {
                _seenRunning.Remove(session.Id);
            }
        }

        _ = dispatcher.BeginInvoke(RefreshRunningState);
    }

    /// <summary>
    /// All the instances of reachable devices, in the intended order.
    ///
    /// A single list, with no distinction by device: the phone's name
    /// appears only where it changes.
    /// </summary>
    public ObservableCollection<InstanceRowViewModel> Rows { get; } = [];

    /// <summary>
    /// Known devices with no row in the list: offline, or reachable but
    /// without the game. Without this reminder, plugging in a phone where
    /// the game is missing would produce nothing at all on screen.
    /// </summary>
    public ObservableCollection<DeviceGroupViewModel> InactiveDevices { get; } = [];

    /// <summary>
    /// Devices seen, by identifier. Each one is shared by its rows.
    /// </summary>
    private readonly Dictionary<string, DeviceGroupViewModel> _devices = new(StringComparer.Ordinal);

    /// <summary>
    /// Last discovery of instances, reused between two sweeps.
    /// </summary>
    private IReadOnlyList<Core.Accounts.AppInstance>? _instances;

    /// <summary>
    /// Counts the invalidations of <see cref="_instances" />. A sweep that
    /// started before one read the settings as they were, and must not put
    /// its answer back in the cache when it ends.
    /// </summary>
    private int _invalidations;

    /// <summary>The invalidation count when the sweep in progress began.</summary>
    private int _sweepStartedAt;

    /// <summary>
    /// Drops the accounts found, so that the next sweep asks the phones
    /// again: something was just changed that they alone can confirm.
    /// </summary>
    internal void InvalidateInstances()
    {
        _instances = null;
        _invalidations++;
    }

    /// <summary>
    /// Fingerprint of devices seen, to know when to rediscover.
    /// </summary>
    private string? _signature;

    private DateTimeOffset _discoveredAt;

    [ObservableProperty]
    private bool _isBusy;

    /// <summary>
    /// What the banner shows, one finding per line, or <c>null</c> to
    /// hide it.
    ///
    /// **Written by <see cref="ShowBanner(IEnumerable{BannerLine})" />
    /// and by nothing else.** There used to be three properties here:
    /// this one decided whether the banner appeared, a second gave the
    /// text, a third the colour, and they were written by different
    /// paths. A launch failure wrote only this one, so the banner
    /// opened on the health notice left by the previous sweep and the
    /// failure's own text was reachable by no path at all.
    ///
    /// **One finding per line, not the worst one followed by a
    /// bubble.** A phone once carried three at once: lock, clutter,
    /// and an unready battery. Only one showed, and fixing the first
    /// was needed just to learn that a second existed. That is exactly
    /// the flaw D120 refused by keeping the text visible rather than
    /// hidden on hover. Each line stays truncated to one line, and
    /// hovering gives the full text.
    /// </summary>
    [ObservableProperty]
    private string? _problem;

    /// <summary>
    /// True when one of the lines <em>shown</em> will cut the session
    /// short, as opposed to a mere annoyance. Only the icon's colour
    /// depends on it: the text itself stays the same.
    ///
    /// It used to come from the worst finding of the whole
    /// application, those shown under a device's name included, so a
    /// banner talking about something else went red.
    /// </summary>
    [ObservableProperty]
    private bool _problemIsSerious;

    /// <summary>
    /// Posts what the banner says, text and colour together, so the
    /// two can no longer disagree. The rule is in
    /// <see cref="ErrorBanner" />, where the tests reach it.
    /// </summary>
    private void ShowBanner(IEnumerable<BannerLine> lines)
    {
        var banner = ErrorBanner.Of(lines);

        Problem = banner.Text;
        ProblemIsSerious = banner.IsSerious;
    }

    /// <summary>
    /// What the last action had to say, and when.
    ///
    /// **It has to outlive a sweep.** The banner was rewritten whole
    /// every two to six seconds from the health findings alone, so a
    /// launch failure was wiped before it could be read: the message
    /// appeared and vanished between two glances. It is kept here
    /// instead, and joins the findings for as long as it is true.
    /// </summary>
    private TimedNotice _action;

    /// <summary>
    /// What an action's notice is granted. The same as the launcher's
    /// two notices, and for the same reason: long enough to be read
    /// after the window it talks about has gone, short enough not to
    /// survive into the next attempt.
    /// </summary>
    private static readonly TimeSpan ActionNoticeLife = TimeSpan.FromSeconds(12);

    /// <summary>What a mere "done" or "running" notice is granted: it only confirms.</summary>
    private static readonly TimeSpan InfoNoticeLife = TimeSpan.FromSeconds(5);

    /// <summary>How long the notice shown now lives.</summary>
    private TimeSpan _actionLife = ActionNoticeLife;

    /// <summary>True when the notice shown now only informs: no log link with it.</summary>
    private bool _actionIsInfo;

    /// <summary>
    /// The findings of the last sweep, kept so that an action's notice
    /// can be added to them without re-running the sweep.
    /// </summary>
    private IReadOnlyList<BannerLine> _health = [];

    /// <summary>
    /// Reports what an action just did, or clears that report when it
    /// succeeded.
    ///
    /// **Clearing it leaves the findings alone.** A successful Stop
    /// used to blank the whole banner, and with it a health notice
    /// that was still true; it came back at the next sweep, up to six
    /// seconds later, and not at all while the panel was hidden.
    /// </summary>
    internal void ShowBanner(string? text) => Notify(text, ActionNoticeLife, info: false);

    /// <summary>
    /// A notice that only informs, "done" or "running": it leaves after a
    /// few seconds and offers no logs.
    /// </summary>
    internal void ShowInfo(string? text, double seconds = 0) =>
        Notify(text, seconds > 0 ? TimeSpan.FromSeconds(seconds) : InfoNoticeLife, info: true);

    private void Notify(string? text, TimeSpan life, bool info)
    {
        _action = string.IsNullOrWhiteSpace(text)
            ? default
            : TimedNotice.Raised(text, DateTimeOffset.UtcNow);
        _actionLife = life;
        _actionIsInfo = info;

        Render();

        if (!string.IsNullOrWhiteSpace(text))
        {
            _ = ClearWhenDueAsync(_action, life);
        }
    }

    /// <summary>Takes the notice down when its time is up, without waiting for a sweep.</summary>
    private async Task ClearWhenDueAsync(TimedNotice notice, TimeSpan life)
    {
        await Task.Delay(life + TimeSpan.FromMilliseconds(100)).ConfigureAwait(true);

        if (Equals(_action, notice))
        {
            Render();
        }
    }

    /// <summary>
    /// Posts the findings and the action's notice together, the notice
    /// last: it describes what has just happened, and that is what one
    /// is looking for when one looks.
    /// </summary>
    private void Render()
    {
        var said = _action.LineAt(DateTimeOffset.UtcNow, _actionLife);

        ActionFailed = said is not null && !_actionIsInfo;
        ShowBanner(said is { } line ? [.. _health, line] : _health);
    }

    /// <summary>
    /// True while the banner carries the notice of an action that
    /// failed. The banner then offers the logs: a player who sent a
    /// screenshot of "the display did not open in time" had no way to
    /// find the scrcpy output that says why.
    /// </summary>
    [ObservableProperty]
    private bool _actionFailed;

    [RelayCommand]
    private void OpenLogs() => _dialogs.OpenFolder(_paths.LogsDirectory);

    /// <summary>
    /// True during a drag and drop. The periodic sweep then holds off
    /// rebuilding the list, otherwise a card would disappear under the
    /// cursor.
    ///
    /// **Observable, and it has to be.** The rows' drop hints are laid
    /// out from this flag so they cost nothing the rest of the time,
    /// and a plain auto-property is read once by a binding and never
    /// again: the hints would have been reserved at startup, when the
    /// answer is no, and never appear.
    /// </summary>
    [ObservableProperty]
    private bool _isReordering;

    /// <summary>
    /// Pace of the device sweep, based on the chosen quality.
    /// </summary>
    public TimeSpan PollInterval => _launcher.Quality.DevicePoll;

    /// <summary>True as long as no phone is reachable.</summary>
    public bool HasNoConnectedDevice => !_devices.Values.Any(d => d.IsConnected);

    /// <summary>
    /// False as long as no sweep has taken place yet.
    ///
    /// An empty list before the first sweep looks, in every way, like an
    /// empty list afterward: in both cases nothing is there. Only the
    /// difference between "I have not looked" and "I looked, there is
    /// nothing" allows writing it on screen, and it is read nowhere else.
    /// </summary>
    private bool _scanned;

    /// <summary>
    /// The state of each device seen, for the connection verdict. Devices
    /// only remembered show up there as offline, which is fair: a phone
    /// that has been known and does not answer is not a detected phone.
    /// </summary>
    public IReadOnlyList<AdbDeviceState> DeviceStates => [.. _devices.Values.Select(d => d.State)];

    /// <summary>True if at least one phone answers.</summary>
    public bool HasConnectedDevice => !HasNoConnectedDevice;

    /// <summary>True if there is more than one instance to reorder.</summary>
    public bool CanReorder => Rows.Count > 1;

    /// <summary>True if there is at least one instance to show.</summary>
    public bool HasRows => Rows.Count > 0;

    /// <summary>
    /// True if there is at least one device with no instance to report.
    /// </summary>
    public bool HasInactiveDevices => InactiveDevices.Count > 0;

    /// <summary>
    /// True when the "no device found" card is warranted.
    ///
    /// It used to show as soon as no device answered, including when a
    /// phone was named right above, in orange, with the note "to be
    /// authorised on the phone". The screen then contradicted itself in
    /// the same column. A device seen, even silent, is worth more than
    /// the word "none": the row that names it already says what is
    /// missing.
    /// </summary>
    public bool ShowsNoDeviceCard => _scanned && HasNoConnectedDevice && !HasInactiveDevices;

    /// <summary>
    /// What the empty list advises: the general steps, or those of the
    /// brand Windows recognises on the cable, whose menus differ.
    /// </summary>
    [ObservableProperty]
    private string _noDeviceHelp = Strings.Get("NoDeviceHelp");


    /// <summary>
    /// True as long as the first sweep has produced nothing yet.
    ///
    /// **The list does not stay empty without saying so.** On first
    /// launch, the application tries to reach every remembered phone at
    /// its last address, and a phone that is off makes the system wait
    /// several seconds. During that time, the screen had neither a
    /// device nor the "no device found" card, which is carefully not
    /// shown before knowing: nothing at all, then, and nothing said
    /// that it was working.
    /// </summary>
    public bool ShowsSearching => !_scanned;

    /// <summary>Number of instances checked for launch.</summary>
    public int EnabledCount => Rows.Count(i => i.IsEnabled);

    // Launch profiles

    /// <summary>The saved profiles, as they appear in the panel.</summary>
    public ObservableCollection<LaunchProfileRowViewModel> Profiles { get; } = [];

    /// <summary>True if there is at least one profile to show.</summary>
    public bool HasProfiles => Profiles.Count > 0;

    /// <summary>The "at startup" list: open nothing, reopen what was open, or one team.</summary>
    public ObservableCollection<TextChoice> StartupChoices { get; } = [];

    /// <summary>True when "Open nothing" is the startup choice.</summary>
    private bool _openNothing;

    /// <summary>True while the startup list is rebuilt.</summary>
    private bool _rebuildingStartupChoices;

    /// <summary>
    /// The row of the list that applies: a team, reopening what was open
    /// (empty value), or <see cref="LaunchProfiles.OpenNothingChoice" />.
    ///
    /// Emptying the list makes it push back a null: that is not a choice,
    /// and saving it would have forgotten the team on every sweep.
    ///
    /// Bound by item, not by value. Each sweep empties the list, which
    /// drops the selection, and a bound value that stays the same was
    /// never matched again: the list showed nothing chosen, and closed
    /// itself every three seconds while open.
    /// </summary>
    public TextChoice? StartupChoice
    {
        get
        {
            var value = _openNothing ? LaunchProfiles.OpenNothingChoice : ActiveProfileName;
            return StartupChoices.FirstOrDefault(c => c.Value == value);
        }
        set
        {
            if (_rebuildingStartupChoices || value is null)
            {
                return;
            }

            _ = ChooseStartupProfileAsync(value.Value);
        }
    }

    /// <summary>
    /// Name of the profile kept for startup, empty if there is none.
    ///
    /// Taken from the stored profile and not from the setting's own
    /// spelling: this is how the button says exactly what the list
    /// shows in its accent, without a difference in case or spaces
    /// being able to make them diverge.
    ///
    /// It is set twice on purpose. Once at the top of the sweep, from
    /// the settings alone, so the button is right before the phones
    /// have answered; once again when the rows are rebuilt, which
    /// costs nothing since both resolve to the same stored name.
    /// </summary>
    public string ActiveProfileName { get; private set; } = string.Empty;

    /// <summary>True when a profile is kept for startup.</summary>
    public bool HasActiveProfile => ActiveProfileName.Length > 0;

    /// <summary>
    /// What the button carries: the profile's name, or the generic
    /// word.
    /// </summary>
    public string ProfilesButtonText => LaunchProfiles.ButtonLabel(ActiveProfileName);

    /// <summary>
    /// The button's tooltip. It names the profile in full when there is
    /// one, since the button itself truncates long names.
    /// </summary>
    public string ProfilesTooltip => HasActiveProfile
        ? Strings.Format("ProfilesActiveTip", ActiveProfileName)
        : Strings.Get("ProfilesTip");

    /// <summary>
    /// Puts the kept profile's name on the button, without touching the
    /// rows.
    ///
    /// The rows cannot be built this early: their summaries quote the
    /// account names, which are only known once the phones have
    /// answered. The button's name owes nothing to any of that, and
    /// the settings are a local file the service already holds in
    /// memory, so it is available at once.
    /// </summary>
    private async Task SyncActiveProfileAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settings.GetAsync(cancellationToken).ConfigureAwait(true);
        var name = LaunchProfiles.ActiveName(
            settings.LaunchProfiles,
            settings.DefaultLaunchProfile);

        if (string.Equals(name, ActiveProfileName, StringComparison.Ordinal)
            && _openNothing == settings.OpenNothingAtStartup)
        {
            return;
        }

        _openNothing = settings.OpenNothingAtStartup;
        ActiveProfileName = name;

        OnPropertyChanged(nameof(ActiveProfileName));
        OnPropertyChanged(nameof(HasActiveProfile));
        OnPropertyChanged(nameof(ProfilesButtonText));
        OnPropertyChanged(nameof(ProfilesTooltip));
        OnPropertyChanged(nameof(StartupChoice));
    }

    /// <summary>
    /// Refreshes the saved profiles.
    ///
    /// Nothing is selected here: each row carries its own actions, and
    /// it is the button that opens, not the act of picking the row. The
    /// list can therefore rebuild itself on every sweep without
    /// triggering anything, which was not the case when selecting used
    /// to mean opening.
    /// </summary>
    private async Task SyncProfilesAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settings.GetAsync(cancellationToken).ConfigureAwait(true);

        Profiles.Clear();

        foreach (var profile in settings.LaunchProfiles)
        {
            Profiles.Add(new LaunchProfileRowViewModel(
                profile.Name,
                LaunchProfiles.Describe(profile, settings.Instances)));
        }

        _rebuildingStartupChoices = true;

        try
        {
            StartupChoices.Clear();

            foreach (var (label, name) in LaunchProfiles.StartupChoices(settings.LaunchProfiles))
            {
                StartupChoices.Add(new TextChoice(label, name));
            }
        }
        finally
        {
            _rebuildingStartupChoices = false;
        }

        _openNothing = settings.OpenNothingAtStartup;
        ActiveProfileName = LaunchProfiles.ActiveName(settings.LaunchProfiles, settings.DefaultLaunchProfile);

        OnPropertyChanged(nameof(HasProfiles));
        OnPropertyChanged(nameof(ActiveProfileName));
        OnPropertyChanged(nameof(HasActiveProfile));
        OnPropertyChanged(nameof(ProfilesButtonText));
        OnPropertyChanged(nameof(ProfilesTooltip));
        OnPropertyChanged(nameof(StartupChoice));
    }

    /// <summary>
    /// Opens a profile: whatever is not part of it closes, whatever it
    /// is missing opens.
    /// </summary>
    [RelayCommand]
    private async Task OpenProfileAsync(LaunchProfileRowViewModel? profile)
    {
        if (profile is null)
        {
            return;
        }

        // Closing game windows is not done without saying so: you could
        // be in the middle of a game, and a click is not consent.
        if (_launcher.ActiveSessions.Count > 0
            && !_dialogs.Confirm(
                Strings.Format("OpenProfileQuestion", profile.Name)
                + "\n\n" + Strings.Get("ProfileClosesOthers"),
                Strings.Get("OpenProfileTitle")))
        {
            return;
        }

        IsBusy = true;

        try
        {
            // Close first, apply after: closing starts by recording the
            // geometry of the open windows, and would therefore overwrite
            // the positions the profile has just set.
            await _launcher.CloseAllAsync().ConfigureAwait(true);
            await _settings.ApplyLaunchProfileAsync(profile.Name).ConfigureAwait(true);

            // The profile rewrote each account's tab and windows: the cached
            // accounts would push the old state back on the rows.
            InvalidateInstances();

            var report = await _launcher.LaunchEnabledAsync().ConfigureAwait(true);

            if (report.Problems.Count > 0)
            {
                _dialogs.ShowWarning(string.Join(Environment.NewLine, report.Problems));
            }
        }
        finally
        {
            IsBusy = false;
        }

        await RefreshAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// Remembers the open accounts, their positions and the settings,
    /// under a name. The window says what the profile keeps and what
    /// opening it will do, and a name already taken is replaced only once
    /// confirmed.
    /// </summary>
    [RelayCommand]
    private async Task CreateProfileAsync()
    {
        var title = Strings.Get("CreateProfile");

        if (await SnapshotForProfileAsync(title).ConfigureAwait(true) is not var (open, settings))
        {
            return;
        }

        if (_dialogs.PromptText(
                Strings.Get("ProfileNameQuestion"),
                null,
                title,
                ProfileDetails(open, settings),
                Strings.Get("Create")) is not { } typed)
        {
            return;
        }

        if (LaunchProfiles.Find(settings.LaunchProfiles, typed) is { } taken
            && !_dialogs.Confirm(Strings.Format("ProfileExistsQuestion", taken.Name), title))
        {
            return;
        }

        if (!await _settings.SaveLaunchProfileAsync(typed, open).ConfigureAwait(true))
        {
            _dialogs.ShowWarning(Strings.Get("ProfileNeedsName"), title);
            return;
        }

        await SyncProfilesAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// Replaces what a profile remembers with the accounts open now, their
    /// positions and the settings, once the player has read what changes.
    /// Its name, its place in the list and its startup choice stay.
    /// </summary>
    [RelayCommand]
    private async Task UpdateProfileAsync(LaunchProfileRowViewModel? profile)
    {
        var title = Strings.Get("UpdateProfileTitle");

        if (profile is null
            || await SnapshotForProfileAsync(title).ConfigureAwait(true) is not var (open, settings)
            || !_dialogs.Confirm(
                Strings.Format("UpdateProfileQuestion", profile.Name)
                + "\n\n" + ProfileDetails(open, settings)
                + "\n\n" + Strings.Get("UpdateProfileReplaces"),
                title))
        {
            return;
        }

        _ = await _settings.SaveLaunchProfileAsync(profile.Name, open).ConfigureAwait(true);

        await SyncProfilesAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// The accounts a profile would remember now, with the settings it would
    /// keep, or null once the player has been told there is nothing to keep.
    /// </summary>
    private async Task<(List<string> Open, AppSettingsDocument Settings)?> SnapshotForProfileAsync(string title)
    {
        // The geometry is recorded before the snapshot; otherwise the
        // profile would remember the positions from opening and not
        // those of the moment: moving a window and then creating would
        // have remembered nothing.
        await _launcher.CaptureGeometriesAsync().ConfigureAwait(true);

        var settings = await _settings.GetAsync().ConfigureAwait(true);

        var open = _launcher.ActiveSessions
            .Select(s => s.Target.Key)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        // Failing an open window, the startup set is authoritative: it
        // is the one that will reopen, and so it is the one that gets
        // saved.
        if (open.Count == 0)
        {
            open = [.. settings.Instances.Where(i => i.IsEnabled).Select(i => i.Key)];
        }

        if (open.Count == 0)
        {
            _dialogs.ShowWarning(Strings.Get("NothingToRemember"), title);
            return null;
        }

        return (open, settings);
    }

    /// <summary>What a profile will keep, then what opening it will do.</summary>
    private static string ProfileDetails(List<string> open, AppSettingsDocument settings) =>
        LaunchProfiles.Announce(
            open.Count,
            settings.Quality,
            settings.GameZoom,
            settings.Instances.Count(i => i.IsTabbed && open.Contains(i.Key, StringComparer.Ordinal)),
            settings.AudioEnabled)
        + "\n\n" + Strings.Get("ProfileOpenExplained");

    /// <summary>
    /// Keeps a team for startup, or none with the empty name, or opens
    /// nothing with <see cref="LaunchProfiles.OpenNothingChoice" />.
    /// </summary>
    private async Task ChooseStartupProfileAsync(string name)
    {
        // Fire and forget from the setter: a write that threw said nothing.
        try
        {
            await (name == LaunchProfiles.OpenNothingChoice
                ? _settings.SetOpenNothingAtStartupAsync()
                : _settings.SetDefaultLaunchProfileAsync(name.Length == 0 ? null : name))
                .ConfigureAwait(true);

            await SyncProfilesAsync().ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            ShowBanner(exception.Message);
        }
    }

    /// <summary>Deletes a profile, after confirmation.</summary>
    [RelayCommand]
    private async Task DeleteProfileAsync(LaunchProfileRowViewModel? profile)
    {
        if (profile is null
            || !_dialogs.Confirm(
                Strings.Format("DeleteProfileQuestion", profile.Name)
                + "\n\n" + Strings.Get("OnlyTheRowGoes"),
                Strings.Get("DeleteProfileTitle")))
        {
            return;
        }

        await _settings.DeleteLaunchProfileAsync(profile.Name).ConfigureAwait(true);

        await SyncProfilesAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// True if this serial number is that of this instance's device.
    /// </summary>
    private static bool Carries(DeviceDiscoveryResult discovery, string serial, string deviceId) =>
        discovery.Devices.Any(d =>
            string.Equals(d.Id, deviceId, StringComparison.Ordinal)
            && string.Equals(d.Serial, serial, StringComparison.Ordinal));

    /// <summary>Sweeps the phones and rebuilds the list.</summary>
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy || IsReordering)
        {
            // Nothing changed since the sweep in progress began: it will
            // do. This is the periodic tick's case, first sweep included.
            if (_invalidations == _sweepStartedAt)
            {
                return;
            }

            // Something was changed during a sweep, which read the settings
            // before it. Returning here left the change unseen until the
            // next periodic pass, the removed application still listed and
            // its bin looking dead. The sweep is let finish, then redone.
            while (IsBusy || IsReordering)
            {
                await Task.Delay(100, cancellationToken).ConfigureAwait(true);
            }
        }

        IsBusy = true;
        _sweepStartedAt = _invalidations;

        try
        {
            // Before the phones are asked anything. The button's name
            // comes from the settings file, which owes nothing to
            // discovery, and reading it here is what keeps the button
            // from spending the sweep saying no profile is kept.
            await SyncActiveProfileAsync(cancellationToken).ConfigureAwait(true);

            var discovery = await _launcher.RefreshDevicesAsync(cancellationToken).ConfigureAwait(true);

            foreach (var device in discovery.Devices)
            {
                if (!_devices.TryGetValue(device.Id, out var view))
                {
                    view = new DeviceGroupViewModel(device.Id, device.DisplayName);
                    _devices[device.Id] = view;
                }

                view.Update(device);
            }

            foreach (var gone in _devices.Keys
                .Where(id => !discovery.Devices.Any(d => string.Equals(d.Id, id, StringComparison.Ordinal)))
                .ToList())
            {
                _devices.Remove(gone);
            }

            // Listing devices is cheap; rediscovering instances is not,
            // each profile of each device asking the phone two commands.
            // So it is only redone if the set of devices has changed, or
            // after a long while.
            var signature = string.Join(
                "|",
                discovery.Devices.Select(d => $"{d.Id}:{d.State}").Order(StringComparer.Ordinal));

            IReadOnlyList<Core.Accounts.AppInstance>? instancesShown = null;

            var looking = _instances is null
                || !string.Equals(signature, _signature, StringComparison.Ordinal)
                || DateTimeOffset.UtcNow - _discoveredAt >= _launcher.Quality.InstanceRediscovery;

            if (looking)
            {
                // The phones are shown before their accounts are looked for.
                // That search was measured at 2.9 seconds, it is the longest
                // thing the sweep does, and none of it says which phones are
                // there: they are known already.
                //
                // The list handed over is the one we hold, null included. Null
                // means the search has not answered, and a pass that does not
                // know writes no verdict: the phones appear, and whatever was
                // last established about them stays. It used to be `?? []`, and
                // an empty list is an answer, so every phone was stamped "game
                // not installed" for those 2.9 seconds, every time one of ten
                // ordinary gestures invalidated the cache.
                ShowList(discovery, _instances);

                var asked = _invalidations;
                var found = await _launcher.RefreshInstancesAsync(cancellationToken).ConfigureAwait(true);

                // Invalidated while the phones answered: the answer is
                // shown, it is the best there is, but not kept. The next
                // sweep asks again, with the settings as they are now.
                if (asked == _invalidations)
                {
                    _instances = found;
                    _signature = signature;
                    _discoveredAt = DateTimeOffset.UtcNow;
                }

                instancesShown = found;
            }

            // The looking branch above has just filled it; when it did not run,
            // `looking` was false, which is only possible with a list in hand.
            var instances = instancesShown ?? _instances;

            ShowList(discovery, instances);

            // Session summaries quote the account names: they are redone
            // here, after the list has been rebuilt.
            await SyncProfilesAsync(cancellationToken).ConfigureAwait(true);

            RequestIcons();

            // What discovery found is on screen now. The readings kept from the
            // previous sweep are applied straight away, so a phone that already
            // had a gauge does not lose it while the new one is fetched.
            ApplyHealth(discovery, instances);

            // Then the slow pass, off the critical path. It asks each phone six
            // questions in turn, measured at 2.2 seconds for two devices, and
            // it used to run before any of the above: the list waited on it for
            // nothing, since none of its answers say which phones are there.
            // Awaiting here hands the dispatcher back, so the list is painted
            // before the questions are asked.
            await _launcher.RefreshHealthAsync(discovery, cancellationToken).ConfigureAwait(true);

            ApplyHealth(discovery, instances);
        }
        catch (AdbException exception)
        {
            ShowBanner(exception.UserMessage);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Puts on screen what is known of the phones and of their accounts.
    ///
    /// Called twice on a sweep that has to look for accounts: once with the
    /// phones alone, so that they appear without waiting on a search measured
    /// at 2.9 seconds, and once with what that search found.
    /// </summary>
    private void ShowList(
        DeviceDiscoveryResult discovery,
        IReadOnlyList<Core.Accounts.AppInstance>? instances)
    {
        ApplyPresence(discovery.Devices, instances);

        // The rows are left exactly as the last authoritative pass built
        // them. Rebuilding them from a stale list would be worse than not
        // touching them: `InstanceRowViewModel.Update` writes the quality,
        // the distance and the name back from the instance, so a pass run
        // on an old list would revert the setting the user has just
        // changed, for the 2.9 seconds the search takes.
        if (instances is not null)
        {
            // Only the instances of reachable phones have a row. The other
            // devices do not disappear for all that: they are recalled
            // separately, with the reason.
            var connected = discovery.Devices
                .Where(d => d.IsConnected)
                .ToDictionary(d => d.Id, StringComparer.Ordinal);

            SyncRows([.. instances.Where(i => connected.ContainsKey(i.DeviceId))]);
            RefreshDeviceHeaders();
        }

        RefreshBusyState();
        SyncInactiveDevices(discovery.Devices);

        _scanned = true;

        OnPropertyChanged(nameof(CanReorder));
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(HasInactiveDevices));
        OnPropertyChanged(nameof(HasNoConnectedDevice));
        OnPropertyChanged(nameof(ShowsNoDeviceCard));
        OnPropertyChanged(nameof(ShowsSearching));
        OnPropertyChanged(nameof(HasConnectedDevice));
        OnPropertyChanged(nameof(EnabledCount));
    }

    /// <summary>
    /// Records what this pass established about each phone, and nothing
    /// more.
    ///
    /// The verdict is rendered by <see cref="Core.Accounts.GamePresenceReading" />
    /// in the core, where it is put to the test. A null list means the search
    /// has not answered, and nothing is read into a silence nobody asked for.
    /// </summary>
    private void ApplyPresence(
        IReadOnlyList<Core.Devices.AndroidDevice> devices,
        IReadOnlyList<Core.Accounts.AppInstance>? instances)
    {
        var known = _devices.ToDictionary(
            entry => entry.Key,
            entry => entry.Value.Presence,
            StringComparer.Ordinal);

        foreach (var (id, presence) in
            Core.Accounts.GamePresenceReading.After(known, devices, instances, _launcher.DevicesNotFullyRead))
        {
            if (_devices.TryGetValue(id, out var view))
            {
                view.SetPresence(presence);
            }
        }
    }

    /// <summary>
    /// Puts the health readings on screen: the banner, the bubble behind it,
    /// and the gauge and findings under each phone.
    ///
    /// Called twice per sweep, once with whatever the previous pass left and
    /// once with the fresh readings. The questions put to the phones take
    /// seconds, and none of their answers say which phones are there, so the
    /// list is shown first and this fills it in.
    /// </summary>
    private void ApplyHealth(
        DeviceDiscoveryResult discovery,
        IReadOnlyList<Core.Accounts.AppInstance>? instances)
    {
        // The incidents from device discovery and those from the
        // instance sweep share the same banner: an unreadable profile is
        // just as worth knowing as an unreachable device.
        var warnings = discovery.Warnings.Concat(_launcher.InstanceWarnings);

        // Each line carries its own severity, and the banner's colour
        // is the worst of the lines it actually shows. A discovery
        // warning is worth knowing without ending anything.
        List<BannerLine> lines = [.. warnings.Select(BannerLine.Of)];

        // Each device's summary shows under its name, in addition to
        // this banner. Except for a device with no row in the list: it
        // has no header to lodge its finding under, and losing it would
        // be worse than putting it in the wrong place. That one is
        // named, since nothing around it names it.
        lines.AddRange(_launcher.HealthByDevice
            .Where(pair => !(instances ?? []).Any(i => Carries(discovery, pair.Key, i.DeviceId)))
            .Select(pair => new BannerLine(
                pair.Value.Device is { Length: > 0 } named
                    ? Strings.Format("NamedFinding", named, pair.Value.Text)
                    : pair.Value.Text,
                pair.Value.Serious ? HealthSeverity.Serious : HealthSeverity.Warning)));

        // The recovery of a lost window is said in the same place, and
        // for the same reason: it explains what has just happened. It
        // announces no end of session, so it does not redden anything.
        if (_launcher.RecoveryNotice is { Length: > 0 } recovery)
        {
            lines.Add(new BannerLine(recovery, HealthSeverity.Notice));
        }

        lines.AddRange(_launcher.AwaitingNotices.Select(waiting => new BannerLine(waiting, HealthSeverity.Notice)));

        // Why a window went away is said there too: the window has
        // disappeared, and nothing else on screen can report it.
        if (_launcher.WindowGoneNotice is { Length: > 0 } left)
        {
            lines.Add(BannerLine.Of(left));
        }

        // The blur the phone adds to a copy of the game: nothing else on
        // screen says it does not come from PkmHub.
        // Not for an account the player asked to stop warning about.
        if (_launcher.ReducedRenderNotice is { Length: > 0 } reduced
            && Rows.FirstOrDefault(r => r.Key == _launcher.ReducedRenderKey) is not { QuietReducedRender: true })
        {
            lines.Add(BannerLine.Of(reduced));
        }

        _health = lines;
        Render();

        foreach (var device in discovery.Devices)
        {
            if (!_devices.TryGetValue(device.Id, out var view))
            {
                continue;
            }

            view.SetBattery(_launcher.Batteries.GetValueOrDefault(device.Serial));
            view.SetVitals(_launcher.Vitals.GetValueOrDefault(device.Serial));

            var found = _launcher.HealthByDevice.GetValueOrDefault(device.Serial);

            view.SetProblems(found?.Text, found?.Serious ?? false, found?.Helps ?? []);
            view.SetNeedsPairing(_launcher.NeedsPairing.Contains(device.Id));
            RefreshScreen(view);
        }

        // The bulbs follow a lock done on the tablets themselves.
        _ = _launcher.SweepScreensAsync();

    }

    private readonly IAppIconProvider _icons;

    /// <summary>
    /// Requests the icon for rows that do not have one yet.
    ///
    /// What is already known is set right away, without asking the phone
    /// anything: the sweep runs every three seconds and must not be
    /// lengthened by a single command. The rest goes off as a background
    /// task that nothing awaits, which only the provider's promise never
    /// to throw allows.
    /// </summary>
    private void RequestIcons()
    {
        foreach (var row in Rows)
        {
            if (row.IconPath is not null)
            {
                continue;
            }


            if (_icons.Find(row.DeviceId, row.Instance.PackageName) is { } known)
            {
                row.IconPath = known;

                continue;
            }

            if (_devices.TryGetValue(row.DeviceId, out var device) && device.Serial.Length > 0)
            {
                _ = FillIconAsync(row, device.Serial);
            }
        }
    }

    private async Task FillIconAsync(InstanceRowViewModel row, string serial)
    {
        var path = await _icons.GetAsync(
            new AppIconRequest(
                row.DeviceId,
                serial,
                row.Instance.UserId,
                row.Instance.PackageName)).ConfigureAwait(true);

        if (path is not null)
        {
            row.IconPath = path;
        }
    }

    private InstanceRowViewModel? _hinted;
    private bool _hintedAbove;

    /// <summary>Clears all the drop hints.</summary>
    public void ClearDropHints()
    {
        _hinted = null;

        foreach (var row in Rows)
        {
            row.IsDragging = false;
            row.DropAbove = false;
            row.DropBelow = false;
        }
    }

    /// <summary>Where the blue line stands, which is where a drop lands.</summary>
    public (InstanceRowViewModel Onto, bool Above)? DropHint =>
        _hinted is null ? null : (_hinted, _hintedAbove);

    /// <summary>
    /// Marks the spot where the drop would insert, above or below the
    /// row being hovered. Only one hint is visible at a time.
    ///
    /// Nothing is touched when the hint has not changed place: hovering
    /// triggers dozens of events per second, and resetting everything on
    /// each one made the line flicker.
    /// </summary>
    public void ShowDropHint(InstanceRowViewModel onto, bool above)
    {
        ArgumentNullException.ThrowIfNull(onto);

        if (ReferenceEquals(_hinted, onto) && _hintedAbove == above)
        {
            return;
        }

        ClearDropHints();

        _hinted = onto;
        _hintedAbove = above;

        onto.DropAbove = above;
        onto.DropBelow = !above;
    }

    /// <summary>
    /// Drops an instance just before or just after another one.
    /// </summary>
    public async Task ReorderAsync(InstanceRowViewModel dragged, InstanceRowViewModel onto, bool above)
    {
        ArgumentNullException.ThrowIfNull(dragged);
        ArgumentNullException.ThrowIfNull(onto);

        if (ReferenceEquals(dragged, onto))
        {
            return;
        }

        // The row moves on screen the instant it is dropped, by the same
        // rule as the settings (InstanceOrdering.MoveInstance). Everything
        // below can wait: the sweep holds the list for its whole pass,
        // phones' health included, measured at 2.2 seconds, and a row
        // that waited for it made every drop in a series feel stuck.
        var from = Rows.IndexOf(dragged);
        var to = Rows.IndexOf(onto);

        if (from >= 0 && to >= 0)
        {
            var destination = above ? to : to + 1;

            if (from < destination)
            {
                destination--;
            }

            if (destination != from)
            {
                Rows.Move(from, destination);
                RefreshDeviceHeaders();
            }
        }

        if (await _settings.MoveInstanceAsync(dragged.Key, onto.Key, above).ConfigureAwait(true))
        {
            // The discovery cache carries the old order: keeping it as is
            // would bring the row back to its place under the cursor. It
            // is sorted again rather than dropped: dropping it sent the
            // sweep back to the phones, measured at 2.9 seconds, before
            // the row moved, and a move changes no account, only ranks.
            // The count still moves, so a sweep in flight does not keep
            // the old order.
            var ranks = await _settings.GetInstanceRanksAsync().ConfigureAwait(true);

            if (_instances is { } held)
            {
                _instances = [.. held.OrderBy(i => ranks.GetValueOrDefault(i.Key, int.MaxValue))];
            }

            _invalidations++;

            // The order of the list drives the order of the windows:
            // without this, moving a row only changed the keyboard path.
            await _launcher.RefreshRanksAsync().ConfigureAwait(true);

            // The F keys follow the lines.
            RefreshRunningState();

            // The open windows are reopened in the new order.
            //
            // Bringing the stack back up was enough for Alt+Tab, but not
            // for the taskbar thumbnails: Windows arranges them in
            // creation order and exposes nothing to change it. Recreating
            // them is the only way, and it is what the user knowingly
            // asked for.
            await _launcher.ReopenAsync().ConfigureAwait(true);
            await _launcher.ApplyWindowOrderAsync().ConfigureAwait(true);

            // Last, and only to settle: a sweep in flight at the drop
            // may have shown the old order back.
            await RefreshAsync().ConfigureAwait(true);
        }
    }

    private void OnDeviceBusyChanged(object? sender, Core.Scrcpy.DeviceBusyChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var dispatcher = System.Windows.Application.Current?.Dispatcher;

        if (dispatcher is null)
        {
            return;
        }

        _ = dispatcher.BeginInvoke(() =>
        {
            // The lock has just been taken: it knows better than we do,
            // and above all it will release sooner. The engagement only
            // covered the wait before it, and has nothing left to say.
            if (args.IsBusy)
            {
                _ = _engages.Remove(args.DeviceId);
                _ = _releasedAt.Remove(args.DeviceId);
            }
            else
            {
                _releasedAt[args.DeviceId] = DateTimeOffset.UtcNow;
                _ = RefreshAfterGraceAsync();
            }

            RefreshBusyState();
        });
    }

    private void OnLaunchingChanged(object? sender, EventArgs args) =>
        _ = System.Windows.Application.Current?.Dispatcher.BeginInvoke(RefreshBusyState);

    /// <summary>
    /// Turns the indicator back on for rows whose phone is busy.
    ///
    /// The state is reread from the launcher on every pass, never
    /// remembered here: the list rebuilds itself every few seconds, and
    /// a new row must be born in the right state.
    /// </summary>
    public void RefreshBusyState()
    {
        foreach (var row in Rows)
        {
            // Its own launch holds the row from start to end: the phone's lock
            // alone is taken and released up to three times within it.
            row.IsDeviceBusy = _launcher.IsDeviceBusy(row.DeviceId)
                || _engages.Contains(row.DeviceId)
                || _launcher.IsLaunching(row.Key)
                || JustReleased(row.DeviceId);
        }
    }

    /// <summary>
    /// Devices on which an action has just been requested, but whose
    /// opening lock is not yet taken.
    ///
    /// The lock is only taken at the end of the opening preamble:
    /// rereading the accounts, discovering the devices, reading the
    /// connection. Measured on this machine, two seconds and three
    /// tenths between the click and the taking. During all that time,
    /// the device was not officially busy, and the buttons of the other
    /// accounts therefore stayed clickable while an opening was already
    /// under way.
    ///
    /// The engagement is taken the instant of the click, without waiting
    /// for anything, and released when the action ends. The lock remains
    /// the sole judge of who goes through: this only tells the screen
    /// what is already decided.
    /// </summary>
    private readonly HashSet<string> _engages = new(StringComparer.Ordinal);

    /// <summary>
    /// When each phone's opening lock was last released. A launch takes and
    /// releases it up to three times, the encoder probe, the opening, then
    /// holding the screen off, with some 0.6 s between: the other accounts of
    /// the phone went off and on again with it, for a pause in which a click
    /// would only have waited for the next taking (D206).
    /// </summary>
    private readonly Dictionary<string, DateTimeOffset> _releasedAt = new(StringComparer.Ordinal);

    /// <summary>Longer than the pauses inside a launch, short of feeling slow at its end.</summary>
    private static readonly TimeSpan ReleaseGrace = TimeSpan.FromSeconds(1);

    private bool JustReleased(string deviceId) =>
        _releasedAt.TryGetValue(deviceId, out var at) && DateTimeOffset.UtcNow - at < ReleaseGrace;

    /// <summary>Turns the indicator off once the grace has run out, if nothing took the lock again.</summary>
    private async Task RefreshAfterGraceAsync()
    {
        await Task.Delay(ReleaseGrace + TimeSpan.FromMilliseconds(50)).ConfigureAwait(true);
        RefreshBusyState();
    }

    /// <summary>
    /// A game session runs while at least one tablet window is open. It
    /// starts with the first one, goes on when others open or close, and
    /// ends two minutes after the last one closed: a window reopened after
    /// a Wi-Fi drop does not restart it (asked on 2026-11-26).
    /// </summary>
    private static readonly TimeSpan GameSessionGrace = TimeSpan.FromMinutes(2);

    private DateTimeOffset? _gameSessionStartUtc;
    private DateTimeOffset _gameSessionLastSeenUtc;

    /// <summary>
    /// After one minute of session, the tablets' screens go dark, one after
    /// the other, as the "all" bulb does: once per session (asked on
    /// 2026-11-26). The player can light them again; nothing darkens them
    /// a second time before the next session.
    /// </summary>
    private static readonly TimeSpan DarkenAfter = TimeSpan.FromMinutes(1);

    private bool _sessionDarkened;

    /// <summary>"Session : 0 min", then "Session : 1 h 12", in the Devices tab; null with no window open.</summary>
    public string? GameSessionLabel => _gameSessionStartUtc is { } start
        ? Strings.Format("GameSession", DescribeSession(DateTimeOffset.UtcNow - start))
        : null;

    /// <summary>"0min", "12min", then "1h12min" (asked on 2026-11-26): the timer shows at once.</summary>
    private static string DescribeSession(TimeSpan elapsed) =>
        elapsed.TotalHours >= 1
            ? Strings.Format("GameSessionHours", (int)elapsed.TotalHours, elapsed.Minutes)
            : Strings.Format("GameSessionMinutes", Math.Max(0, elapsed.Minutes));

    public bool HasGameSession => _gameSessionStartUtc is not null;

    /// <summary>
    /// The session's own clock, run from a timer of its own (2026-11-28):
    /// the sweep only runs while the panel shows, so a session begun on
    /// another tab, or with the panel hidden, neither counted nor turned the
    /// screens off. Reads only what the launcher holds: no ADB call.
    /// </summary>
    public void TickSessionClock()
    {
        DateTimeOffset? earliest = null;

        foreach (var row in Rows)
        {
            if (_launcher.SessionStartedUtc(row.Instance) is { } since && (earliest is null || since < earliest))
            {
                earliest = since;
            }
        }

        TickGameSession(earliest);
    }

    /// <param name="earliest">The oldest window open now, null when none is.</param>
    private void TickGameSession(DateTimeOffset? earliest)
    {
        var now = DateTimeOffset.UtcNow;

        if (earliest is { } since)
        {
            _gameSessionStartUtc ??= since;
            _gameSessionLastSeenUtc = now;
        }
        else if (_gameSessionStartUtc is not null && now - _gameSessionLastSeenUtc > GameSessionGrace)
        {
            _gameSessionStartUtc = null;
            _sessionDarkened = false;
        }

        if (!_sessionDarkened && _gameSessionStartUtc is { } start && now - start >= DarkenAfter)
        {
            _sessionDarkened = true;
            _ = DarkenAllPanelsAsync();
        }

        OnPropertyChanged(nameof(GameSessionLabel));
        OnPropertyChanged(nameof(HasGameSession));
    }

    /// <summary>
    /// Refreshes what each instance is doing, and how long it has been
    /// doing it.
    ///
    /// **The clock is moved on from here and not from the row's own
    /// refresh.** That one is only reached when the cached instance
    /// list is still held, and the list is dropped after every settings
    /// write: a clock ticking from there would stop for close to three
    /// seconds at a time, with nothing on screen saying it had. This
    /// runs on every sweep, the moment a session is born or dies, and
    /// at the end of every action on a row.
    /// </summary>
    public void RefreshRunningState()
    {
        DateTimeOffset? earliest = null;

        foreach (var row in Rows)
        {
            row.Activity = ActivityOf(row.Instance);
            var started = _launcher.SessionStartedUtc(row.Instance);
            row.TickSession(started);
            row.AccountKey = _launcher.AccountKeyOf(row.Key);
            row.IsSizeLocked = _launcher.IsSizeLocked(row.Key);

            if (started is { } since && (earliest is null || since < earliest))
            {
                earliest = since;
            }
        }

        TickGameSession(earliest);

        foreach (var view in _devices.Values)
        {
            RefreshScreen(view);
        }

        OnPropertyChanged(nameof(AllScreensDark));
        RunningStateRefreshed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Raised after each refresh of the rows' open state, keys and padlocks.</summary>
    public event EventHandler? RunningStateRefreshed;

    /// <summary>
    /// What an account is doing, as the launcher sees it. The rule
    /// itself is in <see cref="InstanceActivities.Of" />, where it is
    /// tested; this only asks the two questions it needs.
    /// </summary>
    private InstanceActivity ActivityOf(Core.Accounts.AppInstance instance) =>
        InstanceActivities.Of(_launcher.SessionStateOf(instance), _launcher.IsRecovering(instance.Key));

    /// <summary>
    /// The bottom bar's play key: every account not open yet, on every
    /// tablet, opened together, as each row's own play key would.
    /// </summary>
    [RelayCommand]
    private async Task LaunchAllAsync()
    {
        var closed = Rows.Where(r => !r.IsRunning).ToList();

        if (closed.Count == 0)
        {
            ShowBanner(Strings.Get("AllAlreadyOpen"));
            return;
        }

        await Task.WhenAll(closed.Select(r => LaunchInstanceCommand.ExecuteAsync(r))).ConfigureAwait(true);
    }

    /// <summary>Opens an instance that is not open yet.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task LaunchInstanceAsync(InstanceRowViewModel? row) =>
        ActOnAsync(row, instance => _launcher.LaunchAsync([instance]), engageDevice: true);

    /// <summary>
    /// Closes the game on the device, then reopens it.
    ///
    /// Without engaging the device: the short restart is a forced stop and
    /// a launch on the same display, outside the opening lock, and it greyed
    /// the other accounts of the phone for nothing. When it falls back on a
    /// full reopening, that one takes the lock and greys them as an opening.
    /// </summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task RestartAsync(InstanceRowViewModel? row) =>
        ActOnAsync(row, instance => _launcher.RestartAsync(instance), engageDevice: false);

    /// <summary>
    /// Puts the game back in the phone's standard game mode and restarts it,
    /// for a row the phone draws at a reduced resolution.
    /// </summary>
    private async void OnStandardModeRequested(object? sender, InstanceRowViewModel row) =>
        await ActOnAsync(row, instance => _launcher.RestoreStandardGameModeAsync(instance), engageDevice: false)
            .ConfigureAwait(true);

    /// <summary>A game mode picked in the account's settings.</summary>
    private async void OnGameModeRequested(object? sender, InstanceRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (row.RequestedGameMode is not { } mode)
        {
            return;
        }

        await ActOnAsync(row, instance => _launcher.SetGameModeAsync(instance, mode), engageDevice: false)
            .ConfigureAwait(true);

        row.GameModes = _launcher.GameModesOf(row.Key);
    }

    private async void OnQuietReducedRenderChanged(object? sender, InstanceRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        try
        {
            await _settings.SetInstanceQuietReducedRenderAsync(row.Key, row.QuietReducedRender).ConfigureAwait(true);

            // As for the ratio: the next sweep would give the old choice back.
            InvalidateInstances();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            ShowBanner(exception.Message);
        }
        finally
        {
            row.IsQuietReducedRenderPending = false;
        }
    }

    /// <summary>
    /// Takes an application added from the plus button out of the list.
    /// It stays on the phone, and can be ticked again from the same
    /// window: no confirmation, since nothing is lost.
    /// </summary>
    [RelayCommand]
    private async Task RemoveAppAsync(InstanceRowViewModel? row)
    {
        if (row is not { IsShownApp: true, IsRunning: false, IsWorking: false })
        {
            return;
        }

        // The row only leaves once the phone has been swept again, a few
        // seconds: until then the bin gives way to the busy indicator, or
        // it looks like the click did nothing.
        row.IsWorking = true;

        try
        {
            var key = row.Instance.Key;
            var rest = (await _launcher.GetShownAppsAsync().ConfigureAwait(true))
                .Where(a => string.Equals(a.DeviceId, row.DeviceId, StringComparison.Ordinal)
                            && !string.Equals(a.Key, key, StringComparison.Ordinal))
                .ToList();

            await _launcher.SetShownAppsAsync(row.DeviceId, rest).ConfigureAwait(true);

            InvalidateInstances();
            await RefreshAsync().ConfigureAwait(true);
        }
        finally
        {
            row.IsWorking = false;
        }
    }

    /// <summary>
    /// Closes an instance's window.
    ///
    /// Without engaging the device: closing does not go through the
    /// opening lock, two closures do not get in each other's way, and
    /// greying out the neighbours would force closing one account at a
    /// time.
    /// </summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task StopAsync(InstanceRowViewModel? row) =>
        ActOnAsync(
            row,
            async instance =>
            {
                await _launcher.StopAsync(instance).ConfigureAwait(true);
                return new LaunchReport(0, []);
            },
            engageDevice: false);

    /// <summary>
    /// Runs an action on an instance and reflects the result onto the
    /// list. The safeguard is the same for the three buttons: they talk
    /// to the device, and two concurrent actions would leave the
    /// displayed state out of step with the windows actually open.
    /// </summary>
    /// <param name="engageDevice">
    /// True for the actions that will take the opening lock. Only they
    /// grey out the neighbours of the same phone, and only until the
    /// lock takes over.
    /// </param>
    private async Task ActOnAsync(
        InstanceRowViewModel? row,
        Func<Core.Accounts.AppInstance, Task<LaunchReport>> action,
        bool engageDevice)
    {
        // The safeguard belongs to the row, not to the whole list. A
        // global lock used to swallow the click when another instance was
        // working, or simply during the periodic sweep: you then had to
        // click a second time.
        if (row is null || row.IsWorking)
        {
            return;
        }

        row.IsWorking = true;

        // Before the first await: that is the whole point. The
        // neighbours of the same phone grey out in the same paint pass as
        // the clicked row, and not two seconds later.
        if (engageDevice)
        {
            _ = _engages.Add(row.DeviceId);
            RefreshBusyState();
        }

        try
        {
            var report = await action(row.Instance).ConfigureAwait(true);

            ShowBanner(report.Problems.Count > 0 ? string.Join(" ", report.Problems) : null);
        }
        catch (AdbException exception)
        {
            ShowBanner(exception.UserMessage);
        }
        finally
        {
            row.IsWorking = false;
            _ = _engages.Remove(row.DeviceId);

            // The state is reread rather than deduced from the action: a
            // session may have stopped on its own in the meantime.
            RefreshRunningState();
            RefreshBusyState();

            // An action may have changed what the device carries: the
            // next sweep rediscovers rather than reusing the cache.
            InvalidateInstances();
        }
    }

    private void SyncRows(IReadOnlyList<Core.Accounts.AppInstance> instances)
    {
        foreach (var instance in instances)
        {
            var row = Rows.FirstOrDefault(r => r.Key == instance.Key);

            if (row is null)
            {
                row = new InstanceRowViewModel(instance) { Activity = ActivityOf(instance) };
                row.EnabledChanged += OnEnabledChanged;
                row.ManagedChanged += OnManagedChanged;
                row.TabbedChanged += OnTabbedChanged;
                row.QualityChanged += OnQualityChanged;
                row.ZoomChanged += OnZoomChanged;
                row.PhoneFormatChanged += OnPhoneFormatChanged;
                row.StandardModeRequested += OnStandardModeRequested;
                row.QuietReducedRenderChanged += OnQuietReducedRenderChanged;
                row.GameModeRequested += OnGameModeRequested;
                row.ColourChanged += OnColourChanged;
                row.NameChanged += OnNameChanged;
                Rows.Add(row);
            }
            else
            {
                row.Update(instance, ActivityOf(instance));
            }

            row.TickSession(_launcher.SessionStartedUtc(instance));

            row.Device = _devices.GetValueOrDefault(instance.DeviceId);

            // The distance at which its window runs, so that a setting
            // waiting for the next opening says so instead of looking
            // dead. Nothing to show when the window is closed.
            row.RunningZoom = row.IsRunning ? _launcher.ZoomInUse(instance.Key) : null;
            row.ReducedRenderPercent = row.IsRunning && !row.QuietReducedRender
                ? _launcher.ReducedRenderPercent(instance.Key)
                : null;
            row.StandardDidNotHelp = _launcher.StandardDidNotHelp(instance.Key);

            // The same record until the phone says otherwise: reassigning
            // would rebuild the list under an open settings panel.
            if (_launcher.GameModesOf(instance.Key) is var modes && !ReferenceEquals(modes, row.GameModes))
            {
                row.GameModes = modes;
            }
        }

        // Rows already present did not move: the saved order therefore
        // only showed at the next startup. Moving rather than clearing: a
        // Clear would break a drag and drop in progress.
        for (var position = 0; position < instances.Count; position++)
        {
            var row = Rows.FirstOrDefault(
                r => string.Equals(r.Key, instances[position].Key, StringComparison.Ordinal));

            if (row is not null && Rows.IndexOf(row) is var current
                && current != position && position < Rows.Count)
            {
                Rows.Move(current, position);
            }
        }

        foreach (var stale in Rows.Where(r => !instances.Any(i => i.Key == r.Key)).ToList())
        {
            Rows.Remove(stale);
        }
    }

    /// <summary>
    /// Recalls the devices with no row, with the reason: offline, or
    /// reachable but without the game.
    /// </summary>
    private void SyncInactiveDevices(IReadOnlyList<Core.Devices.AndroidDevice> devices)
    {
        // A phone has no row when it is unreachable, or when the search
        // answered that it carries no game. A phone we have not asked about
        // yet is inactive too, and says so in its own words.
        var inactive = devices
            .Where(d => !d.IsConnected
                || !_devices.TryGetValue(d.Id, out var view)
                || view.Presence != Core.Accounts.GamePresence.Present)
            .Select(d => d.Id)
            .ToList();

        foreach (var id in inactive)
        {
            var view = _devices[id];

            if (!InactiveDevices.Contains(view))
            {
                InactiveDevices.Add(view);
            }
        }

        foreach (var stale in InactiveDevices
            .Where(d => !inactive.Contains(d.DeviceId, StringComparer.Ordinal))
            .ToList())
        {
            InactiveDevices.Remove(stale);
        }
    }

    /// <summary>
    /// Sets the device name where the device changes, and what only
    /// holds once per phone, on its first segment.
    /// </summary>
    private void RefreshDeviceHeaders()
    {
        var ids = Rows.Select(r => r.DeviceId).ToList();

        var firsts = DeviceHeaders.FirstOccurrences(ids);
        var continuations = DeviceHeaders.Continuations(ids);
        var starts = DeviceHeaders.For(ids);

        for (var i = 0; i < Rows.Count; i++)
        {
            // The full header only on the first run: later runs get the
            // slim "continued" line.
            Rows[i].ShowDeviceHeader = firsts[i];
            Rows[i].IsFirstOfDevice = firsts[i];
            Rows[i].IsDeviceContinued = continuations[i];

            // One frame per run of a device: its top on the run's first
            // row, its bottom on the last.
            Rows[i].IsRunStart = starts[i];
            Rows[i].IsRunEnd = i == Rows.Count - 1 || !string.Equals(ids[i], ids[i + 1], StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Switches the phone's screen off, or lights it again if PkmHub holds
    /// it off. The line turns at once: the next sweep would take a few
    /// seconds to say what the screen became.
    /// </summary>
    [RelayCommand]
    private async Task TogglePanelAsync(DeviceGroupViewModel? device)
    {
        if (device is null || device.IsScreenSwitching)
        {
            return;
        }

        device.IsScreenSwitching = true;

        // Decided from the tablet's real screen, however it was locked.
        var light = await _launcher.ReadScreenDarkAsync(device.DeviceId).ConfigureAwait(true) ?? device.IsScreenDark;

        await _launcher.SwitchPanelAsync(device.DeviceId, light).ConfigureAwait(true);

        RefreshScreen(device);
    }

    /// <summary>
    /// The general bulb: every Android tablet's screen at once. One lit
    /// is enough to switch them all off; all dark, they all light up. Each
    /// line's own bulb still works one by one.
    /// </summary>
    [RelayCommand]
    private async Task ToggleAllPanelsAsync()
    {
        var devices = _devices.Values
            .Where(d => d.IsConnected && !d.IsScreenSwitching)
            .ToList();

        if (devices.Count == 0)
        {
            return;
        }

        var dark = await Task.WhenAll(devices.Select(async d =>
            await _launcher.ReadScreenDarkAsync(d.DeviceId).ConfigureAwait(true) ?? d.IsScreenDark)).ConfigureAwait(true);

        // All dark: light them all. Any lit: darken them all.
        var light = dark.All(d => d);

        foreach (var device in devices)
        {
            device.IsScreenSwitching = true;
        }

        // One after the other, as the line bulbs do: all at once, a
        // tablet sometimes missed its relight.
        foreach (var device in devices)
        {
            await _launcher.SwitchPanelAsync(device.DeviceId, light).ConfigureAwait(true);
        }

        // Checked on each tablet: one that did not follow gets a second try.
        foreach (var device in devices)
        {
            var nowDark = await _launcher.ReadScreenDarkAsync(device.DeviceId).ConfigureAwait(true);

            if (nowDark is { } stillDark && stillDark == light)
            {
                await _launcher.SwitchPanelAsync(device.DeviceId, light).ConfigureAwait(true);
            }

            RefreshScreen(device);
        }

        OnPropertyChanged(nameof(AllScreensDark));
    }

    /// <summary>
    /// The "all" bulb's way, for darkening only: each lit tablet goes dark,
    /// one after the other, then each is checked and tried once more. A
    /// tablet already dark is left as it is.
    /// </summary>
    private async Task DarkenAllPanelsAsync()
    {
        try
        {
            // With the panel hidden since the start, the tablets were never
            // read: one sweep first, so their screens are known.
            if (!IsBusy)
            {
                await RefreshAsync(CancellationToken.None).ConfigureAwait(true);
            }

            var devices = _devices.Values
                .Where(d => d.IsConnected && !d.IsScreenSwitching && !d.IsScreenDark)
                .ToList();

            if (devices.Count == 0)
            {
                return;
            }

            foreach (var device in devices)
            {
                device.IsScreenSwitching = true;
            }

            foreach (var device in devices)
            {
                await _launcher.SwitchPanelAsync(device.DeviceId, false).ConfigureAwait(true);
            }

            foreach (var device in devices)
            {
                if (await _launcher.ReadScreenDarkAsync(device.DeviceId).ConfigureAwait(true) is false)
                {
                    await _launcher.SwitchPanelAsync(device.DeviceId, false).ConfigureAwait(true);
                }

                RefreshScreen(device);
            }

            OnPropertyChanged(nameof(AllScreensDark));
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            ShowBanner(exception.Message);
        }
    }

    /// <summary>The lightning button on a tablet's line.</summary>
    [RelayCommand]
    private async Task OptimizeDeviceAsync(DeviceGroupViewModel? device)
    {
        if (device is null || !device.IsConnected)
        {
            return;
        }

        ShowInfo(Strings.Format("OptimizeRunning", device.Name), 20);
        var ok = await _launcher.OptimizeDeviceAsync(device.DeviceId).ConfigureAwait(true);
        if (ok)
        {
            ShowInfo(Strings.Format("OptimizeDone", device.Name));
        }
        else
        {
            ShowBanner(Strings.Format("OptimizeFailed", device.Name));
        }
    }

    /// <summary>The general lightning button: every tablet, one after the other.</summary>
    [RelayCommand]
    private async Task OptimizeAllAsync()
    {
        var devices = _devices.Values.Where(d => d.IsConnected).ToList();

        if (devices.Count == 0)
        {
            return;
        }

        ShowInfo(Strings.Get("OptimizeAllRunning"), 30);
        var ok = 0;

        foreach (var device in devices)
        {
            if (await _launcher.OptimizeDeviceAsync(device.DeviceId).ConfigureAwait(true))
            {
                ok++;
            }
        }

        ShowInfo(Strings.Format("OptimizeAllDone", ok, devices.Count));
    }

    /// <summary>
    /// The performance test: every tablet at once, about six seconds, then
    /// one report with a verdict per measure and what to do about it.
    /// </summary>
    [RelayCommand]
    private async Task TestPerformanceAsync()
    {
        var devices = _devices.Values.Where(d => d.IsConnected).ToList();

        if (devices.Count == 0)
        {
            ShowInfo(Strings.Get("PerfNoTablet"));
            return;
        }

        ShowInfo(Strings.Get("PerfRunning"), 20);

        var reports = await Task.WhenAll(devices.Select(async d =>
            (Device: d, Report: await _launcher.TestPerformanceAsync(d.DeviceId).ConfigureAwait(true)))).ConfigureAwait(true);

        var text = new System.Text.StringBuilder();

        foreach (var (device, report) in reports)
        {
            if (text.Length > 0)
            {
                text.AppendLine();
            }

            text.AppendLine(PerformanceText.For(device.Name, report, device.Serial.Contains(':', StringComparison.Ordinal) || device.Serial.Contains("._adb-tls", StringComparison.Ordinal)));
        }

        ShowInfo(Strings.Get("PerfDone"));
        _dialogs.ShowInformation(text.ToString().TrimEnd(), Strings.Get("PerfTitle"));
    }

    /// <summary>Where this tablet's windows are on the screen, for the outline the list draws.</summary>
    public IReadOnlyList<Core.Windows.ScreenRect> WindowRectsOf(string deviceId) => _launcher.WindowRectsOf(deviceId);

    /// <summary>True when every connected tablet's screen is dark: the general bulb shows off.</summary>
    public bool AllScreensDark
    {
        get
        {
            var devices = _devices.Values.Where(d => d.IsConnected).ToList();
            return devices.Count > 0 && devices.All(d => d.IsScreenDark);
        }
    }

    /// <summary>Moves a phone, with all its accounts, one place up the list.</summary>
    [RelayCommand]
    private Task MoveDeviceUpAsync(DeviceGroupViewModel? device) => MoveDeviceAsync(device, up: true);

    /// <summary>Moves a phone, with all its accounts, one place down the list.</summary>
    [RelayCommand]
    private Task MoveDeviceDownAsync(DeviceGroupViewModel? device) => MoveDeviceAsync(device, up: false);

    /// <summary>
    /// The arrows on a phone's line: its accounts move as one block past
    /// the neighbouring phone's, on screen at once, then the windows and
    /// the F keys follow the new order. The windows are not reopened: a
    /// series of clicks must stay quick.
    /// </summary>
    private async Task MoveDeviceAsync(DeviceGroupViewModel? device, bool up)
    {
        if (device is null || IsReordering)
        {
            return;
        }

        var shown = Rows.Select(r => r.DeviceId).ToHashSet(StringComparer.Ordinal);

        if (!await _settings.MoveDeviceAsync(device.DeviceId, up, shown).ConfigureAwait(true))
        {
            return;
        }

        await ApplyDeviceOrderAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// A tablet dragged onto another's row: it goes just above or just
    /// below that tablet, with all its windows, one place at a time as the
    /// arrows did.
    /// </summary>
    public async Task MoveDeviceToAsync(string deviceId, string targetDeviceId, bool above)
    {
        if (string.Equals(deviceId, targetDeviceId, StringComparison.Ordinal))
        {
            return;
        }

        var order = Rows.Select(r => r.DeviceId).Distinct(StringComparer.Ordinal).ToList();
        var from = order.IndexOf(deviceId);
        var to = order.IndexOf(targetDeviceId);

        if (from < 0 || to < 0)
        {
            return;
        }

        var destination = above ? to : to + 1;

        if (from < destination)
        {
            destination--;
        }

        var steps = destination - from;

        if (steps == 0)
        {
            return;
        }

        var shown = Rows.Select(r => r.DeviceId).ToHashSet(StringComparer.Ordinal);
        var moved = false;

        for (var i = 0; i < Math.Abs(steps); i++)
        {
            if (!await _settings.MoveDeviceAsync(deviceId, steps < 0, shown).ConfigureAwait(true))
            {
                break;
            }

            moved = true;
        }

        if (moved)
        {
            await ApplyDeviceOrderAsync().ConfigureAwait(true);
        }
    }

    /// <summary>The list, the windows and the F keys follow the devices' new order.</summary>
    private async Task ApplyDeviceOrderAsync()
    {
        var ranks = await _settings.GetInstanceRanksAsync().ConfigureAwait(true);
        var sorted = Rows.OrderBy(r => ranks.GetValueOrDefault(r.Key, int.MaxValue)).ToList();

        for (var i = 0; i < sorted.Count; i++)
        {
            var at = Rows.IndexOf(sorted[i]);

            if (at != i)
            {
                Rows.Move(at, i);
            }
        }

        RefreshDeviceHeaders();

        if (_instances is { } held)
        {
            _instances = [.. held.OrderBy(i => ranks.GetValueOrDefault(i.Key, int.MaxValue))];
        }

        _invalidations++;

        await _launcher.RefreshRanksAsync().ConfigureAwait(true);
        RefreshRunningState();
        _ = await _launcher.ApplyWindowOrderAsync().ConfigureAwait(true);
        await RefreshAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// The phone's plus button: choose which of its applications the list
    /// shows, or ask for a new account.
    ///
    /// Both live behind the same button because both answer "I want
    /// another line here", and the window keeps them visibly apart: one
    /// installs nothing, the other creates a profile on the phone.
    /// </summary>
    [RelayCommand]
    private async Task ManageAppsAsync(DeviceGroupViewModel? device)
    {
        if (device is null)
        {
            return;
        }

        // Cloning the game onto a new account is no longer offered: PokeMMO
        // allows one client per device and bans for getting around it (its
        // support's "tampering-ban" article, 2026-11-29). Only the phone's
        // other apps are offered here.
        var picker = new AppPickerViewModel(_launcher, device.DeviceId, device.Name)
        {
            CanClone = false,
        };

        switch (_dialogs.ChooseApps(picker))
        {
            case AppPickerOutcome.Saved:
                var chosen = picker.Chosen.ToList();

                // An application whose window is open stays, unticked or
                // not: removing it would drop the row of a window still
                // running, which nothing could then close or restart.
                var open = Rows
                    .Where(r => r is { IsShownApp: true, IsRunning: true }
                                && string.Equals(r.DeviceId, device.DeviceId, StringComparison.Ordinal)
                                && !chosen.Any(c => string.Equals(c.Key, r.Instance.Key, StringComparison.Ordinal)))
                    .ToList();

                if (open.Count > 0)
                {
                    chosen.AddRange(open.Select(r => new ShownApp(
                        r.DeviceId, r.Instance.UserId, r.Instance.PackageName, r.Instance.AppLabel ?? r.Name)));

                    _dialogs.ShowInformation(
                        Strings.Format("AppsStillOpen", string.Join(", ", open.Select(r => r.Name))),
                        picker.Title);
                }

                await _launcher.SetShownAppsAsync(device.DeviceId, chosen).ConfigureAwait(true);

                // Same reason as after adding an account: without it the
                // new rows would wait for the next rediscovery.
                InvalidateInstances();
                await RefreshAsync().ConfigureAwait(true);
                break;

            // No longer offered, see above: one PokeMMO per tablet.
            case AppPickerOutcome.CloneRequested:
            case AppPickerOutcome.Cancelled:
            default:
                break;
        }
    }

    /// <summary>
    /// Adds an account on this phone.
    ///
    /// A fresh Android profile, with the game inside it. This is the
    /// mechanism of Android's multiple accounts, the very one the
    /// phone's overlay uses itself: nothing is copied, the application
    /// stays the publisher's own.
    ///
    /// The name is set by default and can then be changed like that of
    /// the other instances: asking for a name before even knowing
    /// whether the phone will accept it would make you type for
    /// nothing.
    ///
    /// A confirmation is asked, because this touches the phone and the
    /// profile is born empty: the game will ask again for its resources
    /// and the login, which is not what you expect from a click on a
    /// plus sign.
    /// </summary>
    [RelayCommand]
    private async Task AddAccountAsync(DeviceGroupViewModel? device)
    {
        if (device is null)
        {
            return;
        }

        var name = NextAccountName(device.DeviceId);

        if (!_dialogs.Confirm(
                Strings.Format("AddAccountQuestion", name, device.Name)
                + "\n\n" + Strings.Get("AddAccountConsequence"),
                Strings.Get("AddAccountTitle")))
        {
            return;
        }

        device.IsBusy = true;

        try
        {
            var result = await _launcher
                .AddAccountAsync(device.DeviceId, name)
                .ConfigureAwait(true);

            if (result.Succeeded)
            {
                _dialogs.ShowInformation(result.Message, Strings.Get("AddAccountTitle"));
            }
            else
            {
                _dialogs.ShowWarning(result.Message, Strings.Get("AddAccountTitle"));
            }
        }
        finally
        {
            device.IsBusy = false;
        }

        // The cache is discarded before refreshing: otherwise the sweep
        // resumes what it already knows, and the account just created
        // only appears after the rediscovery interval, fifteen to sixty
        // seconds depending on the tier. The same gesture already exists
        // in ActOnAsync.
        InvalidateInstances();

        await RefreshAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// A free name for the next account on this phone. The number
    /// follows what already exists, never falling back onto a name
    /// already taken: two profiles with the same name would be
    /// indistinguishable in the list as on the phone.
    /// </summary>
    private string NextAccountName(string deviceId)
    {
        var taken = Rows
            .Where(r => string.Equals(r.DeviceId, deviceId, StringComparison.Ordinal))
            .Select(r => r.Name)
            .ToHashSet(StringComparer.CurrentCultureIgnoreCase);

        for (var n = taken.Count + 1; ; n++)
        {
            var candidate = Strings.Format("DefaultAccountName", n);

            if (!taken.Contains(candidate))
            {
                return candidate;
            }
        }
    }

    /// <summary>
    /// Closes every account of a phone, the other phones untouched. No
    /// question asked, like each row's Close button.
    /// </summary>
    [RelayCommand]
    private async Task StopDeviceAsync(DeviceGroupViewModel? device)
    {
        if (device is null)
        {
            return;
        }

        await _launcher.StopDeviceAsync(device.DeviceId).ConfigureAwait(true);
        RefreshRunningState();
    }

    /// <summary>
    /// Puts one account's window at a spot of its screen, from the Windows
    /// tab. The window is set aside first, as its padlock would, so the
    /// automatic placements leave it where it was put.
    /// </summary>
    /// <returns>False when its window is not open.</returns>
    public async Task<bool> PlaceWindowAtAsync(InstanceRowViewModel row, Core.Windows.WindowAnchor anchor)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (row.IsManaged)
        {
            // Raises ManagedChanged: saved, cache dropped, ranks reread.
            row.IsManaged = false;
            await Task.Delay(150).ConfigureAwait(true);
        }

        return await _launcher.PlaceWindowAtAsync(row.Key, anchor).ConfigureAwait(true);
    }

    /// <summary>
    /// The size padlock on an account's line: closed, its window keeps its
    /// size now and can only be moved; open, it resizes again.
    /// </summary>
    [RelayCommand]
    private async Task ToggleSizeLockAsync(InstanceRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        var locking = !row.IsSizeLocked;

        if (!await _launcher.SetSizeLockAsync(row.Key, locking).ConfigureAwait(true))
        {
            ShowBanner(Strings.Format("SizeLockNeedsWindow", row.Name));
            return;
        }

        row.IsSizeLocked = locking;
    }

    /// <summary>The screen button on a phone's line: its real screen in a window.</summary>
    [RelayCommand]
    private async Task MirrorDeviceAsync(DeviceGroupViewModel? device)
    {
        if (device is null)
        {
            return;
        }

        if (!await _launcher.MirrorDeviceScreenAsync(device.DeviceId, device.Name).ConfigureAwait(true))
        {
            ShowBanner(Strings.Format("DeviceScreenFailed", device.Name));
        }
    }

    /// <summary>
    /// The power button on a phone's line: after a confirmation, its
    /// windows close and the device itself shuts down.
    /// </summary>
    [RelayCommand]
    private async Task PowerOffDeviceAsync(DeviceGroupViewModel? device)
    {
        if (device is null
            || !_dialogs.Confirm(Strings.Format("PowerOffDeviceQuestion", device.Name), Strings.Get("PowerOffDeviceTitle")))
        {
            return;
        }

        var done = await _launcher.PowerOffDeviceAsync(device.DeviceId).ConfigureAwait(true);

        RefreshRunningState();
        ShowBanner(Strings.Format(done ? "PowerOffDeviceDone" : "PowerOffDeviceFailed", device.Name));
    }

    /// <summary>
    /// Breaks the association with a device. Its windows close, its
    /// instances and their settings are erased: it will have to be
    /// paired again to be used once more.
    /// </summary>
    [RelayCommand]
    private async Task ForgetDeviceAsync(DeviceGroupViewModel? device)
    {
        if (device is null
            || !_dialogs.Confirm(
                Strings.Format("ForgetDeviceQuestion", device.Name)
                + "\n\n" + Strings.Get("ForgetDeviceConsequence"),
                Strings.Get("ForgetDeviceTitle")))
        {
            return;
        }

        await _launcher.ForgetDeviceAsync(device.DeviceId).ConfigureAwait(true);
        await _settings.ForgetDeviceAsync(device.DeviceId).ConfigureAwait(true);

        // **The device leaves the view here, and not at the next
        // sweep.**
        //
        // It used to take clicking twice to remove it, and it showed up
        // between the two "game not installed" entries, which was
        // wrong. The two symptoms share the same cause: "RefreshAsync"
        // returns without doing anything when a sweep is already under
        // way, and one leaves every two seconds. The call below
        // therefore almost never ran, and yet the caller believed it had
        // refreshed.
        //
        // The sweep in flight, for its part, finished with the device
        // list from before the break but the instances already erased:
        // the device reappeared with no account at all, so marked as
        // lacking the game. An absence of information shown as a
        // finding.
        //
        // We know what we have just done: we remove it, without waiting
        // for anyone.
        Forget(device);

        // The cache is discarded, otherwise the sweep resumes what it
        // already knows and the device's rows stay on screen until the
        // rediscovery interval. Same gesture as for adding an account.
        InvalidateInstances();

        await RefreshAsync().ConfigureAwait(true);
    }

    /// <summary>
    /// Removes from the view everything that belonged to a device.
    ///
    /// The three collections, because a device can be in any of them:
    /// its accounts in <see cref="Rows" />, its card in
    /// <see cref="InactiveDevices" /> when it has none, and its entry in
    /// the index used to find them.
    /// </summary>
    private void Forget(DeviceGroupViewModel device)
    {
        foreach (var row in Rows.Where(r => r.DeviceId == device.DeviceId).ToList())
        {
            _ = Rows.Remove(row);
        }

        _ = InactiveDevices.Remove(device);
        _ = _devices.Remove(device.DeviceId);
    }

    private async void OnEnabledChanged(object? sender, InstanceRowViewModel row)
    {
        try
        {
            await _settings.SetInstanceEnabledAsync(row.Key, row.IsEnabled).ConfigureAwait(true);

            // The discovery cache carries the old value: keeping it
            // would bring the checkbox back to its previous state at the
            // next sweep.
            InvalidateInstances();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // As for the quality: said in the banner, not in a fault report.
            ShowBanner(exception.Message);
        }
        finally
        {
            row.IsEnabledPending = false;
        }

        OnPropertyChanged(nameof(EnabledCount));
    }

    private async void OnManagedChanged(object? sender, InstanceRowViewModel row)
    {
        try
        {
            await _settings.SetInstanceManagedAsync(row.Key, row.IsManaged).ConfigureAwait(true);

            // Same trap as for sorting and for the checkboxes: any write
            // to the settings must invalidate the cache, otherwise the
            // lock reopens on its own at the next sweep.
            InvalidateInstances();

            // The launcher rereads the list of set-aside ones at the
            // next placement.
            await _launcher.RefreshRanksAsync().ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // As for the quality: said in the banner, not in a fault report.
            ShowBanner(exception.Message);
        }
        finally
        {
            row.IsManagedPending = false;
        }
    }

    /// <summary>
    /// The account enters the tabbed frame or leaves it.
    ///
    /// The launcher takes care of everything: it writes the setting,
    /// then docks or undocks the window if it is open. Nothing is
    /// reopened.
    /// </summary>
    /// <summary>
    /// Writes the quality tier specific to an account.
    ///
    /// The new tier will only take effect the next time the window
    /// opens: the resolution and the bitrate are fixed when scrcpy
    /// launches, and a session already running does not renegotiate.
    /// </summary>
    private async void OnQualityChanged(object? sender, InstanceRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        try
        {
            await _settings.SetInstanceQualityAsync(row.Key, row.Quality).ConfigureAwait(true);

            // Same trap as for the lock: without this the next sweep
            // would give the row back its old tier.
            InvalidateInstances();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            ShowBanner(exception.Message);
        }
        finally
        {
            row.IsQualityPending = false;
        }
    }

    private async void OnTabbedChanged(object? sender, InstanceRowViewModel row)
    {
        try
        {
            await _launcher.SetTabbedAsync(row.Instance, row.IsTabbed).ConfigureAwait(true);

            // Same trap as for the lock: without this the next sweep
            // would give the row back its old state.
            InvalidateInstances();
        }
        catch (AdbException exception)
        {
            ShowBanner(exception.UserMessage);
        }
        catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException)
        {
            // The settings file written first, held by an antivirus.
            ShowBanner(exception.Message);
        }
        finally
        {
            row.IsTabbedPending = false;
        }
    }

    private async void OnColourChanged(object? sender, InstanceRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        try
        {
            await _settings.SetInstanceColourAsync(row.Key, row.Colour).ConfigureAwait(true);

            // Same trap as for the tier and the distance: the cached
            // list still holds the old value, and the next sweep would
            // put it back.
            InvalidateInstances();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            ShowBanner(exception.Message);
        }
        finally
        {
            row.IsColourPending = false;
        }
    }

    private async void OnZoomChanged(object? sender, InstanceRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        try
        {
            await _settings.SetInstanceZoomAsync(row.Key, row.Zoom).ConfigureAwait(true);

            // Same trap as for the tier: without this the next sweep
            // would give the row back its old distance.
            InvalidateInstances();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            ShowBanner(exception.Message);
        }
        finally
        {
            row.IsZoomPending = false;
        }
    }

    private async void OnPhoneFormatChanged(object? sender, InstanceRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        try
        {
            await _settings.SetInstancePhoneFormatAsync(row.Key, row.PhoneFormat).ConfigureAwait(true);

            // Same trap as for the distance: without this the next sweep
            // would give the row back its old choice.
            InvalidateInstances();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            ShowBanner(exception.Message);
        }
        finally
        {
            row.IsPhoneFormatPending = false;
        }
    }

    private async void OnNameChanged(object? sender, InstanceRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        try
        {
            await _settings.RenameInstanceAsync(row.Key, row.Name).ConfigureAwait(true);

            // Same trap as for the tier and the distance, and the one this
            // handler was the only one not to avoid. The cached list still
            // carries the old name, and Update puts it back on the row at the
            // next sweep, two to six seconds later; the written name then only
            // returns at the next full rediscovery, fifteen to sixty seconds
            // further on. D150 named this trap and spared the other settings
            // from it.
            InvalidateInstances();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // The siblings all report a failed write. This one swallowed it,
            // so a rename that never reached the disk looked like one that had.
            ShowBanner(exception.Message);
        }
        finally
        {
            // The name is written: the sweep can be trusted again.
            row.IsRenaming = false;
        }
    }
}
