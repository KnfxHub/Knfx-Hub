using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KnfxHub.Core.Berries;
using KnfxHub.Core.Settings;

namespace KnfxHub.App.ViewModels;

/// <summary>A tablet a planting can belong to.</summary>
public sealed record BerryTablet(string DeviceId, string Label)
{
    public override string ToString() => Label;
}

/// <summary>One seed flavour on a berry card: its colour and how many.</summary>
public sealed record BerrySeedChip(string Color, int Count, string Name)
{
    /// <summary>The player's own picture of the seed, if any: "graine-sèche.png" or "Dry.png" in the berries' folder.</summary>
    public string? Picture { get; init; }

    public bool HasPicture => Picture is not null;

    /// <summary>In the seeds tip: how many small and big ones.</summary>
    public int Small { get; init; }

    public int Big { get; init; }

    public string NeededLabel
    {
        get
        {
            var taste = Name.ToLowerInvariant();
            var parts = new List<string>();

            if (Small > 0)
            {
                parts.Add($"{Small} petite{(Small > 1 ? "s" : string.Empty)}");
            }

            if (Big > 0)
            {
                parts.Add($"{Big} grosse{(Big > 1 ? "s" : string.Empty)}");
            }

            return string.Join(" + ", parts) + " " + taste + (Small + Big > 1 ? "s" : string.Empty);
        }
    }

    private string Taste(int n) => Name.ToLowerInvariant() + (n > 1 ? "s" : string.Empty);

    /// <summary>The value needed, by taste: "3 épicées" (a simple seed counts 1, a "très" one 2).</summary>
    public string Label => $"{Count} {Taste(Count)}";

    /// <summary>The fewest seeds for it, with "très" ones: "(1 simple + 1 très)"; empty when only simple ones will do.</summary>
    public string Fewest
    {
        get
        {
            var tres = Count / 2;
            var simple = Count % 2;

            if (tres == 0)
            {
                return string.Empty;
            }

            var parts = new List<string>();

            if (simple > 0)
            {
                parts.Add($"{simple} simple");
            }

            parts.Add($"{tres} très");
            return "ou " + string.Join(" + ", parts);
        }
    }

    public bool HasFewest => Fewest.Length > 0;

    /// <summary>
    /// Every way to make the count: a "très" seed of the same taste is
    /// worth two simple ones (PokeMMO forum, [FR] Guide des baies).
    /// </summary>
    public string Tip
    {
        get
        {
            var lines = new List<string>
            {
                $"Recette : {Count} graine{(Count > 1 ? "s" : string.Empty)} {Taste(Count)}.",
                "2 petites graines (simples) = 1 grosse graine (très) du même goût.",
                "Pour t'adapter à ton stock :",
            };

            // A long list for big counts: then only both ends and a word on the rest.
            var steps = Count <= 6
                ? Enumerable.Range(0, (Count / 2) + 1)
                : new[] { 0, Count / 2 };

            foreach (var tres in steps)
            {
                var simple = Count - (tres * 2);
                var parts = new List<string>();

                if (simple > 0)
                {
                    parts.Add($"{simple} graine{(simple > 1 ? "s" : string.Empty)} simple{(simple > 1 ? "s" : string.Empty)} {Taste(simple)}");
                }

                if (tres > 0)
                {
                    parts.Add($"{tres} graine{(tres > 1 ? "s" : string.Empty)} très {Taste(tres)}");
                }

                lines.Add("• " + string.Join(" + ", parts));
            }

            if (Count > 6)
            {
                lines.Add("• ou tout mélange entre les deux");
            }

            return string.Join(Environment.NewLine, lines);
        }
    }
}

/// <summary>A stretch of the cycle's strip: its width, and whether it is a watering window.</summary>
public sealed record CycleSegment(double Width, bool IsWindow);

/// <summary>A mark above the strip: where, what (Plant, Water, Harvest), and its hour.</summary>
public sealed record CycleMark(double Left, string Kind, string Label);

/// <summary>A berry of the catalog, as the site shows it: seeds, grow time, return.</summary>
public sealed partial class BerryCardViewModel(Berry berry) : ObservableObject
{
    public Berry Berry { get; } = berry;

    public string Name => Berry.DisplayName;

    /// <summary>The berry's own colour: that of its main flavour.</summary>
    public string Color => BerriesViewModel.ColorOf(Berry);

    public string? Picture { get; } = BerriesViewModel.PictureOf(berry);

    public bool HasPicture => Picture is not null;

    /// <summary>The berry's name and what it does: the tooltip of its icon.</summary>
    public string Description => Berry.DisplayName + Environment.NewLine + BerryEffects.Of(Berry);

    public string GrowText => $"Pousse : {Berry.GrowHours} h";

    public string YieldText => $"Récolte : {Berry.MinYield} à {Berry.MaxYield} baies";

    private const double StripWidth = 210;

