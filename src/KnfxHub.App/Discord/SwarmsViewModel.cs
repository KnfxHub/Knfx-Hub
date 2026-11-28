using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KnfxHub.Core.Discord;
using Serilog;

namespace KnfxHub.App.Discord;

/// <summary>A callout read from pokemmotools.org: a swarm or an alpha.</summary>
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
/// The Event tab: the swarms and alphas of pokemmotools.org, read every 30 s
/// from its public ntfy topics, with a notice and a sound for each new one.
/// No bot and no key since 2026-11-28: every player gets them as they are.
/// </summary>
public sealed partial class SwarmsViewModel : ObservableObject, IDisposable
{
    private static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KnfxHub");
    private static readonly string SettingsFile = Path.Combine(Folder, "essaims.json");

    /// <summary>The topics read at least once: the first read only fills the list, without sound.</summary>
    private readonly HashSet<string> _readOnce = new(StringComparer.Ordinal);

    /// <summary>Callouts already taken off once over: not brought back by the next read.</summary>
    private readonly HashSet<ulong> _gone = [];

    /// <summary>A swarm lasts about 18 min (2026-11-25); its message gives no end, so it is counted from the post.</summary>
    private static readonly TimeSpan SwarmLasts = TimeSpan.FromMinutes(18);

    /// <summary>When a callout leaves the list, for those whose message gives no end.</summary>
    private static DiscordPost WithEnd(string kind, DiscordPost post) =>
        post.Ends is not null ? post
        : kind == "Essaim" ? post with { Ends = post.At + SwarmLasts }
        : post;
    private readonly System.Windows.Threading.DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(30) };
    private readonly System.Windows.Threading.DispatcherTimer _minute = new() { Interval = TimeSpan.FromMinutes(1) };
    private NtfyFeed? _reader;
    private bool _reading;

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

    // ---- What is shown (2026-11-27) ---------------------------------------
    // Unticked, a kind is no longer read: its callouts leave the list, and
    // neither notice nor sound comes for it. The phenos went on 2026-11-28,
    // with the Discord bot: pokemmotools.org has no topic for them.

    [ObservableProperty]
    private bool _showSwarms = true;

    [ObservableProperty]
    private bool _showAlphas = true;

    partial void OnShowSwarmsChanged(bool value) => ShownChanged("Essaim");

    partial void OnShowAlphasChanged(bool value) => ShownChanged("Alpha");

    private void ShownChanged(string kind)
    {
        // Read again from scratch when ticked back: the first read only fills
        // the list, so what came while it was unticked does not ring at once.
        _readOnce.Remove(kind);

        foreach (var call in Calls.Where(c => c.Kind == kind).ToList())
        {
            Calls.Remove(call);
        }

        Save();
        _ = RefreshAsync();
    }

    /// <summary>The two topics, and the kind each one's pings are.</summary>
    private IEnumerable<(string Topic, string Kind)> Topics()
    {
        if (ShowSwarms)
        {
            yield return (NtfyFeed.SwarmTopic, "Essaim");
        }

        if (ShowAlphas)
        {
            yield return (NtfyFeed.AlphaTopic, "Alpha");
        }
    }

    [ObservableProperty]
    private string _status = string.Empty;

    [ObservableProperty]
    private bool _soundOn = true;

    /// <summary>New callouts since the tab was last looked at: the red badge.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUnseen))]
    private int _unseen;

    public bool HasUnseen => Unseen > 0;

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
        _reader = new NtfyFeed();
        _clock.Start();
        _minute.Start();
        _ = ReadAsync();
    }

    /// <summary>Where the callouts come from, said under the list's title.</summary>
    public string SetupText => "Annonces de pokemmotools.org.";

    /// <summary>The small round arrow: read now, without waiting for the 30 s.</summary>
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

    private async Task ReadAsync()
    {
        if (_reader is not { } reader || _reading)
        {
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

            foreach (var (topic, kind) in Topics())
            {
                try
                {
                    var first = _readOnce.Add(kind);

                    var read = await reader.ReadAsync(topic, kind, CancellationToken.None).ConfigureAwait(true);

                    // Restarted meanwhile: this reader is no longer the one in use.
                    if (!ReferenceEquals(reader, _reader))
                    {
                        return;
                    }

                    var posts = read.Select(p => WithEnd(kind, p)).ToList();
                    KeepRaw(kind, reader.LastRaw);

                    // Every ping of the last two hours comes back at each read,
                    // longer than any callout lasts: one shown and no longer
                    // there was taken back by the site (2026-11-29).
                    // An empty answer is not trusted: a server hiccup would
                    // otherwise wipe the list for good.
                    var still = posts.Select(p => p.Id).ToHashSet();

                    foreach (var withdrawn in Calls.Where(c => c.Kind == kind && still.Count > 0 && !still.Contains(c.Post.Id)).ToList())
                    {
                        _gone.Add(withdrawn.Post.Id);
                        Calls.Remove(withdrawn);
                    }

                    foreach (var post in posts)
                    {
                        if (Calls.Any(c => c.Post.Id == post.Id) || _gone.Contains(post.Id))
                        {
                            continue;
                        }

                        NoteUntranslated(post);
                        Calls.Insert(0, new SwarmCall(kind, post));

                        // The first read only fills the list: no sound for what was already there.
                        if (!first)
                        {
                            added.Add(post.Id);
                        }
                    }
                }
                catch (ObjectDisposedException)
                {
                    // The reader was replaced while it read: the new one takes over.
                    return;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
                {
                    // Read again on the next round, as if never read.
                    _readOnce.Remove(kind);
                    trouble.Add(kind + " : pokemmotools.org injoignable, nouvel essai dans 30 s.");
                }
            }

            // One alpha at a time in the game: a second ping is the site
            // correcting the first, so the newest stays (2026-11-29). Two
            // were shown together, one of them a ping the site took back.
            foreach (var replaced in Calls.Where(c => c.Kind == "Alpha").OrderByDescending(c => c.Post.Id).Skip(1).ToList())
            {
                _gone.Add(replaced.Post.Id);
                Calls.Remove(replaced);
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

            // Newest first across the two topics, at most 60, those gone from the game left out.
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

    /// <summary>The server's last answer for a topic, in the settings folder, to look at when a callout is read wrong.</summary>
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

    private sealed class Stored
    {
        public bool Sound { get; set; } = true;

        public string SoundName { get; set; } = "Astérisque";

        public string SoundFile { get; set; } = string.Empty;

        public int Volume { get; set; } = 100;

        public bool ShowSwarms { get; set; } = true;

        public bool ShowAlphas { get; set; } = true;
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(SettingsFile))
            {
                return;
            }

            var text = File.ReadAllText(SettingsFile);
            var stored = JsonSerializer.Deserialize<Stored>(text) ?? new Stored();
            // The fields, not the properties: loading must not save again
            // nor read before everything is in place.
#pragma warning disable MVVMTK0034
            _soundOn = stored.Sound;
            _soundChoice = SoundChoices.Contains(stored.SoundName) ? stored.SoundName : "Astérisque";
            _soundFile = stored.SoundFile;
            _volume = Math.Clamp(stored.Volume, 0, 100);
            _showSwarms = stored.ShowSwarms;
            _showAlphas = stored.ShowAlphas;
#pragma warning restore MVVMTK0034

            // The Discord bot's key and channels, from before 2026-11-28: no
            // longer used, so written over at once rather than left on disk.
            if (text.Contains("\"Token\"", StringComparison.Ordinal))
            {
                Save();
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // Unreadable (a damaged file): the defaults, set again from the settings.
            Status = "Réglages de l'Event illisibles : " + ex.Message;
        }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var stored = new Stored
            {
                Sound = SoundOn,
                SoundName = SoundChoice,
                SoundFile = SoundFile,
                Volume = Volume,
                ShowSwarms = ShowSwarms,
                ShowAlphas = ShowAlphas,
            };
            File.WriteAllText(SettingsFile, JsonSerializer.Serialize(stored));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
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
