using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KnfxHub.Core.Discord;
using Serilog;

namespace KnfxHub.App.Discord;

/// <summary>A callout read from one of the player's channels: swarm, alpha or pheno.</summary>
public sealed partial class SwarmCall(string kind, DiscordPost post) : ObservableObject
{
    public string Kind { get; } = kind;

    public DiscordPost Post { get; } = post;

    /// <summary>In French: "Essaim de Morphéo · Route 210 (Sinnoh)".</summary>
    public string Title { get; } = CalloutFrench.Line(post.Title);

    /// <summary>The lines under the callout, in French, those that tell nothing new left out.</summary>
    public string Detail { get; } = string.Join("\n", post.Detail.Split('\n').Select(CalloutFrench.Detail).OfType<string>());

    /// <summary>A pheno: its lines say which Pokémon may be there and how to reach it.</summary>
    public bool IsPheno => Kind == "Phéno" || CalloutFrench.IsPheno(Post.Title);

    public bool HasDetail => Detail.Length > 0 && (!HasParts || IsPheno);

    private readonly (string Pokemon, string Place, string Region)? _parts = CalloutFrench.Parts(post.Title);

    private bool HasParts => _parts is not null;

    /// <summary>The Pokémon alone ("Morphéo"); the whole line when it cannot be split.</summary>
    public string Pokemon => _parts?.Pokemon ?? Title;

    /// <summary>"Route 210 · Sinnoh".</summary>
    public string Where => _parts is { } parts
        ? (parts.Region.Length > 0 ? parts.Place + " · " + parts.Region : parts.Place)
        : string.Empty;

    public bool HasWhere => Where.Length > 0;

    /// <summary>The card's male share, when it is a number.</summary>
    private double? MaleShare =>
        Post.Male is { } male && double.TryParse(male.Replace("%", string.Empty, StringComparison.Ordinal).Replace(',', '.').Trim(),
            System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var percent) ? percent : null;

    private static string Percent(double value) => value.ToString("0.#", System.Globalization.CultureInfo.CurrentCulture) + " %";

    public bool HasRatio => MaleShare is not null;

    /// <summary>"50 %" beside the blue ♂.</summary>
    public string MalePart => MaleShare is { } share ? Percent(share) : string.Empty;

    /// <summary>"50 %" beside the pink ♀.</summary>
    public string FemalePart => MaleShare is { } share ? Percent(100 - share) : string.Empty;

    /// <summary>"asexué", or the bot's words when they are not a number.</summary>
    public string OtherSex => Post.Male is { } male && MaleShare is null
        ? (male.Contains("genderless", StringComparison.OrdinalIgnoreCase) || male.Contains("N/A", StringComparison.OrdinalIgnoreCase) ? "asexué" : male)
        : string.Empty;

    public bool HasOtherSex => OtherSex.Length > 0;

    /// <summary>The egg groups as the bot writes them ("Flying").</summary>
    public string Eggs => Post.Eggs ?? string.Empty;

    public bool HasEggs => Eggs.Length > 0;

    public bool HasBreeding => HasRatio || HasOtherSex || HasEggs;

    /// <summary>Shown when the message gives no end time.</summary>
    public string Leaves => "départ inconnu";

    /// <summary>"il y a 4 min", read again each minute.</summary>
    public string Ago
    {
        get
        {
            var gone = DateTimeOffset.UtcNow - Post.At;
            return gone.TotalMinutes < 1 ? "à l'instant"
                : gone.TotalHours < 1 ? $"il y a {(int)gone.TotalMinutes} min"
                : gone.TotalDays < 1 ? $"il y a {(int)gone.TotalHours} h {gone.Minutes:00}"
                : Post.At.ToLocalTime().ToString("dd/MM HH:mm", System.Globalization.CultureInfo.CurrentCulture);
        }
    }

    /// <summary>"encore 12 min", from Alphapedia's despawn time; empty when the message gives none.</summary>
    public string Left
    {
        get
        {
            if (Post.Ends is not { } ends)
            {
                return string.Empty;
            }

            var left = ends - DateTimeOffset.UtcNow;
            return left.TotalMinutes < 1 ? "se termine"
                : left.TotalHours < 1 ? $"encore {(int)Math.Ceiling(left.TotalMinutes)} min"
                : $"encore {(int)left.TotalHours} h {left.Minutes:00}";
        }
    }