    /// <summary>The cycle as a strip: growing time, with the watering windows lit.</summary>
    public IReadOnlyList<CycleSegment> CycleSegments
    {
        get
        {
            var (windows, grow) = Windows();
            var list = new List<CycleSegment>();
            var at = 0.0;

            foreach (var (from, to) in windows)
            {
                list.Add(new CycleSegment((from - at) / grow * StripWidth, false));
                list.Add(new CycleSegment((to - from) / grow * StripWidth, true));
                at = to;
            }

            list.Add(new CycleSegment((grow - at) / grow * StripWidth, false));
            return list;
        }
    }

    /// <summary>The marks above the strip: plant and water at 0, each watering window, the harvest.</summary>
    public IReadOnlyList<CycleMark> CycleMarks
    {
        get
        {
            var (windows, grow) = Windows();
            var list = new List<CycleMark> { new(0, "Plant", "0 h"), new(18, "Water", string.Empty) };

            foreach (var (from, to) in windows)
            {
                list.Add(new CycleMark(((from + to) / 2) / grow * StripWidth - 9, "Water", $"{from:0}–{to:0} h"));
            }

            list.Add(new CycleMark(StripWidth - 18, "Harvest", $"{grow:0} h"));
            return list;
        }
    }

    /// <summary>The watering windows from planting, watered at each limit: the cycle at its longest.</summary>
    private (List<(double From, double To)> Windows, double Grow) Windows()
    {
        var cooldown = Berry.WateringCooldown.TotalHours;
        var grow = (double)Berry.GrowHours;
        var list = new List<(double, double)>();

        for (var k = 1; k * cooldown < grow; k++)
        {
            list.Add((k * cooldown - 4, k * cooldown));
        }

        return (list, grow);
    }

    /// <summary>
    /// The cycle in one line: plant and water, the waterings in between
    /// (from 4 h before the limit to the limit), then the harvest.
    /// </summary>
    public string CycleText
    {
        get
        {
            var cooldown = (int)Berry.WateringCooldown.TotalHours;
            var from = cooldown - 4;
            var times = (int)Math.Ceiling(Berry.GrowHours / (double)cooldown) - 1;
            if (times <= 1)
            {
                // As the player reads it: plant and water, wait, water, wait, harvest.
                var after = Berry.GrowHours - cooldown;
                var afterMax = Berry.GrowHours - from;
                return $"Planter + arroser → {from} à {cooldown} h → arroser → {Math.Max(0, after)} à {afterMax} h → récolter";
            }

            return $"Planter + arroser → arroser ×{times} (toutes les {from} à {cooldown} h) → récolter au bout de {Berry.GrowHours} h";
        }
    }

    public IReadOnlyList<BerrySeedChip> Seeds { get; } = [.. berry.Seeds.Select(s => new BerrySeedChip(BerriesViewModel.SeedColor(s.Seed), s.Count, BerriesViewModel.SeedName(s.Seed))
    {
        Picture = BerriesViewModel.PictureNamed(s.Seed.ToString(), "graine-" + BerriesViewModel.SeedName(s.Seed).ToLowerInvariant())
            ?? BerriesViewModel.BuiltIn(s.Seed.ToString()),
    })];

    [ObservableProperty]
    private bool _isFavorite;
}

/// <summary>One planting, with its cooldowns spelled out.</summary>
public sealed partial class BerryPlotViewModel : ObservableObject
{
    public BerryPlotViewModel(BerryPlotSetting setting, Berry berry, string tablet)
    {
        Setting = setting;
        Berry = berry;
        _tabletLabel = tablet;
        Refresh(DateTimeOffset.Now);
    }

    public BerryPlotSetting Setting { get; }

    public Berry Berry { get; }

    public string Color => BerriesViewModel.ColorOf(Berry);

