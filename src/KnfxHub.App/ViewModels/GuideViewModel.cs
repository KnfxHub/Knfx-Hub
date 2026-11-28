using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KnfxHub.Core.Guides;

namespace KnfxHub.App.ViewModels;

/// <summary>
/// The Guide tab: the run, region by region, each arena ticked once done so
/// the next one stands out. What is ticked is kept across launches.
/// </summary>
public sealed partial class GuideViewModel : ObservableObject
{
    private readonly Func<List<string>, Task> _save;

    /// <summary>How long before the fight can be done again, or null for a run done once.</summary>
    private readonly TimeSpan? _cooldown;

    /// <summary>When everything was ticked, for a guide with a cooldown; null otherwise.</summary>
    private DateTimeOffset? _doneAt;

    /// <summary>
    /// The moment it was all done, kept among the ticked ids so the settings
    /// need nothing new: "fait-le:" then Unix seconds.
    /// </summary>
    private const string DoneAtPrefix = "fait-le:";

    public GuideViewModel(Guide guide, Func<List<string>, Task> save)
        : this(guide, null, save)
    {
    }

    public GuideViewModel(Guide guide, TimeSpan? cooldown, Func<List<string>, Task> save)
        : this(guide, cooldown, false, save)
    {
    }

    public GuideViewModel(Guide guide, TimeSpan? cooldown, bool stepped, Func<List<string>, Task> save)
    {
        _save = save;
        _cooldown = cooldown;
        Stepped = stepped;
        Title = guide.Title;
        // "> Équipe P2 : a, b, c" is a raid player's team, shown once that player is chosen.
        foreach (var line in guide.Requirements.Where(r => r.StartsWith(TeamPrefix, StringComparison.Ordinal)))
        {
            var colon = line.IndexOf(" : ", StringComparison.Ordinal);

            if (colon > TeamPrefix.Length)
            {
                _playerTeams[line[TeamPrefix.Length..colon].Trim()] =
                    [.. line[(colon + 3)..].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];
            }
        }

        // "> Ad à droite de Heatran : Maganon, Drattak = le Drattak ennemi":
        // the Ads a raid boss can bring, one button each; after "=", how the
        // notes name it in a sentence.
        foreach (var line in guide.Requirements.Where(IsAdLine))
        {
            var colon = line.IndexOf(" : ", StringComparison.Ordinal);

            // "> Ad gauche : …": the boss's left ally, when it too changes from run to run.
            if (line.StartsWith(LeftAdPrefix, StringComparison.Ordinal))
            {
                LeftAds = [.. line[(colon + 3)..].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];
                continue;
            }

            AdLabel = line[..colon].Trim();
            List<string> ads = [];

            foreach (var item in line[(colon + 3)..].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                var equal = item.IndexOf('=', StringComparison.Ordinal);
                var name = equal < 0 ? item : item[..equal].Trim();
                ads.Add(name);
                _adInSentence[name] = equal < 0 ? name : item[(equal + 1)..].Trim();
            }

            Ads = ads;
        }

        // "> Fiche Grolem : …": what a boss's ally holds and uses, to know it on sight.
        foreach (var line in guide.Requirements.Where(r => r.StartsWith(SheetPrefix, StringComparison.Ordinal)))
        {
            var colon = line.IndexOf(" : ", StringComparison.Ordinal);

            if (colon > SheetPrefix.Length)
            {
                _sheets.Add(new GuideAdSheet(line[SheetPrefix.Length..colon].Trim(), line[(colon + 3)..].Trim()));
            }
        }

        // "> ! text" is a line to stand out, in colour, under the others.
        Requirements = [.. guide.Requirements.Where(r => !r.StartsWith('!') && !r.StartsWith(TeamPrefix, StringComparison.Ordinal)
            && !IsAdLine(r) && !r.StartsWith(SheetPrefix, StringComparison.Ordinal))];
        Highlights = [.. guide.Requirements.Where(r => r.StartsWith('!')).Select(r => r[1..].Trim())];
        Team = string.Join(" · ", guide.Team);
        TeamMembers = [.. guide.Team.Select(name => new GuideTeamMember(name, PictureOf(name)))];

        foreach (var region in guide.Regions)
        {
            var steps = region.Steps.Select(s => new GuideStepViewModel(s, this)).ToList();
            Regions.Add(new GuideRegionViewModel(region.Name, steps));
        }

        Arenas = [.. Regions.SelectMany(r => r.Steps).Where(s => s.IsArena)];
        Refresh();
        RefreshCooldown();
    }

    public string Title { get; }

    public IReadOnlyList<string> Requirements { get; }

    /// <summary>Lines to stand out, such as "Toujours commencer avec Simiabraz !".</summary>
    public IReadOnlyList<string> Highlights { get; }

    public string Team { get; }

    /// <summary>The team one by one, each with the player's own picture when there is one.</summary>
    public IReadOnlyList<GuideTeamMember> TeamMembers { get; }

    /// <summary>False for a raid, whose players each bring their own: no "Équipe" line.</summary>
    public bool HasTeam => TeamMembers.Count > 0;