    public bool HasLeft => Post.Ends is not null;

    /// <summary>Gone from the game: taken off the list.</summary>
    public bool IsOver => Post.Ends is { } ends && ends <= DateTimeOffset.UtcNow;

    public void Tick()
    {
        OnPropertyChanged(nameof(Ago));
        OnPropertyChanged(nameof(Left));
    }
}

/// <summary>
/// The Essaims tab: the swarms, alphas and phenos that Alphapedia posts in
/// the player's own channels, read every 30 s by the player's own bot, with a
/// sound for each new one. The bot's key is kept encrypted for this Windows
/// account only (2026-11-25).
/// </summary>
public sealed partial class SwarmsViewModel : ObservableObject, IDisposable
{
    private static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KnfxHub");
    private static readonly string SettingsFile = Path.Combine(Folder, "essaims.json");

    private readonly Dictionary<ulong, ulong?> _last = [];

    /// <summary>Callouts already taken off once over: not brought back by the next read.</summary>
    private readonly HashSet<ulong> _gone = [];

    /// <summary>A swarm lasts about 18 min (2026-11-25); its message gives no end, so it is counted from the post.</summary>
    private static readonly TimeSpan SwarmLasts = TimeSpan.FromMinutes(18);

    /// <summary>
    /// A pheno's card gives no end either, and stayed in the list for good:
    /// it goes 15 min after its ping (asked on 2026-11-25).
    /// </summary>
    private static readonly TimeSpan PhenoLasts = TimeSpan.FromMinutes(15);