    /// <summary>Big seeds for this berry where they fit; set from the seeds tip.</summary>
    public bool UseBigSeeds
    {
        get => Setting.UseBigSeeds;
        set
        {
            if (Setting.UseBigSeeds != value)
            {
                Setting.UseBigSeeds = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SeedsLine));
                UseBigSeedsChanged?.Invoke();
            }
        }
    }

    public event Action? UseBigSeedsChanged;

    /// <summary>
    /// This berry's plants: the player's number, or an even share of the
    /// plots while none is given. Typing one keeps it (2026-11-24: 78
    /// Fraive and 78 Pêcha on one account, 156 Ceriz on the other).
    /// </summary>
    public int Plants
    {
        get => _plants;
        set
        {
            if (value < 0 || value == _plants)
            {
                return;
            }

            Setting.Plants = value;
            _plants = value;
            OnPropertyChanged();
            UseBigSeedsChanged?.Invoke();
        }
    }

    private int _plants;

    /// <summary>Set by the list: this berry's even share of the plots.</summary>
    internal void ShowShare(int plants)
    {
        _plants = plants;
        OnPropertyChanged(nameof(Plants));
    }

    /// <summary>The plots of Unys, which this line's seeds are counted for.</summary>
    public const int UnysPlots = 156;

    /// <summary>
    /// The seeds to fill Unys's 156 plots with this berry alone, by taste,
    /// each with its way in big seeds: "468 sucrées (ou 156 petites + 156 grosses)".
    /// </summary>
    public string UnysLine => $"Pour les {UnysPlots} plants d'Unys : " + string.Join("  ·  ", Berry.Seeds.Select(s =>
    {
        var total = s.Count * UnysPlots;
        var taste = BerriesViewModel.SeedName(s.Seed).ToLowerInvariant();
        var big = s.Count / 2 * UnysPlots;
        var small = s.Count % 2 * UnysPlots;
        var alt = big == 0 ? string.Empty
            : small == 0 ? $" (ou {big} grosses)"
            : $" (ou {small} petites + {big} grosses)";
        return $"{total} {taste}s{alt}";
    }));

    /// <summary>One plant's recipe, by taste: "3 sucrées", "1 amère · 2 épicées · 1 sucrée".</summary>
    public string RecipeLine => string.Join(" · ", Berry.Seeds.Select(s =>
        $"{s.Count} {BerriesViewModel.SeedName(s.Seed).ToLowerInvariant()}{(s.Count > 1 ? "s" : string.Empty)}"));

    /// <summary>The seeds of one plant, as this line plants them: "1 petite + 1 grosse amère".</summary>
    public string SeedsLine => string.Join(" · ", Berry.Seeds.Select(s =>
    {
        var (small, big) = BerriesViewModel.Split(s.Count, UseBigSeeds);
        var taste = BerriesViewModel.SeedName(s.Seed).ToLowerInvariant();
        var parts = new List<string>();

        if (small > 0)
        {
            parts.Add($"{small} petite{(small > 1 ? "s" : string.Empty)}");
        }

        if (big > 0)
        {
            parts.Add($"{big} grosse{(big > 1 ? "s" : string.Empty)}");
        }

        return string.Join(" + ", parts) + " " + taste + ((small + big) > 1 ? "s" : string.Empty);
    }));

    public string? Picture => BerriesViewModel.PictureOf(Berry);

    public bool HasPicture => Picture is not null;

    public string Description => Berry.DisplayName + Environment.NewLine + BerryEffects.Of(Berry);

    public string Title => Setting.Count > 1 ? $"{Berry.DisplayName} ×{Setting.Count}" : Berry.DisplayName;

    private string _tabletLabel = string.Empty;

    public string TabletLabel
    {
        get => _tabletLabel;
        set
        {
            if (SetProperty(ref _tabletLabel, value))
            {
                OnPropertyChanged(nameof(Where));
                OnPropertyChanged(nameof(HasWhere));
            }
        }
    }

    public string Where => string.Join(" · ", new[] { TabletLabel, Setting.Place }.Where(p => !string.IsNullOrWhiteSpace(p)));

    public bool HasWhere => Where.Length > 0;

    [ObservableProperty]
    private BerryState _state;

    [ObservableProperty]
    private string _readyText = string.Empty;

    [ObservableProperty]
    private string _waterText = string.Empty;

    /// <summary>The "Ready" cell, as on the site: "dans 19 h 59", or "maintenant".</summary>
    [ObservableProperty]
    private string _shortReady = string.Empty;

    /// <summary>
    /// The "Watering" cell, live like "Ready": the time before its window
    /// opens, then the time left to water, asked on 2026-11-28.
    /// </summary>
    [ObservableProperty]
    private string _shortWater = string.Empty;

    /// <summary>"Wait" (muted), "Now" (orange), "Late" (red) or "None".</summary>
    [ObservableProperty]
    private string _waterTone = "None";

    [ObservableProperty]
    private double _progress;

    /// <summary>The five drops, true for each one still full: the site's gauge.</summary>
    [ObservableProperty]
    private IReadOnlyList<bool> _drops = [false, false, false, false, false];

    /// <summary>"Full" at 5 drops (all blue), "Low" at 1 or none (blinking red and orange), "Normal" between.</summary>
    [ObservableProperty]
    private string _dropTone = "Normal";

    public bool IsHarvested => Setting.Harvested;

    public bool IsReady => !IsHarvested && State == BerryState.Ready;

    public bool NeedsWater => !IsHarvested && State == BerryState.NeedsWater;

    public bool IsGrowing => !IsHarvested && State != BerryState.Ready;

    partial void OnStateChanged(BerryState value)
    {
        OnPropertyChanged(nameof(IsReady));
        OnPropertyChanged(nameof(NeedsWater));
        OnPropertyChanged(nameof(IsGrowing));
        OnPropertyChanged(nameof(IsHarvested));
        OnPropertyChanged(nameof(SeedsLine));
    }

    public void Refresh(DateTimeOffset now)
    {
        // The flags follow the setting, which the commands change.
        OnStateChanged(State);

        var ready = BerrySchedule.ReadyAt(Berry, Setting.Planted);
        var water = BerrySchedule.NextWatering(Berry, Setting.Planted, Setting.Watered);

        State = BerrySchedule.StateAt(Berry, Setting.Planted, Setting.Watered, now);
        Progress = Math.Clamp((now - Setting.Planted) / Berry.GrowTime * 100, 0, 100);

        // A drop begun counts, so a watered plant shows 5 at once, as in the
        // game; rounding down showed 4 a second after watering (2026-11-28).
        var drops = (int)Math.Ceiling(BerrySchedule.DropsAt(Berry, Setting.Planted, Setting.Watered, now) - 0.001);
        var gauge = Enumerable.Range(0, 5).Select(i => i < drops).ToList();

        if (!gauge.SequenceEqual(Drops))
        {
            Drops = gauge;
        }

        DropTone = drops >= 5 ? "Full" : drops <= 1 ? "Low" : "Normal";

        var by = BerrySchedule.HarvestBy(Berry, Setting.Planted);

        if (IsHarvested)
        {
            ShortReady = "--:--";
            ShortWater = "--:--";
            WaterTone = "None";
            ReadyText = "Rien de planté : clique sur la germe pour lancer un cycle.";
            WaterText = string.Empty;
            return;
        }

        // A countdown or a clock time, as the column's title was clicked
        // (2026-11-28); the tooltip says the other one.
        ShortReady = State != BerryState.Ready
            ? ReadyClock ? $"{ready.ToLocalTime():HH:mm}" : Countdown(ready - now)
            : now < by ? $"avant {by.ToLocalTime():HH:mm}" : "⚠ en retard";

        ReadyText = State != BerryState.Ready
            ? $"Prête dans {Countdown(ready - now)}"
            : now < by
                ? $"Prête ! À récolter dans les {Countdown(by - now)}"
                : "⚠ Prête depuis plus de 7 h : la récolte diminue";

        var from = BerrySchedule.WaterFrom(Berry, Setting.Planted, Setting.Watered);

        (ShortWater, WaterTone) = State switch
        {
            BerryState.Ready => ("--:--", "None"),
            BerryState.NeedsWater when now > water => ("⚠ en retard", "Late"),
            BerryState.NeedsWater => (WaterClock ? $"avant {water.ToLocalTime():HH:mm}" : Countdown(water - now), "Now"),
            _ when water >= ready => ("--:--", "None"),
            _ => (WaterClock ? $"{from.ToLocalTime():HH:mm}" : Countdown(from - now), "Wait"),
        };

        WaterText = State switch
        {
            BerryState.Ready => string.Empty,
            BerryState.NeedsWater when now > water => $"💧 En retard : il fallait arroser avant {water.ToLocalTime():HH:mm}",
            BerryState.NeedsWater => $"💧 À arroser maintenant : encore {Countdown(water - now)}",
            _ when water >= ready => "💧 Plus besoin d'arroser",
            _ => $"💧 Arroser dans {Countdown(from - now)}, jusqu'à {water.ToLocalTime():HH:mm}",
        };
    }

    /// <summary>The Watering column as a clock time, shared by every line.</summary>
    internal static bool WaterClock { get; set; }

    /// <summary>The Ready column as a clock time, shared by every line.</summary>
    internal static bool ReadyClock { get; set; }

    /// <summary>The ready cell's live countdown, down to the second: "9:40:12".</summary>
    internal static string Countdown(TimeSpan span)
    {
        if (span < TimeSpan.Zero)
        {
            span = TimeSpan.Zero;
        }

        return $"{(int)span.TotalHours}:{span.Minutes:00}:{span.Seconds:00}";
    }

    internal static string Span(TimeSpan span)
    {
        if (span < TimeSpan.Zero)
        {
            span = TimeSpan.Zero;
        }

        return span.TotalHours >= 1 ? $"{(int)span.TotalHours} h {span.Minutes:00}" : $"{Math.Max(1, (int)Math.Ceiling(span.TotalMinutes))} min";
    }
}