    /// <summary>
    /// The player's own pictures of Pokémon: %LOCALAPPDATA%\KnfxHub\pokemon,
    /// one PNG per Pokémon named after it, "Lugulabre.png". None is shipped.
    /// </summary>
    public static string PicturesFolder { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KnfxHub", "pokemon");

    /// <summary>"Motisma Chaleur.png", else "Motisma.png", else null.</summary>
    private static string? PictureOf(string name)
    {
        foreach (var candidate in new[] { name, name.Split(' ')[0] })
        {
            var path = System.IO.Path.Combine(PicturesFolder, candidate + ".png");

            if (System.IO.File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }

    public ObservableCollection<GuideRegionViewModel> Regions { get; } = [];

    private IReadOnlyList<GuideStepViewModel> Arenas { get; }

    /// <summary>"12 / 30 arènes", for the head of the tab.</summary>
    [ObservableProperty]
    private string _progress = string.Empty;

    /// <summary>Between 0 and 100, for the bar.</summary>
    [ObservableProperty]
    private double _progressPercent;

    /// <summary>
    /// One fight among several possible ones (Red's five teams): a button
    /// per card, and only the card chosen shows.
    /// </summary>
    public bool HasChoices => _cooldown is not null && Arenas.Count > 1;

    /// <summary>How many fight cards the guide has.</summary>
    internal int CardCount => Arenas.Count;

    private const string TeamPrefix = "Équipe ";

    // ---- The raid boss's Ad, chosen at the start ----------------------


    private const string SheetPrefix = "Fiche ";

    private readonly List<GuideAdSheet> _sheets = [];

    /// <summary>
    /// The allies' sheets: all of them while no Ad is chosen, to tell which
    /// one came; then only the chosen one and those always there.
    /// </summary>
    public IReadOnlyList<GuideAdSheet> AdSheets => ChosenAd is null ? [] : [.. _sheets.Where(s => s.Name == ChosenAd || (!Ads.Contains(s.Name) && !LeftAds.Contains(s.Name)))];

    public bool HasAdSheets => AdSheets.Count > 0;

    /// <summary>The enemy row shows: a raid with sheets, an Ad to choose or not.</summary>
    public bool HasSheets => _sheets.Count > 0;

    /// <summary>Under the dropdown: what to do while nothing is chosen, then just "Ad".</summary>
    public string AdRole => ChosenAd is null ? "Choisis l'Ad que tu vois" : "Ad";

    /// <summary>The allies always there (Chartor), shown when pointing at the question.</summary>
    public IReadOnlyList<GuideAdSheet> AlwaysSheets => [.. _sheets.Where(s => !Ads.Contains(s.Name) && !LeftAds.Contains(s.Name))
        .Select(s => s with { IsBoss = Title.StartsWith(s.Name, StringComparison.Ordinal) })];

    /// <summary>The chosen Ad's sheet, shown when pointing at the dropdown; none while nothing is chosen.</summary>
    public string? ChosenSheet => _sheets.FirstOrDefault(s => s.Name == ChosenAd)?.Tip;

    private IReadOnlyList<GuideAdOption>? _adOptions;

    /// <summary>
    /// The dropdown's lines: "Choisir l'Ad…" to show every case, then each Ad
    /// with its sheet, to tell them apart in the list itself.
    /// </summary>
    public IReadOnlyList<GuideAdOption> AdOptions => _adOptions ??=
    [
        new GuideAdOption(null, "Choisir l'Ad…", string.Empty),
        .. Ads.Select(a => new GuideAdOption(a, a, _sheets.FirstOrDefault(s => s.Name == a)?.Tip ?? string.Empty)),
    ];

    /// <summary>The dropdown's choice: an Ad, or the first line for none.</summary>
    public GuideAdOption SelectedAdOption
    {
        get => AdOptions.FirstOrDefault(o => o.Name == ChosenAd) ?? AdOptions[0];
        set
        {
            if (value is not null && value.Name != ChosenAd)
            {
                SetAd(value.Name);
                Changed();
            }
        }
    }

    // ---- The ally on the boss's left, when it too changes ---------------

    private const string LeftAdPrefix = "Ad gauche ";

    /// <summary>The allies that can stand on the boss's left; empty when it is always the same one.</summary>
    public IReadOnlyList<string> LeftAds { get; } = [];

    public bool HasLeftAds => LeftAds.Count > 0;

    /// <summary>The left ally seen at the start of this run, or null while none is chosen.</summary>
    public string? ChosenLeftAd { get; private set; }

    private IReadOnlyList<GuideAdOption>? _leftAdOptions;

    /// <summary>The left dropdown's lines, as for the right one.</summary>
    public IReadOnlyList<GuideAdOption> LeftAdOptions => _leftAdOptions ??=
    [
        new GuideAdOption(null, "Choisir l'Ad…", string.Empty),
        .. LeftAds.Select(a => new GuideAdOption(a, a, _sheets.FirstOrDefault(s => s.Name == a)?.Tip ?? string.Empty)),
    ];

    public GuideAdOption SelectedLeftAdOption
    {
        get => LeftAdOptions.FirstOrDefault(o => o.Name == ChosenLeftAd) ?? LeftAdOptions[0];
        set
        {
            if (value is not null && value.Name != ChosenLeftAd)
            {
                SetLeftAd(value.Name);
                Changed();
            }
        }
    }

    /// <summary>The chosen left ally's sheet, shown when pointing at its dropdown.</summary>
    public string? ChosenLeftSheet => _sheets.FirstOrDefault(s => s.Name == ChosenLeftAd)?.Tip;

    private void SetLeftAd(string? ad)
    {
        ChosenLeftAd = ad;
        OnPropertyChanged(nameof(ChosenLeftAd));
        OnPropertyChanged(nameof(SelectedLeftAdOption));
        OnPropertyChanged(nameof(ChosenLeftSheet));
    }

    private static bool IsAdLine(string line) => line.StartsWith("Ad ", StringComparison.Ordinal) && line.Contains(" : ", StringComparison.Ordinal);

    private readonly Dictionary<string, string> _adInSentence = new(StringComparer.Ordinal);

    /// <summary>"Ad à droite de Heatran": over the Ads' buttons.</summary>
    public string AdLabel { get; } = string.Empty;

    /// <summary>The Ads the boss can bring, one button each.</summary>
    public IReadOnlyList<string> Ads { get; } = [];

    public bool HasAds => Ads.Count > 0;

    /// <summary>The Ad seen at the start of this run, or null while none is chosen.</summary>
    public string? ChosenAd { get; private set; }

    public IReadOnlyList<GuidePlayerButton> AdButtons => [.. Ads.Select(a => new GuidePlayerButton(a, a == ChosenAd, []))];

    /// <summary>An Ad's button: shows only what to do against it; a second click shows them all again.</summary>
    [RelayCommand]
    private void ChooseAd(string? ad)
    {
        SetAd(ad is null || ad == ChosenAd ? null : ad);
        Changed();
    }

    private void SetAd(string? ad)
    {
        // Forgetting the Ad (won, back, restart) forgets the left one too.
        if (ad is null && ChosenLeftAd is not null)
        {
            SetLeftAd(null);
        }

        ChosenAd = ad;
        OnPropertyChanged(nameof(ChosenAd));
        OnPropertyChanged(nameof(AdButtons));
        OnPropertyChanged(nameof(AdSheets));
        OnPropertyChanged(nameof(HasAdSheets));
        OnPropertyChanged(nameof(SelectedAdOption));
        OnPropertyChanged(nameof(ChosenSheet));
        OnPropertyChanged(nameof(AdRole));

        foreach (var step in Regions.SelectMany(r => r.Steps))
        {
            step.PlayerChanged();
        }
    }

    /// <summary>
    /// A note or cell, its Ad parts settled: "{{all ~ Maganon: a ~ Drattak: b}}"
    /// keeps the chosen Ad's text, or the first when none is chosen, and
    /// "@Ad" names the Ad, or "l'Ad".
    /// </summary>
    internal string WithAd(string text)
    {
        if (!HasAds)
        {
            return text;
        }

        var start = text.IndexOf("{{", StringComparison.Ordinal);

        while (start >= 0)
        {
            var end = text.IndexOf("}}", start, StringComparison.Ordinal);

            if (end < 0)
            {
                break;
            }

            var parts = text[(start + 2)..end].Split(" ~ ");
            var kept = parts[0];

            if (ChosenAd is { } ad)
            {
                foreach (var part in parts.Skip(1))
                {
                    var colon = part.IndexOf(':', StringComparison.Ordinal);

                    // "Maganon, Dracaufeu: …": one text for several Ads.
                    if (colon > 0 && part[..colon].Split(',', StringSplitOptions.TrimEntries).Contains(ad))
                    {
                        kept = part[(colon + 1)..].Trim();
                    }
                }
            }

            text = text[..start] + kept + text[(end + 2)..];
            start = text.IndexOf("{{", start + kept.Length, StringComparison.Ordinal);
        }

        var name = ChosenAd is { } chosen && _adInSentence.TryGetValue(chosen, out var said) ? said : "l'Ad";
        return text.Replace("@Ad", name, StringComparison.Ordinal).Replace("  ", " ", StringComparison.Ordinal).TrimEnd();
    }

    private readonly Dictionary<string, List<string>> _playerTeams = new(StringComparer.Ordinal);

    /// <summary>The teams the chosen players bring to this raid, names only, one frame each.</summary>
    public IReadOnlyList<GuidePlayerTeam> MyTeams => [.. MyPlayers
        .Where(_playerTeams.ContainsKey)
        .Select(p => new GuidePlayerTeam(p, _playerTeams[p]))];

    public bool HasMyTeams => MyTeams.Count > 0;

    /// <summary>Every player's team, chosen or not: the window is sized to the longest.</summary>
    public IReadOnlyList<GuidePlayerTeam> AllTeams => [.. Players.Where(_playerTeams.ContainsKey).Select(p => new GuidePlayerTeam(p, _playerTeams[p]))];

    /// <summary>The players this app follows in the raids, "P1" to "P4": none, one or several.</summary>
    public IReadOnlyList<string> MyPlayers { get; private set; } = [];

    /// <summary>The four buttons, each knowing whether it is on.</summary>
    public IReadOnlyList<GuidePlayerButton> PlayerButtons => [.. Players.Select(p => new GuidePlayerButton(p, MyPlayers.Contains(p), _playerTeams.TryGetValue(p, out var team) ? team : []))];

    internal bool IsMine(string player) => MyPlayers.Contains(player);

    /// <summary>True for a raid: the "Je joue" buttons show.</summary>
    public bool HasPlayers => Regions.SelectMany(r => r.Steps).Any(s => s.IsStepped);

    /// <summary>
    /// Where a raid takes place, "Mont Abrupt ( Sinnoh )", shown beside its
    /// title rather than as a heading of its own; empty otherwise.
    /// </summary>
    public string Place => HasPlayers && Regions.Count == 1 ? Regions[0].Name : string.Empty;

    public bool HasPlace => Place.Length > 0;

    /// <summary>"  ·  Mont Abrupt ( Sinnoh )" after the title, or nothing.</summary>
    public string PlaceText => HasPlace ? "  ·  " + Place : string.Empty;

    /// <summary>No region headings: one fight to choose among several, or a raid with its place in the title.</summary>
    public bool HidesRegionNames => HasChoices || HasPlace;

    /// <summary>The players to choose from: the raid's columns.</summary>
    public IReadOnlyList<string> Players => Regions.SelectMany(r => r.Steps).FirstOrDefault(s => s.IsStepped)?.Columns ?? [];

    internal void SetPlayers(IReadOnlyList<string> players)
    {
        MyPlayers = [.. players];
        OnPropertyChanged(nameof(MyPlayers));
        OnPropertyChanged(nameof(PlayerButtons));
        OnPropertyChanged(nameof(MyTeams));
        OnPropertyChanged(nameof(HasMyTeams));

        foreach (var step in Regions.SelectMany(r => r.Steps))
        {
            step.PlayerChanged();
        }
    }

    /// <summary>The cards to choose from, when <see cref="HasChoices" />.</summary>
    public IReadOnlyList<GuideStepViewModel> Choices => HasChoices ? Arenas : [];

    /// <summary>
    /// The name of Red's first Pokémon, typed: only the regions he can open
    /// with it stay, and when one alone is left it opens. Accents and capitals
    /// do not matter.
    /// </summary>
    [ObservableProperty]
    private string _choiceSearch = string.Empty;

    partial void OnChoiceSearchChanged(string value)
    {
        var term = Fold(value);
        var matching = new List<GuideStepViewModel>();

        foreach (var arena in Arenas)
        {
            arena.IsChoiceShown = term.Length == 0 || Fold(arena.ChoiceHint).Contains(term, StringComparison.Ordinal);

            if (arena.IsChoiceShown)
            {
                matching.Add(arena);
            }
        }

        // One region left: opened straight away. Several (Pikachu): the player picks.
        if (term.Length > 0 && matching.Count == 1 && !matching[0].IsSelected)
        {
            Choose(matching[0]);
        }

        NoChoiceFound = term.Length > 0 && matching.Count == 0;
    }

    /// <summary>True when what is typed is in no region.</summary>
    [ObservableProperty]
    private bool _noChoiceFound;

    /// <summary>"Étouraptor" and "etouraptor" alike: no accents, no capitals.</summary>
    private static string Fold(string? text)
    {
        var decomposed = (text ?? string.Empty).Trim().Normalize(System.Text.NormalizationForm.FormD);
        var kept = decomposed.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark);
        return string.Concat(kept).ToLowerInvariant();
    }

    /// <summary>True until a card is chosen, to say what the buttons are for.</summary>
    public bool NothingChosen => HasChoices && !Arenas.Any(a => a.IsSelected);

    /// <summary>
    /// A region's button: opens that card alone, in one click, the one open
    /// before closing; on the card already open, closes it.
    /// </summary>
    [RelayCommand]
    private void Choose(GuideStepViewModel? chosen)
    {
        var opening = chosen is not null && !chosen.IsSelected;

        foreach (var arena in Arenas)
        {
            arena.IsSelected = opening && ReferenceEquals(arena, chosen);
        }

        OnPropertyChanged(nameof(NothingChosen));
    }

    /// <summary>True for a fight that comes back after a wait.</summary>
    public bool HasCooldown => _cooldown is not null;

    /// <summary>A raid: its table read one turn at a time.</summary>
    internal bool Stepped { get; }

    /// <summary>"Prochain rematch dans 6 j 23 h", or "Rematch disponible".</summary>
    [ObservableProperty]
    private string _cooldownText = string.Empty;

    /// <summary>True while waiting for the next time.</summary>
    [ObservableProperty]
    private bool _isCoolingDown;

    /// <summary>
    /// For a fight that comes back, the one box that matters: "fight done".
    /// Ticked, every card is marked done and the wait starts; unticked, it
    /// all clears. The cards have no boxes of their own then.
    /// </summary>
    public bool IsFightDone
    {
        get => _doneAt is not null;
        set
        {
            if (value == IsFightDone)
            {
                return;
            }

            _restoring = true;

            foreach (var arena in Arenas)
            {
                arena.IsDone = value;
            }

            _restoring = false;

            // The fight is won: the next one may bring another Ad, other players.
            if (value)
            {
                SetAd(null);
            }

            Changed();

            if (value)
            {
                FightWon?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>"Vaincu" ticked: the players chosen for this fight are let go too.</summary>
    public event EventHandler? FightWon;

    /// <summary>Back to the list: the Ad was this fight's only, not kept.</summary>
    internal void ForgetAd() => SetAd(null);

    private bool _restoring;

    /// <summary>Ticks again what was done, as read from the settings.</summary>
    public void Restore(IEnumerable<string>? done)
    {
        var set = new HashSet<string>(done ?? [], StringComparer.Ordinal);
        _doneAt = null;

        foreach (var id in set)
        {
            if (id.StartsWith(DoneAtPrefix, StringComparison.Ordinal)
                && long.TryParse(id.AsSpan(DoneAtPrefix.Length), out var seconds))
            {
                _doneAt = DateTimeOffset.FromUnixTimeSeconds(seconds);
            }
        }

        _restoring = true;

        foreach (var step in Regions.SelectMany(r => r.Steps))
        {
            step.IsDone = set.Contains(step.Id);
        }

        _restoring = false;
        Refresh();

        // The wait ended while the app was closed: ready again.
        Tick();
    }

    /// <summary>
    /// Once the wait is over, unticks everything so the fight shows as to do
    /// again; otherwise only brings the time left up to date.
    /// </summary>
    public void Tick()
    {
        if (_cooldown is { } cooldown && _doneAt is { } doneAt && DateTimeOffset.UtcNow >= doneAt + cooldown)
        {
            Restart();
            return;
        }

        RefreshCooldown();
    }

    private void RefreshCooldown()
    {
        if (_cooldown is not { } cooldown)
        {
            return;
        }

        OnPropertyChanged(nameof(IsFightDone));

        if (_doneAt is not { } doneAt)
        {
            IsCoolingDown = false;
            CooldownText = "Rematch disponible";
            return;
        }

        var left = doneAt + cooldown - DateTimeOffset.UtcNow;
        IsCoolingDown = true;

        // To the hour: the day counts, not the minute.
        CooldownText = left.TotalHours < 1
            ? "Prochain rematch dans moins d'1 h"
            : left.Days > 0
                ? $"Prochain rematch dans {left.Days} j {left.Hours} h"
                : $"Prochain rematch dans {left.Hours} h";
    }

    /// <summary>Unticks everything, for a new run.</summary>
    [RelayCommand]
    private void Restart()
    {
        _restoring = true;

        foreach (var step in Regions.SelectMany(r => r.Steps))
        {
            step.IsDone = false;
        }

        _restoring = false;

        // A new run: the boss may bring another Ad.
        SetAd(null);
        Changed();
    }

    internal void Changed()
    {
        if (_restoring)
        {
            return;
        }

        Refresh();

        // A fight that comes back is one fight, whichever card was played
        // (Red opens with one of fourteen): one tick starts the wait, none
        // left cancels it.
        if (_cooldown is not null)
        {
            var anyDone = Arenas.Any(a => a.IsDone);
            _doneAt = anyDone ? _doneAt ?? DateTimeOffset.UtcNow : null;
            RefreshCooldown();
            OnPropertyChanged(nameof(IsFightDone));
        }

        List<string> kept = [.. Regions.SelectMany(r => r.Steps).Where(s => s.IsDone).Select(s => s.Id)];

        if (_doneAt is { } doneAt)
        {
            kept.Add(DoneAtPrefix + doneAt.ToUnixTimeSeconds());
        }

        _ = _save(kept);
    }

    private void Refresh()
    {
        var done = Arenas.Count(a => a.IsDone);
        Progress = $"{done} / {Arenas.Count}";
        ProgressPercent = Arenas.Count == 0 ? 0 : 100.0 * done / Arenas.Count;

        // A fight that comes back has no "next card": Red's team is his choice.
        var next = _cooldown is null ? Arenas.FirstOrDefault(a => !a.IsDone) : null;

        foreach (var arena in Arenas)
        {
            arena.IsNext = ReferenceEquals(arena, next);
        }
    }
}

/// <summary>A raid boss's ally: its name, then its ability, item, speed and moves.</summary>
public sealed record GuideAdSheet(string Name, string Text)
{
    /// <summary>The raid's boss itself, outlined in the middle.</summary>
    public bool IsBoss { get; init; }

    /// <summary>Under the name: "Boss", or "Toujours là" for an ally that always comes.</summary>
    public string Role => IsBoss ? "Boss" : "Toujours là";

    /// <summary>For the bubble: the name, then one point a line.</summary>
    public string Tip => Name + "\n" + string.Join("\n", Text.Split(" · ", StringSplitOptions.TrimEntries));
}

/// <summary>A line of the Ads' dropdown: no Name for "none".</summary>
public sealed record GuideAdOption(string? Name, string Label, string Sheet)
{
    public bool HasSheet => Sheet.Length > 0;

    /// <summary>The closed dropdown shows the item itself: its label, not the record.</summary>
    public override string ToString() => Label;
}

/// <summary>One of the team: its name, and its picture's path when the player gave one.</summary>
public sealed record GuideTeamMember(string Name, string? Picture)
{
    public bool HasPicture => Picture is not null;

    public bool HasNoPicture => Picture is null;
}

/// <summary>A chosen player's team for a raid: "Équipe de P2", then the Pokémon.</summary>
public sealed record GuidePlayerTeam(string Label, IReadOnlyList<string> Members)
{
    /// <summary>"Akwakwak · Altaria · …", on the player's line.</summary>
    public string MembersText => string.Join(" · ", Members);
}

/// <summary>A player's button, "P2", on or off.</summary>
public sealed record GuidePlayerButton(string Name, bool IsChosen, IReadOnlyList<string> Team)
{
    /// <summary>The team shows under the button once it is on.</summary>
    public bool ShowsTeam => IsChosen && Team.Count > 0;
}

/// <summary>One turn of a raid, ready to show: its cells and its notes.</summary>
public sealed record GuideTurnView(int Index, IReadOnlyList<GuideCell> Cells, IReadOnlyList<GuideTipLine> TipLines)
{
    public bool HasTip => TipLines.Count > 0;
}

/// <summary>A column's head, "P2", and whether it is this app's player.</summary>
public sealed record GuideMark(string Name, bool IsMine, bool IsOther);

/// <summary>A player's cell of a turn: the Pokémon on top, what it does under it.</summary>
public sealed record GuideCell(string Head, string Rest)
{
    /// <summary>The column of the player this app is.</summary>
    public bool IsMine { get; init; }

    /// <summary>Another player's, when this app has chosen its own.</summary>
    public bool IsOther { get; init; }

    public bool HasRest => Rest.Length > 0;
}

/// <summary>What a line of a turn's notes is, for its look.</summary>
public enum GuideTipKind
{
    Text,
    Blank,
    Title,
    Player,
    Step,
    Warning,
    Expected,
    Health,
}

/// <summary>
/// One line of a turn's notes. "P2 · Lakmécygne : …" is a player's line,
/// "Ordre :" a title, "1. …" a step, "Attention : …" a warning.
/// </summary>
public sealed record GuideTipLine(GuideTipKind Kind, string Badge, string Text)
{
    public bool IsMine { get; init; }

    public bool IsOther { get; init; }

    public bool IsBlank => Kind == GuideTipKind.Blank;

    public bool HasBadge => Badge.Length > 0;

    public static GuideTipLine Read(string line)
    {
        if (line.Length == 0)
        {
            return new(GuideTipKind.Blank, string.Empty, string.Empty);
        }

        if (line.Length > 4 && line[0] == 'P' && char.IsDigit(line[1]) && line[2..].StartsWith(" · ", StringComparison.Ordinal))
        {
            return new(GuideTipKind.Player, line[..2], line[5..]);
        }

        var dot = line.IndexOf(". ", StringComparison.Ordinal);

        if (dot is > 0 and <= 2 && line[..dot].All(char.IsDigit))
        {
            return new(GuideTipKind.Step, line[..dot], line[(dot + 2)..]);
        }

        if (line.EndsWith(" :", StringComparison.Ordinal))
        {
            return new(GuideTipKind.Title, string.Empty, line[..^2]);
        }

        if (line.StartsWith("Attention", StringComparison.Ordinal))
        {
            return new(GuideTipKind.Warning, string.Empty, line);
        }

        if (line.StartsWith("Ce qui doit arriver", StringComparison.Ordinal) || line.StartsWith("Bon à savoir", StringComparison.Ordinal))
        {
            return new(GuideTipKind.Expected, string.Empty, line);
        }

        // A raid boss's health: "Heatran : ~92 %", "Cresselia : ~73 %".
        if (line.StartsWith("Heatran : ", StringComparison.Ordinal) || line.StartsWith("Cresselia : ", StringComparison.Ordinal)
            || line.StartsWith("Meloetta : ", StringComparison.Ordinal) || line.StartsWith("Cobaltium : ", StringComparison.Ordinal)
            || line.StartsWith("Terrakium : ", StringComparison.Ordinal) || line.StartsWith("Viridium : ", StringComparison.Ordinal))
        {
            return new(GuideTipKind.Health, string.Empty, line);
        }

        return new(GuideTipKind.Text, string.Empty, line);
    }
}

/// <summary>One region of the guide.</summary>
public sealed class GuideRegionViewModel(string name, IReadOnlyList<GuideStepViewModel> steps)
{
    public string Name { get; } = name;

    public IReadOnlyList<GuideStepViewModel> Steps { get; } = steps;
}

/// <summary>One step of the guide: an arena, an item swap or a heal.</summary>
public sealed partial class GuideStepViewModel : ObservableObject
{
    private readonly GuideViewModel _owner;

    public GuideStepViewModel(GuideStep step, GuideViewModel owner)
    {
        _owner = owner;
        Id = step.Id;
        Title = step.Title;
        Number = step.Number;
        Lead = step.Lead;
        Tag = step.Tag;
        IsArena = step.Kind == GuideStepKind.Arena;
        IsSwap = step.Kind == GuideStepKind.Swap;
        IsHeal = step.Kind == GuideStepKind.Heal;
        Blocks = [.. step.Blocks.Select(b => new GuideBlockViewModel(b))];

        // The lead's names over the columns, when the turns are written one
        // action per Pokémon.
        var names = Lead?.Split(" · ", StringSplitOptions.TrimEntries) ?? [];
        Columns = names.Length > 1 && Blocks.SelectMany(b => b.Lines).Any(l => l.Cells.Count == names.Length)
            ? names
            : [];

        Turns = [.. Blocks.SelectMany(b => b.Lines).Where(l => l.HasTurn)];
        IsStepped = owner.Stepped && Columns.Count > 0 && Turns.Count > 0;
    }

    // ---- One turn at a time (the raids) -------------------------------

    /// <summary>True when the card shows one turn at a time, with arrows.</summary>
    public bool IsStepped { get; }

    /// <summary>The whole table, row by row, when shown at once.</summary>
    public bool IsWhole => !IsStepped;

    /// <summary>The names over the table's columns, when the table shows whole.</summary>
    public bool ShowsColumnHeader => HasColumns && !IsStepped;

    /// <summary>The turns, T1 to the last.</summary>
    public IReadOnlyList<GuideLineViewModel> Turns { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentTurn), nameof(TurnLabel), nameof(CanGoBack), nameof(CanGoNext))]
    [NotifyCanExecuteChangedFor(nameof(PreviousTurnCommand), nameof(NextTurnCommand))]
    private int _turnIndex;

    /// <summary>The turn on screen: what the four players do, and what to know.</summary>
    public GuideLineViewModel? CurrentTurn => Turns.Count > 0 ? Turns[Math.Clamp(TurnIndex, 0, Turns.Count - 1)] : null;

    /// <summary>Every turn ready to show, the player's own cells and line marked.</summary>
    public IReadOnlyList<GuideTurnView> TurnViews => [.. Turns.Select((turn, index) => new GuideTurnView(
        index,
        [.. turn.CellParts.Select((c, i) => c with { Head = _owner.WithAd(c.Head), Rest = _owner.WithAd(c.Rest), IsMine = i < Columns.Count && Mine(Columns[i]), IsOther = i < Columns.Count && Other(Columns[i]) })],
        [.. turn.TipLinesWith(_owner.WithAd).Select(l => l.Kind == GuideTipKind.Player ? l with { IsMine = Mine(l.Badge), IsOther = Other(l.Badge) } : l)]))];

    /// <summary>The column heads, the player's own marked.</summary>
    public IReadOnlyList<GuideMark> ColumnMarks => [.. Columns.Select(c => new GuideMark(c, Mine(c), Other(c)))];

    /// <summary>This turn's cells, the player's own marked, the others stepping back.</summary>
    public IReadOnlyList<GuideCell> CurrentCells => CurrentTurn is not { } turn
        ? []
        : [.. turn.CellParts.Select((c, i) => c with { Head = _owner.WithAd(c.Head), Rest = _owner.WithAd(c.Rest), IsMine = i < Columns.Count && Mine(Columns[i]), IsOther = i < Columns.Count && Other(Columns[i]) })];

    /// <summary>This turn's notes, the player's own line marked, the others stepping back.</summary>
    public IReadOnlyList<GuideTipLine> CurrentTipLines => CurrentTurn is not { } turn
        ? []
        : [.. turn.TipLinesWith(_owner.WithAd).Select(l => l.Kind == GuideTipKind.Player ? l with { IsMine = Mine(l.Badge), IsOther = Other(l.Badge) } : l)];

    private bool Mine(string player) => _owner.IsMine(player);

    private bool Other(string player) => _owner.MyPlayers.Count > 0 && !_owner.IsMine(player);

    internal void PlayerChanged()
    {
        OnPropertyChanged(nameof(ColumnMarks));
        OnPropertyChanged(nameof(TurnViews));
        OnPropertyChanged(nameof(CurrentCells));
        OnPropertyChanged(nameof(CurrentTipLines));
    }

    partial void OnTurnIndexChanged(int value)
    {
        OnPropertyChanged(nameof(CurrentCells));
        OnPropertyChanged(nameof(CurrentTipLines));
    }

    /// <summary>"Tour 3 / 11".</summary>
    public string TurnLabel => $"Tour {TurnIndex + 1} / {Turns.Count}";

    public bool CanGoBack => TurnIndex > 0;

    public bool CanGoNext => TurnIndex < Turns.Count - 1;

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void PreviousTurn() => TurnIndex--;

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void NextTurn() => TurnIndex++;

    /// <summary>Back to the first turn, for a new raid.</summary>
    [RelayCommand]
    private void FirstTurn() => TurnIndex = 0;

    /// <summary>True when one of its lines names a turn, "T1": the lines then keep a column for the badges.</summary>
    public bool HasTurns => Blocks.SelectMany(b => b.Lines).Any(l => l.HasTurn);

    /// <summary>The number and title over the card: not under a region's button, which already says it.</summary>
    public bool ShowsTitle => !_owner.HasChoices && !IsStepped;

    /// <summary>"1." before the title: only when the guide has several cards to count.</summary>
    public bool ShowsNumber => _owner.CardCount > 1;

    /// <summary>"3." before the title, or nothing for a guide of one card.</summary>
    public string NumberText => ShowsNumber ? $"{Number}." : string.Empty;

    /// <summary>The Pokémon over each column of the turns, or empty for lines of text.</summary>
    public IReadOnlyList<string> Columns { get; }

    public bool HasColumns => Columns.Count > 0;

    /// <summary>The lead as a line, when it is not already over the columns.</summary>
    public bool ShowsLeadLine => !HasColumns && Lead is not null;

    public string Id { get; }

    public string Title { get; }

    public int Number { get; }

    public string? Lead { get; }

    public string? Tag { get; }

    public bool HasTag => Tag is not null;

    public bool IsArena { get; }

    public bool IsSwap { get; }

    public bool IsHeal { get; }

    public IReadOnlyList<GuideBlockViewModel> Blocks { get; }

    /// <summary>Ticked once the fight is won.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Faded))]
    private bool _isDone;

    /// <summary>The first arena not done yet: the one to play now.</summary>
    [ObservableProperty]
    private bool _isNext;

    /// <summary>Left among the buttons by the search; all of them when nothing is typed.</summary>
    [ObservableProperty]
    private bool _isChoiceShown = true;

    /// <summary>The card chosen among several, for a guide with choices.</summary>
    [ObservableProperty]
    private bool _isSelected;


    /// <summary>
    /// Who this card's fight can open with, read from its "Il peut commencer
    /// avec : …" line, shown on the button before the card is opened.
    /// </summary>
    public string ChoiceHint => Blocks
        .Where(b => b.Condition is null)
        .SelectMany(b => b.Lines)
        .Select(l => l.Text)
        .FirstOrDefault(t => t.StartsWith("Il peut commencer avec : ", StringComparison.Ordinal))?["Il peut commencer avec : ".Length..]
        ?? string.Empty;

    /// <summary>"Kanto" for "Équipe de Kanto": the button's label.</summary>
    public string ChoiceLabel => Title.Replace("Équipe de ", string.Empty, StringComparison.Ordinal)
        .Replace("Équipe d'", string.Empty, StringComparison.Ordinal);

    /// <summary>Shown in the run: an arena, unless it is one of several to choose from, then shown under its button.</summary>
    public bool ShowsArena => IsArena && !_owner.HasChoices;

    /// <summary>Its own tick box: not for a fight that comes back, which has one "Vaincu" box.</summary>
    public bool ShowsCheckBox => !_owner.HasCooldown;

    /// <summary>How opaque the card is: done arenas step back.</summary>
    /// <remarks>
    /// A fight that comes back stays readable while it waits: it is not a
    /// step left behind, it is the next one, later.
    /// </remarks>
    public double Faded => !IsDone ? 1.0 : _owner.HasCooldown ? 0.85 : 0.45;

    partial void OnIsDoneChanged(bool value) => _owner.Changed();
}

/// <summary>A block of an arena: the default plan, or one "if".</summary>
public sealed class GuideBlockViewModel(GuideBlock block)
{
    public string? Condition { get; } = block.Condition;

    public bool HasCondition => Condition is not null;

    public IReadOnlyList<GuideLineViewModel> Lines { get; } = Gather(block.Lines);

    /// <summary>
    /// "i text" lines are not shown as lines: they join the line above as
    /// its info bubble, so a turn shows its moves alone and keeps the rest
    /// for whoever points at its "i".
    /// </summary>
    private static List<GuideLineViewModel> Gather(IEnumerable<GuideLine> lines)
    {
        var gathered = new List<GuideLineViewModel>();

        foreach (var line in lines)
        {
            // "i" alone is a blank line in the notes, between two parts.
            if (line.Turn is null && (line.Text == "i" || line.Text.StartsWith("i ", StringComparison.Ordinal)) && gathered.Count > 0)
            {
                gathered[^1].AddTip(line.Text.Length > 2 ? line.Text[2..].Trim() : string.Empty);
            }
            else
            {
                gathered.Add(new GuideLineViewModel(line));
            }
        }

        return gathered;
    }
}

/// <summary>One line of a block, its turn badge apart.</summary>
public sealed partial class GuideLineViewModel(GuideLine line) : ObservableObject
{
    /// <summary>The turn's notes, opened under it by a click on its "i".</summary>
    [ObservableProperty]
    private bool _isTipOpen;

    private readonly List<string> _tips = [];

    /// <summary>What to keep in mind on this turn, one point a line, shown when pointing at its "i".</summary>
    public string Tip => string.Join("\n", _tips);

    public bool HasTip => _tips.Count > 0;

    /// <summary>The notes line by line, each with its look: a title, a player, a warning…</summary>
    public IReadOnlyList<GuideTipLine> TipLines => [.. _tips.Select(GuideTipLine.Read)];

    internal void AddTip(string tip) => _tips.Add(tip);

    /// <summary>The notes, each first passed through <paramref name="settle" /> (a raid's Ad).</summary>
    internal IReadOnlyList<GuideTipLine> TipLinesWith(Func<string, string> settle) => [.. _tips.Select(t => GuideTipLine.Read(settle(t)))];

    public string? Turn { get; } = line.Turn;

    public bool HasTurn => Turn is not null;

    public string Text { get; } = line.Text;

    /// <summary>
    /// "a / b / c": one action per Pokémon, shown in columns under their
    /// names; " | " inside one breaks it onto two lines.
    /// </summary>
    public IReadOnlyList<string> Cells { get; } = line.Text.Contains(" / ", StringComparison.Ordinal)
        ? [.. line.Text.Split(" / ", StringSplitOptions.TrimEntries).Select(c => c.Replace(" | ", "\n", StringComparison.Ordinal))]
        : [];

    public bool IsColumns => Cells.Count > 1;

    /// <summary>The same cells in two parts: the Pokémon, then what it does, for the raids' large view.</summary>
    public IReadOnlyList<GuideCell> CellParts => [.. Cells.Select(c =>
    {
        var cut = c.IndexOf('\n', StringComparison.Ordinal);
        return cut < 0 ? new GuideCell(c, string.Empty) : new GuideCell(c[..cut], c[(cut + 1)..]);
    })];

    /// <summary>"Il peut commencer avec : …": already on the region's button, not repeated in the card.</summary>
    public bool IsChoiceHint => Text.StartsWith("Il peut commencer avec : ", StringComparison.Ordinal);

    public bool IsPlain => !IsColumns && !IsChoiceHint;
}
