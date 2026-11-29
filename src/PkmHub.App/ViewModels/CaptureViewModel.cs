using System.Collections.ObjectModel;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;

using PkmHub.Core.Capture;
using PkmHub.Core.Localization;

namespace PkmHub.App.ViewModels;

/// <summary>A Pokémon in the calculator's list, named in the interface's language.</summary>
public sealed record CaptureSpeciesChoice(string Name, CatchSpecies Species)
{
    // The theme's ComboBox shows the selected item as text, without
    // DisplayMemberPath: without this, it read "CaptureSpeciesChoice { ... }".
    public override string ToString() => Name;
}

/// <summary>A status condition in the calculator's list.</summary>
public sealed record CaptureStatusChoice(string Name, CatchStatus Status)
{
    // Same as above: the closed list showed "CaptureStatusChoice { Name = Aucun, ... }" (2026-11-29).
    public override string ToString() => Name;
}

/// <summary>One ball's line in the results, best first.</summary>
/// <param name="Name">The ball, in the interface's language.</param>
/// <param name="ChanceText">The chance of one throw, as a percentage.</param>
/// <param name="BarWidth">The bar's length in pixels, 0 to <see cref="CaptureViewModel.BarLength" />.</param>
/// <param name="ThrowsText">How many throws give 90 %, or that one is enough.</param>
/// <param name="IsBest">The first line: drawn in the accent colour.</param>
public sealed record CaptureBallRow(string Name, string ChanceText, double BarWidth, string ThrowsText, bool IsBest);

/// <summary>
/// The Capture tab: a Pokémon, its HP, its status and where the battle
/// is, and every PokeMMO ball ranked by its chance to catch it. Nothing
/// is saved: it is a calculator (2026-11-29).
/// </summary>
public sealed partial class CaptureViewModel : ObservableObject
{
    /// <summary>The length of a 100 % bar, in pixels.</summary>
    public const double BarLength = 180;

    private static readonly CatchBall[] BallsShown = Enum.GetValues<CatchBall>();

    /// <summary>Each ball's name key, written out so the key check sees them.</summary>
    private static string BallName(CatchBall ball) => Strings.Get(ball switch
    {
        CatchBall.Great => "CaptureBallGreat",
        CatchBall.Ultra => "CaptureBallUltra",
        CatchBall.Safari => "CaptureBallSafari",
        CatchBall.Net => "CaptureBallNet",
        CatchBall.Nest => "CaptureBallNest",
        CatchBall.Timer => "CaptureBallTimer",
        CatchBall.Dive => "CaptureBallDive",
        CatchBall.Dusk => "CaptureBallDusk",
        CatchBall.Quick => "CaptureBallQuick",
        CatchBall.Heal => "CaptureBallHeal",
        CatchBall.Premier => "CaptureBallPremier",
        CatchBall.Luxury => "CaptureBallLuxury",
        CatchBall.Cherish => "CaptureBallCherish",
        CatchBall.Lure => "CaptureBallLure",
        _ => "CaptureBallPoke",
    });

    public CaptureViewModel()
    {
        var culture = CultureInfo.CurrentUICulture;

        Species = [.. CatchSpeciesCatalog.All.Select(s => new CaptureSpeciesChoice(s.NameIn(culture), s))];

        Statuses =
        [
            new(Strings.Get("CaptureStatusNone"), CatchStatus.None),
            new(Strings.Get("CaptureStatusSleep"), CatchStatus.Sleep),
            new(Strings.Get("CaptureStatusFreeze"), CatchStatus.Freeze),
            new(Strings.Get("CaptureStatusParalysis"), CatchStatus.Paralysis),
            new(Strings.Get("CaptureStatusPoison"), CatchStatus.Poison),
            new(Strings.Get("CaptureStatusBurn"), CatchStatus.Burn),
        ];

        _selectedStatus = Statuses[0];
    }

    /// <summary>The 649 Pokémon, in Pokédex order.</summary>
    public IReadOnlyList<CaptureSpeciesChoice> Species { get; }

    public IReadOnlyList<CaptureStatusChoice> Statuses { get; }

    /// <summary>Every ball, best first, for the Pokémon chosen.</summary>
    public ObservableCollection<CaptureBallRow> Balls { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSpecies))]
    [NotifyPropertyChangedFor(nameof(CatchRateText))]
    private CaptureSpeciesChoice? _selectedSpecies;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HpText))]
    private double _hpPercent = 100;

    [ObservableProperty]
    private CaptureStatusChoice _selectedStatus;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LevelText))]
    private double _level = 20;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TurnText))]
    private double _turn = 1;

    [ObservableProperty]
    private bool _nightOrCave;

    [ObservableProperty]
    private bool _onWater;

    [ObservableProperty]
    private bool _fishing;

    public bool HasSpecies => SelectedSpecies is not null;

    public string CatchRateText =>
        SelectedSpecies is null ? string.Empty : Strings.Format("CaptureRate", SelectedSpecies.Species.CatchRate);

    public string HpText => Strings.Format("CapturePercent", (int)Math.Round(HpPercent));

    public string LevelText => ((int)Level).ToString(CultureInfo.CurrentCulture);

    public string TurnText => ((int)Turn).ToString(CultureInfo.CurrentCulture);

    partial void OnSelectedSpeciesChanged(CaptureSpeciesChoice? value) => Recompute();

    partial void OnHpPercentChanged(double value) => Recompute();

    partial void OnSelectedStatusChanged(CaptureStatusChoice value) => Recompute();

    partial void OnLevelChanged(double value) => Recompute();

    partial void OnTurnChanged(double value) => Recompute();

    partial void OnNightOrCaveChanged(bool value) => Recompute();

    partial void OnOnWaterChanged(bool value) => Recompute();

    partial void OnFishingChanged(bool value) => Recompute();

    private void Recompute()
    {
        Balls.Clear();

        if (SelectedSpecies is not { Species: var species })
        {
            return;
        }

        var situation = new CatchSituation(
            species.CatchRate,
            Math.Clamp(HpPercent, 1, 100) / 100,
            SelectedStatus?.Status ?? CatchStatus.None,
            species.NetTarget,
            (int)Level,
            (int)Turn,
            NightOrCave,
            OnWater,
            Fishing);

        var ranked = BallsShown
            .Select(ball => (ball, chance: CatchCalculator.Chance(ball, situation)))
            .OrderByDescending(r => r.chance)
            .ThenBy(r => r.ball)
            .ToList();

        for (var i = 0; i < ranked.Count; i++)
        {
            var (ball, chance) = ranked[i];
            var percent = chance * 100;
            var throws = CatchCalculator.ThrowsFor(chance);

            Balls.Add(new CaptureBallRow(
                BallName(ball),
                Strings.Format("CapturePercent", percent >= 99.95 ? "100" : percent.ToString(percent < 10 ? "0.0" : "0", CultureInfo.CurrentCulture)),
                percent * BarLength / 100,
                chance >= 1 ? Strings.Get("CaptureSure") : throws is int n ? Strings.Format("CaptureThrows", n) : string.Empty,
                i == 0));
        }
    }
}