/// <summary>
/// The Berries tab: what is planted, with its watering and harvest
/// cooldowns, and the catalog to plant from. Says when a planting wants
/// water or is ready, through <see cref="Notify" />.
/// </summary>
public sealed partial class BerriesViewModel : ObservableObject
{
    private readonly Func<List<BerryPlotSetting>, Task> _save;
    private readonly Func<List<string>, Task> _saveFavorites;
    private readonly Func<bool, Task> _saveWaterOnPlant;
    private readonly Func<int, Task> _savePlantsEach;
    private readonly List<BerryCardViewModel> _cards = [.. BerryCatalog.All.Select(b => new BerryCardViewModel(b))];
    private List<BerryPlotSetting> _plots = [];
    private readonly List<string> _favoriteOrder = [];

    private readonly Func<bool, bool, Task> _saveClocks;

    public BerriesViewModel(
        Func<List<BerryPlotSetting>, Task> save,
        Func<List<string>, Task> saveFavorites,
        Func<bool, Task> saveWaterOnPlant,
        Func<int, Task> savePlantsEach,
        Func<bool, bool, Task> saveClocks)
    {
        _saveClocks = saveClocks;
        _savePlantsEach = savePlantsEach;
        _save = save;
        _saveFavorites = saveFavorites;
        _saveWaterOnPlant = saveWaterOnPlant;

        // The folder for the player's own berry pictures, ready to fill.
        try
        {
            _ = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KnfxHub", "baies"));
        }
        catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException)
        {
            // Best effort: a failure here changes nothing the player could act on.
            System.Diagnostics.Debug.WriteLine(exception);
        }
        Filter();
    }

    /// <summary>Watered to 5 drops as soon as planted: the planting counts as a watering.</summary>
    [ObservableProperty]
    private bool _waterOnPlant;

    partial void OnWaterOnPlantChanged(bool value) => _ = value;

    /// <summary>
    /// The plots to fill, Unys's 156 by default, shared evenly between the
    /// berries of the list (the first ones take the remainder).
    /// </summary>
    [ObservableProperty]
    private int _plantsEach = 156;


    partial void OnPlantsEachChanged(int value)
    {
        if (value < 1)
        {
            PlantsEach = 1;
            return;
        }

        UpdateSeedsNeeded();
        _ = _savePlantsEach(value);
    }

    /// <summary>The seeds the list needs, by taste, for the plants of each berry.</summary>
    public ObservableCollection<BerrySeedChip> SeedsNeeded { get; } = [];

    private void UpdateSeedsNeeded()
    {
        SeedsNeeded.Clear();

        var totals = new SortedDictionary<Seed, (int Small, int Big)>();

        var lines = Plots.Count;

        for (var i = 0; i < lines; i++)
        {
            var plot = Plots[i];
            var plants = (PlantsEach / lines) + (i < PlantsEach % lines ? 1 : 0);
            plot.ShowShare(plants);

            foreach (var seed in plot.Berry.Seeds)
            {
                var had = totals.GetValueOrDefault(seed.Seed);
                totals[seed.Seed] = (had.Small + (seed.Count * plants), 0);
            }
        }

        foreach (var (seed, (small, big)) in totals)
        {
            SeedsNeeded.Add(new BerrySeedChip(SeedColor(seed), (small + (big * 2)), SeedName(seed))
            {
                Picture = PictureNamed(seed.ToString(), "graine-" + SeedName(seed).ToLowerInvariant()) ?? BuiltIn(seed.ToString()),
                Small = small,
                Big = big,
            });
        }
    }

    /// <summary>A taste's count as small and big seeds: big ones where they fit, if wanted.</summary>
    private BerryPlotViewModel Watch(BerryPlotViewModel plot)
    {
        plot.UseBigSeedsChanged += () =>
        {
            UpdateSeedsNeeded();
            _ = _save([.. _plots]);
        };
        return plot;
    }

    internal static (int Small, int Big) Split(int count, bool useBig) =>
        useBig ? (count % 2, count / 2) : (count, 0);

    /// <summary>The favourites' menu, open or closed, apart from every berry's.</summary>
    [ObservableProperty]
    private bool _isFavoritesShown;

    // One menu open at a time: opening one closes the other (2026-11-24).
    partial void OnIsFavoritesShownChanged(bool value)
    {
        OnPropertyChanged(nameof(IsAnyMenuShown));

        if (value)
        {
            IsCatalogShown = false;
        }
    }

    partial void OnIsCatalogShownChanged(bool value)
    {
        OnPropertyChanged(nameof(IsAnyMenuShown));

        if (value)
        {
            IsFavoritesShown = false;
        }
    }

    /// <summary>The favourites, in the order they were marked.</summary>
    public ObservableCollection<BerryCardViewModel> FavoriteCards { get; } = [];

    public bool HasNoFavorites => FavoriteCards.Count == 0 && string.IsNullOrWhiteSpace(Search);

    public bool IsAnyMenuShown => IsCatalogShown || IsFavoritesShown;

    private bool Matches(BerryCardViewModel card) =>
        string.IsNullOrWhiteSpace(Search)
        || card.Berry.FrenchName.Contains(Search.Trim(), StringComparison.CurrentCultureIgnoreCase)
        || card.Berry.Name.Contains(Search.Trim(), StringComparison.OrdinalIgnoreCase)
        || card.Berry.DisplayName.Contains(Search.Trim(), StringComparison.CurrentCultureIgnoreCase);

    [RelayCommand]
    private void ToggleFavorite(BerryCardViewModel? card)
    {
        if (card is null)
        {
            return;
        }

        card.IsFavorite = !card.IsFavorite;
        _favoriteOrder.Remove(card.Berry.Name);

        if (card.IsFavorite)
        {
            _favoriteOrder.Add(card.Berry.Name);
        }

        Filter();
        _ = _saveFavorites([.. _favoriteOrder]);
    }

    /// <summary>Raised with a title and a line when a planting wants something.</summary>
    public event Action<string, string>? Notify;

    public ObservableCollection<BerryPlotViewModel> Plots { get; } = [];

    public ObservableCollection<BerryCardViewModel> Catalog { get; } = [];

    public ObservableCollection<BerryTablet> Tablets { get; } = [];

    [ObservableProperty]
    private BerryTablet? _selectedTablet;

    [ObservableProperty]
    private string _place = string.Empty;

    [ObservableProperty]
    private int _count = 1;

    [ObservableProperty]
    private string _search = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsListShown))]
    private bool _isCatalogShown;

    public bool IsListShown => !IsCatalogShown;

    public bool HasPlots => Plots.Count > 0;

    public bool HasNoPlots => Plots.Count == 0;

    /// <summary>How many plantings want something now: the badge on the tab.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAttention))]
    private int _attention;

    partial void OnAttentionChanged(int value) => OnPropertyChanged(nameof(AttentionText));

    public bool HasAttention => Attention > 0;

    /// <summary>The page's notice: how many are ready, how many want water.</summary>
    public string AttentionText
    {
        get
        {
            var ready = Plots.Count(p => p.IsReady);
            var water = Plots.Count(p => p.NeedsWater);
            var parts = new List<string>();

            if (ready > 0)
            {
                parts.Add(ready == 1 ? "🍒 1 baie prête à récolter" : $"🍒 {ready} baies prêtes à récolter");
            }

            if (water > 0)
            {
                parts.Add(water == 1 ? "💧 1 baie à arroser" : $"💧 {water} baies à arroser");
            }

            return string.Join("   ·   ", parts);
        }
    }

    /// <summary>Bumped on every key: a wait that finds it moved was overtaken.</summary>
    private int _searchTicket;

    /// <summary>
    /// The search waits for a pause in typing before rebuilding the lists:
    /// rebuilt on every key, sixty-four cards made the typing lag (2026-11-24).
    /// </summary>
    partial void OnSearchChanged(string value) => _ = FilterSoonAsync();

    private async Task FilterSoonAsync()
    {
        var ticket = ++_searchTicket;

        await Task.Delay(220).ConfigureAwait(true);

        if (ticket == _searchTicket)
        {
            Filter();
        }
    }

    private void Filter()
    {
        Catalog.Clear();

        // Favourites first, then by name.
        foreach (var card in _cards
            .Where(Matches)
            .OrderBy(c => c.IsFavorite ? _favoriteOrder.IndexOf(c.Berry.Name) : int.MaxValue)
            .ThenBy(c => c.Berry.FrenchName, StringComparer.CurrentCultureIgnoreCase))
        {
            Catalog.Add(card);
        }

        FavoriteCards.Clear();

        foreach (var name in _favoriteOrder)
        {
            if (_cards.FirstOrDefault(c => c.Berry.Name == name) is { } favorite && Matches(favorite))
            {
                FavoriteCards.Add(favorite);
            }
        }

        OnPropertyChanged(nameof(HasNoFavorites));
    }

    /// <summary>The tablets on offer, in the order of the list.</summary>
    public void SetTablets(IEnumerable<BerryTablet> tablets)
    {
        var keep = SelectedTablet?.DeviceId;
        Tablets.Clear();
        Tablets.Add(new BerryTablet(string.Empty, "Aucune"));

        foreach (var tablet in tablets)
        {
            Tablets.Add(tablet);
        }

        SelectedTablet = Tablets.FirstOrDefault(t => t.DeviceId == keep) ?? Tablets[0];

        foreach (var plot in Plots)
        {
            plot.TabletLabel = LabelOf(plot.Setting.DeviceId);
        }
    }

    private string LabelOf(string deviceId) =>
        string.IsNullOrEmpty(deviceId) ? string.Empty : Tablets.FirstOrDefault(t => t.DeviceId == deviceId)?.Label ?? string.Empty;

    public void Restore(List<BerryPlotSetting>? plots, List<string>? favorites)
    {
        var liked = new HashSet<string>(favorites ?? [], StringComparer.OrdinalIgnoreCase);
        _favoriteOrder.Clear();
        _favoriteOrder.AddRange((favorites ?? []).Where(f => BerryCatalog.Find(f) is not null).Select(f => BerryCatalog.Find(f)!.Name).Distinct());

        foreach (var card in _cards)
        {
            card.IsFavorite = liked.Contains(card.Berry.Name);
        }

        Filter();

        _plots = [.. plots ?? []];
        Plots.Clear();

        foreach (var setting in _plots)
        {
            if (BerryCatalog.Find(setting.Berry) is { } berry)
            {
                Plots.Add(Watch(new BerryPlotViewModel(setting, berry, LabelOf(setting.DeviceId))));
            }
        }

        // Only refreshed here: the notices wait for the clock, which runs
        // once someone listens. Said here, at load, they were lost before
        // the window had subscribed, and marked as said all the same.
        foreach (var plot in Plots)
        {
            plot.Refresh(DateTimeOffset.Now);
        }

        OnPropertyChanged(nameof(HasPlots));
        OnPropertyChanged(nameof(HasNoPlots));
        Attention = Plots.Count(p => p.IsReady || p.NeedsWater);

        UpdateSeedsNeeded();

        // The list of every berry opens by itself while nothing is planted.
        IsCatalogShown = Plots.Count == 0;
    }

    /// <summary>"Arrosage dans :" over countdowns, "Arroser à :" over clock times, on two lines like its neighbour.</summary>
    public string WaterHeader => BerryPlotViewModel.WaterClock ? "Arroser\nà :" : "Arrosage\ndans :";

    /// <summary>"Prête dans :" over countdowns, "Prête à :" over clock times.</summary>
    public string ReadyHeader => BerryPlotViewModel.ReadyClock ? "Prête\nà :" : "Prête\ndans :";

    /// <summary>Restores the two columns' choice, saved with the settings.</summary>
    public void RestoreClocks(bool water, bool ready)
    {
        BerryPlotViewModel.WaterClock = water;
        BerryPlotViewModel.ReadyClock = ready;
        OnPropertyChanged(nameof(WaterHeader));
        OnPropertyChanged(nameof(ReadyHeader));
        Tick();
    }

    /// <summary>A click on the Watering title: countdown or clock time, the player's choice.</summary>
    [RelayCommand]
    private void ToggleWaterClock()
    {
        BerryPlotViewModel.WaterClock = !BerryPlotViewModel.WaterClock;
        OnPropertyChanged(nameof(WaterHeader));
        Tick();
        _ = _saveClocks(BerryPlotViewModel.WaterClock, BerryPlotViewModel.ReadyClock);
    }

    /// <summary>A click on the Ready title, the same.</summary>
    [RelayCommand]
    private void ToggleReadyClock()
    {
        BerryPlotViewModel.ReadyClock = !BerryPlotViewModel.ReadyClock;
        OnPropertyChanged(nameof(ReadyHeader));
        Tick();
        _ = _saveClocks(BerryPlotViewModel.WaterClock, BerryPlotViewModel.ReadyClock);
    }

    /// <summary>The clock: refreshes the cooldowns and says what has just come due.</summary>
    public void Tick()
    {
        var now = DateTimeOffset.Now;
        var dirty = false;

        foreach (var plot in Plots)
        {
            plot.Refresh(now);
            var setting = plot.Setting;
            var where = plot.HasWhere ? " (" + plot.Where + ")" : string.Empty;

            if (plot.IsHarvested)
            {
                continue;
            }

            if (plot.IsReady && !setting.ReadyNotified)
            {
                setting.ReadyNotified = true;
                dirty = true;
                Notify?.Invoke("🍒 Baies prêtes", $"{plot.Title}{where} : à récolter !");
            }
            else if (plot.NeedsWater)
            {
                var due = BerrySchedule.NextWatering(plot.Berry, setting.Planted, setting.Watered);

                var urgent = BerrySchedule.WaterUrgent(plot.Berry, setting.Planted, setting.Watered);

                if (setting.WaterNotified != due)
                {
                    setting.WaterNotified = due;
                    dirty = true;
                    Notify?.Invoke("💧 Arrosage", $"{plot.Title}{where} : c'est le moment d'arroser, avant {due.ToLocalTime():HH:mm}.");
                }
                else if (DateTimeOffset.Now >= urgent && setting.WaterUrgentNotified != due && urgent > BerrySchedule.WaterFrom(plot.Berry, setting.Planted, setting.Watered))
                {
                    setting.WaterUrgentNotified = due;
                    dirty = true;
                    Notify?.Invoke("💧 Arrosage urgent", $"{plot.Title}{where} : plus que 2 h pour arroser, avant {due.ToLocalTime():HH:mm}.");
                }
            }
        }

        Attention = Plots.Count(p => p.IsReady || p.NeedsWater);
        OnPropertyChanged(nameof(AttentionText));

        if (dirty)
        {
            _ = _save([.. _plots]);
        }
    }

    [RelayCommand]
    private void ShowCatalog() => IsCatalogShown = true;

    [RelayCommand]
    private void HideCatalog() => Search = string.Empty;

    [RelayCommand]
    private void Plant(BerryCardViewModel? card)
    {
        if (card is null)
        {
            return;
        }

        var setting = new BerryPlotSetting
        {
            Berry = card.Berry.Name,
            DeviceId = SelectedTablet?.DeviceId ?? string.Empty,
            Place = Place.Trim(),
            Count = Math.Clamp(Count, 1, 99),
            Planted = DateTimeOffset.Now,
        };

        if (WaterOnPlant)
        {
            setting.Watered = setting.Planted;
        }

        _plots.Add(setting);
        Plots.Add(Watch(new BerryPlotViewModel(setting, card.Berry, LabelOf(setting.DeviceId))));
        Search = string.Empty;
        Changed(save: true);
    }

    [RelayCommand]
    private void Water(BerryPlotViewModel? plot)
    {
        if (plot is null || !plot.IsGrowing)
        {
            return;
        }

        plot.Setting.Watered = DateTimeOffset.Now;
        Changed(save: true);
    }

    /// <summary>Harvested: the line stays, out of the cycle, until planted again.</summary>
    [RelayCommand]
    private void Harvest(BerryPlotViewModel? plot)
    {
        if (plot is null)
        {
            return;
        }

        plot.Setting.Harvested = true;
        Changed(save: true);
    }

    /// <summary>Planted again: a new cycle from now, watered too if that is the habit.</summary>
    [RelayCommand]
    private void Replant(BerryPlotViewModel? plot)
    {
        if (plot is null)
        {
            return;
        }

        var setting = plot.Setting;
        setting.Planted = DateTimeOffset.Now;
        setting.Watered = WaterOnPlant ? setting.Planted : null;
        setting.Harvested = false;
        setting.ReadyNotified = false;
        setting.WaterNotified = null;
        setting.WaterUrgentNotified = null;
        Changed(save: true);
    }

    /// <summary>One line back to nothing planted.</summary>
    [RelayCommand]
    private void Clear(BerryPlotViewModel? plot)
    {
        if (plot is null)
        {
            return;
        }

        Reset(plot.Setting);
        Changed(save: true);
    }

    private static void Reset(BerryPlotSetting setting)
    {
        setting.Harvested = true;
        setting.Watered = null;
        setting.ReadyNotified = true;
        setting.WaterNotified = null;
        setting.WaterUrgentNotified = null;
    }

    /// <summary>Every line back to nothing planted: the lines stay, the cycles go.</summary>
    [RelayCommand]
    private void ClearAll()
    {
        foreach (var plot in Plots)
        {
            var setting = plot.Setting;
            setting.Harvested = true;
            setting.Watered = null;
            setting.ReadyNotified = true;
            setting.WaterNotified = null;
            setting.WaterUrgentNotified = null;
        }

        Changed(save: true);
    }

    /// <summary>Every line planted again at once: a new cycle for all, from now.</summary>
    [RelayCommand]
    private void ReplantAll()
    {
        var now = DateTimeOffset.Now;

        foreach (var plot in Plots)
        {
            var setting = plot.Setting;
            setting.Planted = now;
            setting.Watered = WaterOnPlant ? now : null;
            setting.Harvested = false;
            setting.ReadyNotified = false;
            setting.WaterNotified = null;
            setting.WaterUrgentNotified = null;
        }

        Changed(save: true);
    }

    [RelayCommand]
    private void WaterAll()
    {
        var now = DateTimeOffset.Now;

        foreach (var plot in Plots.Where(p => p.IsGrowing))
        {
            plot.Setting.Watered = now;
        }

        Changed(save: true);
    }

    /// <summary>Harvested or pulled up: the line goes.</summary>
    [RelayCommand]
    private void Remove(BerryPlotViewModel? plot)
    {
        if (plot is null)
        {
            return;
        }

        _plots.Remove(plot.Setting);
        Plots.Remove(plot);
        Changed(save: true);
    }

    /// <summary>Planted earlier than the click: half an hour back each time.</summary>
    [RelayCommand]
    private void PlantedEarlier(BerryPlotViewModel? plot) => Shift(plot, TimeSpan.FromMinutes(-30));

    [RelayCommand]
    private void PlantedLater(BerryPlotViewModel? plot) => Shift(plot, TimeSpan.FromMinutes(30));

    private void Shift(BerryPlotViewModel? plot, TimeSpan by)
    {
        if (plot is null)
        {
            return;
        }

        var planted = plot.Setting.Planted + by;

        if (planted > DateTimeOffset.Now)
        {
            planted = DateTimeOffset.Now;
        }

        plot.Setting.Planted = planted;
        plot.Setting.ReadyNotified = false;
        plot.Setting.WaterNotified = null;
        Changed(save: true);
    }

    private void Changed(bool save)
    {
        UpdateSeedsNeeded();
        OnPropertyChanged(nameof(HasPlots));
        OnPropertyChanged(nameof(HasNoPlots));

        // No reordering: the lines stay where they were put (2026-11-24).
        Tick();

        if (save)
        {
            _ = _save([.. _plots]);
        }
    }

    internal static string SeedColor(Seed seed) => seed switch
    {
        Seed.Bitter => "#FF7BC86C",
        Seed.Dry => "#FF5AA9E6",
        Seed.Sour => "#FFF2D15C",
        Seed.Spicy => "#FFF08A5D",
        _ => "#FFF29AC8",
    };

    internal static string SeedName(Seed seed) => seed switch
    {
        Seed.Bitter => "Amère",
        Seed.Dry => "Sèche",
        Seed.Sour => "Acide",
        Seed.Spicy => "Épicée",
        _ => "Sucrée",
    };

    /// <summary>
    /// The player's own picture of a berry, if any: a PNG named after the
    /// berry, in English or French ("Cheri.png", "Ceriz.png"), in
    /// %LOCALAPPDATA%\KnfxHub\baies. Otherwise the drawn one.
    /// </summary>
    internal static string? PictureOf(Berry berry) => PictureNamed(berry.Name, berry.FrenchName) ?? BuiltIn(berry.Name);

    /// <summary>The icons drawn for Knfx-Hub, built in: original drawings, by English name.</summary>
    internal static string BuiltIn(string name) => $"pack://application:,,,/KnfxHub;component/assets/berries/{name}.png";

    /// <summary>The first of these names found as a PNG in the berries' folder.</summary>
    internal static string? PictureNamed(params string[] names)
    {
        try
        {
            var folder = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KnfxHub", "baies");

            foreach (var name in names)
            {
                var file = System.IO.Path.Combine(folder, name + ".png");

                if (System.IO.File.Exists(file))
                {
                    return file;
                }
            }
        }
        catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException or ArgumentException)
        {
            // Best effort: a failure here changes nothing the player could act on.
            System.Diagnostics.Debug.WriteLine(exception);
        }

        return null;
    }

    internal static string ColorOf(Berry berry) =>
        SeedColor(berry.Seeds.OrderByDescending(s => s.Count).First().Seed);
}