    /// <summary>When a callout leaves the list, for those whose message gives no end.</summary>
    private static DiscordPost WithEnd(string kind, DiscordPost post) =>
        post.Ends is not null ? post
        : kind == "Essaim" ? post with { Ends = post.At + SwarmLasts }
        : kind == "Phéno" || CalloutFrench.IsPheno(post.Title) ? post with { Ends = post.At + PhenoLasts }
        : post;
    private readonly System.Windows.Threading.DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(30) };
    private readonly System.Windows.Threading.DispatcherTimer _minute = new() { Interval = TimeSpan.FromMinutes(1) };
    private DiscordChannelReader? _reader;
    private string _token = string.Empty;
    private bool _reading;

    /// <summary>Set by a 429: no read before this time, as Discord asks.</summary>
    private DateTimeOffset _pausedUntil = DateTimeOffset.MinValue;

    public SwarmsViewModel()
    {
        _clock.Tick += async (_, _) => await ReadAsync().ConfigureAwait(true);
        _minute.Tick += (_, _) =>
        {
            foreach (var call in Calls)
            {
                call.Tick();
            }

            DropOver();
        };
        Load();
        NotificationSound.Volume = Volume / 100.0;
        PublishSound();
    }

    /// <summary>Newest first, the last 60 kept.</summary>
    public ObservableCollection<SwarmCall> Calls { get; } = [];

    public bool HasCalls => Calls.Count > 0;

    [ObservableProperty]
    private string _swarmChannel = string.Empty;

    [ObservableProperty]
    private string _alphaChannel = string.Empty;

    [ObservableProperty]
    private string _phenoChannel = string.Empty;

    // ---- Which channels are shown (2026-11-27) ---------------------------
    // Unticked, a channel is no longer read: its callouts leave the list,
    // and neither notice nor sound comes for it. Its id stays saved.

    [ObservableProperty]
    private bool _showSwarms = true;

    [ObservableProperty]
    private bool _showAlphas = true;

    [ObservableProperty]
    private bool _showPhenos = true;

    partial void OnShowSwarmsChanged(bool value) => ShownChanged("Essaim", SwarmChannel);

    partial void OnShowAlphasChanged(bool value) => ShownChanged("Alpha", AlphaChannel);

    partial void OnShowPhenosChanged(bool value) => ShownChanged("Phéno", PhenoChannel);

    private void ShownChanged(string kind, string channel)
    {
        // Read again from scratch when ticked back: the first read only fills
        // the list, so what came while it was unticked does not ring at once.
        if (ulong.TryParse(channel.Trim(), out var id))
        {
            _last.Remove(id);
        }

        foreach (var call in Calls.Where(c => c.Kind == kind).ToList())
        {
            Calls.Remove(call);
        }

        Save();
        _ = RefreshAsync();
    }

    private bool IsShown(string kind) => kind switch
    {
        "Essaim" => ShowSwarms,
        "Alpha" => ShowAlphas,
        _ => ShowPhenos,
    };

    /// <summary>Typed into the box only when changing it; the stored key is never shown back.</summary>
    [ObservableProperty]
    private string _newToken = string.Empty;

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    private string _status = string.Empty;

    [ObservableProperty]
    private bool _soundOn = true;

    /// <summary>New callouts since the tab was last looked at: the red badge.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUnseen))]
    private int _unseen;

    public bool HasUnseen => Unseen > 0;

    public bool IsConfigured => _token.Length > 0 && Channels(onlyShown: false).Any();

    public bool ShowsSetup => IsEditing || !IsConfigured;

    public bool ShowsList => !ShowsSetup;

    public bool HasToken => _token.Length > 0;

    partial void OnIsEditingChanged(bool value) => Notify();

    partial void OnSoundOnChanged(bool value) => Save();

    // ---- The notification's sound (2026-11-25) --------------------------

    /// <summary>The sounds offered: Windows' own, or a file of the player's.</summary>
    /// <remarks>
    /// Exclamation, Bip and Question sounded just like Astérisque on most PCs, and
    /// went (2026-11-25). Windows' own notification sounds, from its Media folder,
    /// came in their place: only those found on this PC are offered.
    /// </remarks>
    public IReadOnlyList<string> SoundChoices { get; } =
    [
        "Astérisque",
        "Alerte",
        .. WindowsSounds.Where(s => File.Exists(MediaFile(s.Value))).Select(s => s.Key),
        "Mon fichier",
    ];

    private static readonly Dictionary<string, string> WindowsSounds = new(StringComparer.Ordinal)
    {
        ["Notification"] = "Windows Notify System Generic.wav",
        ["Message"] = "Windows Notify Messaging.wav",
        ["E-mail"] = "Windows Notify Email.wav",
        ["Calendrier"] = "Windows Notify Calendar.wav",
        ["Ding"] = "ding.wav",
        ["Carillon"] = "chimes.wav",
        ["Tada"] = "tada.wav",
        ["Réveil"] = "Alarm01.wav",
    };

    private static string MediaFile(string name) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media", name);

    [ObservableProperty]
    private string _soundChoice = "Astérisque";

    /// <summary>The player's own sound, a .wav or .mp3 file, when "Mon fichier" is chosen.</summary>
    [ObservableProperty]
    private string _soundFile = string.Empty;

    public bool UsesFile => SoundChoice == "Mon fichier";

    /// <summary>"son.mp3", or what to do while no file is chosen.</summary>
    public string SoundFileName => SoundFile.Length > 0 ? Path.GetFileName(SoundFile) : "Aucun fichier choisi";

    partial void OnSoundChoiceChanged(string value)
    {
        OnPropertyChanged(nameof(UsesFile));
        PublishSound();
        Save();
    }

    partial void OnSoundFileChanged(string value)
    {
        OnPropertyChanged(nameof(SoundFileName));
        PublishSound();
        Save();
    }

    [RelayCommand]
    private void TestSound() => PlaySound();

    private void PlaySound()
    {
        PublishSound();
        NotificationSound.PlayChosen();
    }

    /// <summary>
    /// Hands the chosen sound to <see cref="NotificationSound"/>, so the
    /// berries ring with it too, not only the Event.
    /// </summary>
    private void PublishSound()
    {
        var file = SoundChoice == "Mon fichier" ? SoundFile
            : WindowsSounds.TryGetValue(SoundChoice, out var media) ? MediaFile(media)
            : null;

        NotificationSound.Choose(file is not null && File.Exists(file) ? file : null, alert: SoundChoice == "Alerte");
    }

    /// <summary>The notifications' volume, from 0 to 100: the Event's sound and the berries'.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VolumeLabel))]
    private int _volume = 100;

    public string VolumeLabel => Volume + " %";

    partial void OnVolumeChanged(int value)
    {
        NotificationSound.Volume = value / 100.0;
        Save();
    }

    /// <summary>The tab opened: what came is seen.</summary>
    public void MarkSeen() => Unseen = 0;

    /// <summary>One notice put away with a right click: one callout fewer on the badge.</summary>
    public void MarkOneSeen() => Unseen = Math.Max(0, Unseen - 1);

    /// <summary>
    /// A new callout, for a notice on screen: its kind ("Essaim"), then
    /// "Morphéo · Route 210 · Sinnoh". Raised once per callout, after the
    /// twins are merged, never on the first read.
    /// </summary>
    public event Action<string, string>? CalloutArrived;

    /// <summary>Places already said to have no French name, so each is said once a session.</summary>
    private readonly HashSet<string> _untranslated = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// A place the translator does not know yet goes to the log, once: the
    /// player sends those lines, and their French names are added.
    /// </summary>
    private void NoteUntranslated(DiscordPost post)
    {
        if (CalloutFrench.UntranslatedPlace(post.Title) is { } place && _untranslated.Add(place))
        {
            Log.Information("Lieu à traduire : {Place}", place);
        }
    }

    /// <summary>Starts reading when everything is set: at launch, and after saving.</summary>
    public void Start()
    {
        _reader?.Dispose();
        _reader = null;
        _clock.Stop();

        if (!IsConfigured)
        {
            Status = "À régler : la clé du bot et au moins un salon.";
            return;
        }

        _reader = new DiscordChannelReader(_token);
        _clock.Start();
        _minute.Start();
        _ = ReadAsync();
        _ = ReadServerNameAsync(_reader);
    }

    /// <summary>The Discord server the channels are on, by name, for the settings' text.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SetupText))]
    private string _serverName = string.Empty;

    /// <summary>What the settings say Knfx-Hub reads: the server by its name once known.</summary>
    public string SetupText => ServerName.Length > 0
        ? $"Annonces d'Alphapedia du serveur Discord « {ServerName} »."
        : "Annonces d'Alphapedia.";

    private async Task ReadServerNameAsync(DiscordChannelReader reader)
    {
        foreach (var (channel, _) in Channels(onlyShown: false))
        {
            if (await reader.ServerNameAsync(channel, CancellationToken.None).ConfigureAwait(true) is { } name)
            {
                ServerName = name;
                return;
            }
        }
    }

    /// <summary>The small round arrow: read the channels now, without waiting for the 30 s.</summary>
    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (_reader is null)
        {
            Start();
            return;
        }

        Status = "Lecture…";
        await ReadAsync().ConfigureAwait(true);
    }

    [RelayCommand]
    private void Edit() => IsEditing = true;

    [RelayCommand]
    private void SaveSettings()
    {
        if (NewToken.Trim().Length > 0)
        {
            _token = NewToken.Trim();
            NewToken = string.Empty;
        }

        SwarmChannel = SwarmChannel.Trim();
        AlphaChannel = AlphaChannel.Trim();
        PhenoChannel = PhenoChannel.Trim();
        _last.Clear();
        Calls.Clear();
        Save();
        IsEditing = false;
        ChangingToken = false;
        Notify();
        Start();
    }

    [RelayCommand]
    private void CancelEdit()
    {
        NewToken = string.Empty;
        IsEditing = false;
        ChangingToken = false;
    }

    /// <summary>True once "Changer la clé" is clicked: the box to paste a new key shows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsTokenBox))]
    private bool _changingToken;

    /// <summary>The key's box only when there is none yet, or to change it: a saved key stays out of sight.</summary>
    public bool ShowsTokenBox => !HasToken || ChangingToken;

    [RelayCommand]
    private void ChangeToken() => ChangingToken = true;

    /// <param name="onlyShown">False to count the channels unticked in the settings too.</param>
    private IEnumerable<(ulong Id, string Kind)> Channels(bool onlyShown = true)
    {
        foreach (var (text, kind) in new[] { (SwarmChannel, "Essaim"), (AlphaChannel, "Alpha"), (PhenoChannel, "Phéno") })
        {
            if (ulong.TryParse(text.Trim(), out var id) && id > 0 && (!onlyShown || IsShown(kind)))
            {
                yield return (id, kind);
            }
        }
    }

    private async Task ReadAsync()
    {
        if (_reader is not { } reader || _reading)
        {
            return;
        }

        if (DateTimeOffset.UtcNow < _pausedUntil)
        {
            var wait = (int)Math.Ceiling((_pausedUntil - DateTimeOffset.UtcNow).TotalSeconds);
            Status = $"Discord demande de ralentir, nouvel essai dans {Math.Max(1, wait)} s.";
            return;
        }

        _reading = true;

        try
        {
            // The new callouts of this read, counted only once the twins are
            // merged and those already over left out: a callout posted twice
            // (a short line and a card) sounds and counts once.
            HashSet<ulong> added = [];
            List<string> trouble = [];

            // The callouts already on screen before this read. A message for one
            // of them (the card that follows a short line, 30 s later) takes its
            // place without sounding again.
            var shown = Calls.Select(c => (c.Kind, c.Title)).ToHashSet();

            foreach (var (channel, kind) in Channels())
            {
                try
                {
                    var first = !_last.ContainsKey(channel);

                    // The latest messages each time, not only the new ones: Alphapedia
                    // edits its posts (the despawn time), and the edits must come through.
                    var read = await reader.ReadAsync(channel, null, CancellationToken.None).ConfigureAwait(true);

                    // The settings were saved meanwhile: this reader and its channels are no longer the ones in use.
                    if (!ReferenceEquals(reader, _reader))
                    {
                        return;
                    }

                    var posts = read.Select(p => WithEnd(kind, p)).ToList();
                    _last[channel] = posts.Count > 0 ? posts[^1].Id : null;
                    KeepRaw(kind, reader.LastRaw);

                    // A message the bot deleted (its callout over) goes too.
                    if (posts.Count > 0)
                    {
                        var oldest = posts[0].Id;
                        var still = posts.Select(p => p.Id).ToHashSet();

                        foreach (var deleted in Calls.Where(c => c.Kind == kind && c.Post.Id >= oldest && !still.Contains(c.Post.Id)).ToList())
                        {
                            Calls.Remove(deleted);
                        }
                    }

                    foreach (var post in posts)
                    {
                        var known = Calls.FirstOrDefault(c => c.Post.Id == post.Id);

                        if (known is not null)
                        {
                            if (known.Post != post)
                            {
                                Calls[Calls.IndexOf(known)] = new SwarmCall(kind, post);
                            }

                            continue;
                        }

                        if (!_gone.Contains(post.Id))
                        {
                            NoteUntranslated(post);
                            Calls.Insert(0, new SwarmCall(kind, post));

                            // The first read only fills the list: no sound for what was already there.
                            if (!first)
                            {
                                added.Add(post.Id);
                            }
                        }
                    }
                }
                catch (DiscordSlowDownException slow)
                {
                    // The other channels would get the same answer: wait as asked.
                    _pausedUntil = DateTimeOffset.UtcNow + slow.RetryAfter;
                    trouble.Add(slow.Message);
                    break;
                }
                catch (ObjectDisposedException)
                {
                    // The reader was replaced while it read (settings saved): the new one takes over.
                    return;
                }
                catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException or JsonException)
                {
                    trouble.Add(kind + " : " + (ex is InvalidOperationException ? ex.Message : "Discord injoignable, nouvel essai dans 30 s."));
                }
            }

            // The same callout posted twice (a short line and a card): one kept, with the end time either gives.
            foreach (var twins in Calls.GroupBy(c => (c.Kind, c.Title)).Where(g => g.Count() > 1).ToList())
            {
                var ends = twins.Max(c => c.Post.Ends);
                var kept = twins.OrderBy(c => c.Post.Ends is null).ThenByDescending(c => c.Post.Id).First();

                foreach (var twin in twins)
                {
                    _gone.Add(twin.Post.Id);
                    Calls.Remove(twin);
                }

                _gone.Remove(kept.Post.Id);
                Calls.Add(kept.Post.Ends == ends ? kept : new SwarmCall(kept.Kind, kept.Post with { Ends = ends }));
            }

            // Newest first across the three channels, at most 60, those gone from the game left out.
            foreach (var over in Calls.Where(c => c.IsOver))
            {
                _gone.Add(over.Post.Id);
            }

            var ordered = Calls.Where(c => !c.IsOver).OrderByDescending(c => c.Post.Id).Take(60).ToList();
            Calls.Clear();

            foreach (var call in ordered)
            {
                Calls.Add(call);
            }

            OnPropertyChanged(nameof(HasCalls));

            var news = ordered.Where(c => added.Contains(c.Post.Id) && !shown.Contains((c.Kind, c.Title))).ToList();
            var fresh = news.Count;

            if (fresh > 0)
            {
                Unseen += fresh;

                // Oldest first, so the newest ends at the bottom of the stack, as the berries' do.
                foreach (var call in Enumerable.Reverse(news))
                {
                    CalloutArrived?.Invoke(call.Kind, call.HasWhere ? call.Pokemon + " · " + call.Where : call.Pokemon);
                }

                if (SoundOn)
                {
                    // Said in the log, so a sound heard can be traced to its callout.
                    Log.Information(
                        "Son Event : {Count} nouvelle(s) annonce(s), {Titles}.",
                        fresh,
                        string.Join(" | ", news.Select(c => c.Kind + " " + c.Title)));
                    PlaySound();
                }
            }

            Status = trouble.Count > 0 ? string.Join("\n", trouble) : $"À jour ({DateTime.Now:HH:mm})";
        }
        finally
        {
            _reading = false;
        }
    }

    /// <summary>Discord's last answer for a channel, in the settings folder, to look at when a callout is read wrong.</summary>
    private static void KeepRaw(string kind, string raw)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Path.Combine(Folder, "event-" + kind.ToLowerInvariant() + ".json"), raw);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Only an aid; the list works without it.
        }
    }

    /// <summary>Takes off what has despawned, once its time is past.</summary>
    private void DropOver()
    {
        foreach (var call in Calls.Where(c => c.IsOver).ToList())
        {
            _gone.Add(call.Post.Id);
            Calls.Remove(call);
        }

        OnPropertyChanged(nameof(HasCalls));
    }

    private void Notify()
    {
        OnPropertyChanged(nameof(IsConfigured));
        OnPropertyChanged(nameof(ShowsSetup));
        OnPropertyChanged(nameof(ShowsList));
        OnPropertyChanged(nameof(HasToken));
        OnPropertyChanged(nameof(ShowsTokenBox));
    }

    private sealed class Stored
    {
        public string Token { get; set; } = string.Empty;

        public string Swarm { get; set; } = string.Empty;

        public string Alpha { get; set; } = string.Empty;

        public string Pheno { get; set; } = string.Empty;

        public bool Sound { get; set; } = true;

        public string SoundName { get; set; } = "Astérisque";

        public string SoundFile { get; set; } = string.Empty;

        public int Volume { get; set; } = 100;

        public bool ShowSwarms { get; set; } = true;

        public bool ShowAlphas { get; set; } = true;

        public bool ShowPhenos { get; set; } = true;
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(SettingsFile))
            {
                return;
            }

            var stored = JsonSerializer.Deserialize<Stored>(File.ReadAllText(SettingsFile)) ?? new Stored();
            _token = stored.Token.Length == 0 ? string.Empty
                : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(stored.Token), null, DataProtectionScope.CurrentUser));
            // The fields, not the properties: loading must not save again
            // nor read the channels before everything is in place.
