namespace PkmHub.Core.Capture;

/// <summary>A wild Pokémon's status condition, as far as catching goes.</summary>
public enum CatchStatus
{
    None,
    Sleep,
    Freeze,
    Paralysis,
    Poison,
    Burn,
}

/// <summary>
/// The Poké Balls of PokeMMO whose effect does not depend on data the
/// calculator does not have (weight, speed, evolution, Pokédex). The
/// Master Ball is left out: it never fails.
/// </summary>
public enum CatchBall
{
    Poke,
    Great,
    Ultra,
    Safari,
    Net,
    Nest,
    Timer,
    Dive,
    Dusk,
    Quick,
    Heal,
    Premier,
    Luxury,
    Cherish,
    Lure,
}

/// <summary>Everything a throw depends on.</summary>
/// <param name="CatchRate">The species' catch rate, 3 to 255.</param>
/// <param name="HpFraction">Remaining HP over maximum HP, above 0 and at most 1.</param>
/// <param name="Status">The wild Pokémon's status condition.</param>
/// <param name="NetTarget">A Water or Bug Pokémon: the Net Ball's condition.</param>
/// <param name="Level">The wild Pokémon's level: the Nest Ball's condition.</param>
/// <param name="Turn">The battle turn, from 1: the Quick and Timer Balls' condition.</param>
/// <param name="NightOrCave">At night or in a cave: the Dusk Ball's condition.</param>
/// <param name="OnWater">Surfing or fishing: the Dive Ball's condition.</param>
/// <param name="Fishing">Hooked with a rod: the Lure Ball's condition.</param>
public sealed record CatchSituation(
    int CatchRate,
    double HpFraction,
    CatchStatus Status,
    bool NetTarget = false,
    int Level = 50,
    int Turn = 1,
    bool NightOrCave = false,
    bool OnWater = false,
    bool Fishing = false);

/// <summary>
/// The chance to catch a wild Pokémon in one throw, with the formula the
/// PokeMMO community uses (pokemmohub.com's catch calculator, as the player
/// copied it on 2026-11-29): X = (3M - 2H) / 3M × rate × ball × status,
/// certain above 255, otherwise four shake checks of 65536 / √√(255 / X)
/// out of 65536 each, so a chance of exactly X / 255. A first version used
/// three checks, as in the fifth-generation games, and showed chances too
/// high.
///
/// The ball bonuses are PokeMMO's own where they differ from the games
/// (Dusk ×2.5, Heal ×1.25, Premier ×1.5, Cherish ×2, Timer +0.3 a turn),
/// from the PokeMMO wiki's Poké Ball page, read on 2026-11-29.
/// </summary>
public static class CatchCalculator
{
    /// <summary>The status multiplier: 2.5 asleep or frozen, 1.5 paralysed, poisoned or burned.</summary>
    public static double StatusBonus(CatchStatus status) => status switch
    {
        CatchStatus.Sleep or CatchStatus.Freeze => 2.5,
        CatchStatus.Paralysis or CatchStatus.Poison or CatchStatus.Burn => 1.5,
        _ => 1,
    };

    /// <summary>The ball's multiplier in that situation.</summary>
    public static double BallBonus(CatchBall ball, CatchSituation situation)
    {
        ArgumentNullException.ThrowIfNull(situation);

        return ball switch
        {
            CatchBall.Great or CatchBall.Safari or CatchBall.Premier => 1.5,
            CatchBall.Ultra or CatchBall.Cherish => 2,
            CatchBall.Net => situation.NetTarget ? 3.5 : 1,
            CatchBall.Nest => Math.Clamp(7 - (0.2 * (situation.Level - 1)), 1, 4),
            CatchBall.Timer => Math.Min(4, 1 + (0.3 * (Math.Max(1, situation.Turn) - 1))),
            CatchBall.Dive => situation.OnWater ? 3.5 : 1,
            CatchBall.Dusk => situation.NightOrCave ? 2.5 : 1,
            CatchBall.Quick => situation.Turn <= 1 ? 5 : 1,
            CatchBall.Heal => 1.25,
            CatchBall.Lure => situation.Fishing ? 4 : 1,
            _ => 1,
        };
    }

    /// <summary>The chance, from 0 to 1, that one throw of that ball catches.</summary>
    public static double Chance(CatchBall ball, CatchSituation situation)
    {
        ArgumentNullException.ThrowIfNull(situation);

        var hp = Math.Clamp(situation.HpFraction, 0.0001, 1);
        var x = (3 - (2 * hp)) / 3 * situation.CatchRate * BallBonus(ball, situation) * StatusBonus(situation.Status);

        if (x > 255)
        {
            return 1;
        }

        // ((65536 / √√(255 / X)) / 65536)^4 = X / 255.
        return Math.Max(0, x) / 255;
    }

    /// <summary>
    /// How many throws give at least that chance of having caught it, or
    /// null when one throw is enough or none ever would be.
    /// </summary>
    public static int? ThrowsFor(double chance, double target = 0.9)
    {
        if (chance >= 1 || chance >= target)
        {
            return null;
        }

        if (chance <= 0)
        {
            return null;
        }

        return (int)Math.Ceiling(Math.Log(1 - target) / Math.Log(1 - chance));
    }
}