#pragma warning disable MVVMTK0034
            _swarmChannel = stored.Swarm;
            _alphaChannel = stored.Alpha;
            _phenoChannel = stored.Pheno;
            _soundOn = stored.Sound;
            _soundChoice = SoundChoices.Contains(stored.SoundName) ? stored.SoundName : "Astérisque";
            _soundFile = stored.SoundFile;
            _volume = Math.Clamp(stored.Volume, 0, 100);
            _showSwarms = stored.ShowSwarms;
            _showAlphas = stored.ShowAlphas;
            _showPhenos = stored.ShowPhenos;
#pragma warning restore MVVMTK0034
        }
        catch (Exception ex) when (ex is IOException or JsonException or CryptographicException or FormatException or UnauthorizedAccessException)
        {
            // Unreadable (another Windows account, a damaged file): set again from the tab.
            _token = string.Empty;
        }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var stored = new Stored
            {
                Token = _token.Length == 0 ? string.Empty
                    : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(_token), null, DataProtectionScope.CurrentUser)),
                Swarm = SwarmChannel,
                Alpha = AlphaChannel,
                Pheno = PhenoChannel,
                Sound = SoundOn,
                SoundName = SoundChoice,
                SoundFile = SoundFile,
                Volume = Volume,
                ShowSwarms = ShowSwarms,
                ShowAlphas = ShowAlphas,
                ShowPhenos = ShowPhenos,
            };
            File.WriteAllText(SettingsFile, JsonSerializer.Serialize(stored));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException)
        {
            Status = "Réglages non enregistrés : " + ex.Message;
        }
    }

    public void Dispose()
    {
        _clock.Stop();
        _minute.Stop();
        _reader?.Dispose();
    }
}
