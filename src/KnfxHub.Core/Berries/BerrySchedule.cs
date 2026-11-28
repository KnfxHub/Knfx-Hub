namespace KnfxHub.Core.Berries;

/// <summary>Where a planted berry stands at a given moment.</summary>
public enum BerryState
{
    Growing,
    NeedsWater,
    Ready,
}

/// <summary>
/// The cooldowns of one planting: when it is ready, when it next wants
/// water. Pure arithmetic on the planting and watering times.
/// </summary>
public static class BerrySchedule
{
    public static DateTimeOffset ReadyAt(Berry berry, DateTimeOffset planted) => planted + berry.GrowTime;

    /// <summary>
    /// 7 h after it ripens, a plant's harvest starts to shrink, until it
    /// withers (PokeMMO forum, [FR] Guide des baies).
    /// </summary>
    public static readonly TimeSpan HarvestWindow = TimeSpan.FromHours(7);

    public static DateTimeOffset HarvestBy(Berry berry, DateTimeOffset planted) => ReadyAt(berry, planted) + HarvestWindow;

    /// <summary>When the next watering is due: the first cooldown from planting, then the cooldown from the last watering.</summary>
    public static DateTimeOffset NextWatering(Berry berry, DateTimeOffset planted, DateTimeOffset? watered) =>
        watered is { } last ? last + berry.WateringCooldown : planted + berry.FirstWatering;

    /// <summary>
    /// When the next watering's window opens, and its first reminder: 8 h
    /// after a watering for the 12 h berries, 11 h for the 15 h ones, so 4 h
    /// before the limit (the mid-cycle watering, 2026-11-24). Before the
    /// first watering, two hours before its limit.
    /// </summary>
    public static DateTimeOffset WaterFrom(Berry berry, DateTimeOffset planted, DateTimeOffset? watered) =>
        watered is { } last
            ? last + berry.WateringCooldown - TimeSpan.FromHours(4)
            : NextWatering(berry, planted, watered) - Berry.Warning;

    /// <summary>The late reminder: two hours before the limit.</summary>
    public static DateTimeOffset WaterUrgent(Berry berry, DateTimeOffset planted, DateTimeOffset? watered) =>
        NextWatering(berry, planted, watered) - Berry.Warning;

    /// <summary>
    /// The water left, in drops out of 5, as the game shows it. An
    /// estimate from the clock, as seen in the game (2026-11-28): a fresh
    /// plant shows 2 drops, gone by its first watering limit, 7 or 8 h
    /// later; a watering brings it to 5, all gone when the next one falls
    /// due, 12 or 15 h later.
    ///
    /// Until 2026-11-28 the 5 drops lasted 17 h or more, far slower than the
    /// game: 8 h 45 after a watering it showed 1 drop where the app still
    /// showed 3.
    /// </summary>
    public static double DropsAt(Berry berry, DateTimeOffset planted, DateTimeOffset? watered, DateTimeOffset now)
    {
        var (from, start, lasts) = watered is { } last
            ? (last, 5.0, berry.WateringCooldown)
            : (planted, 2.0, berry.FirstWatering);
        var left = start - ((now - from) / lasts * start);
        return Math.Clamp(left, 0, 5);
    }

    public static BerryState StateAt(Berry berry, DateTimeOffset planted, DateTimeOffset? watered, DateTimeOffset now)
    {
        if (now >= ReadyAt(berry, planted))
        {
            return BerryState.Ready;
        }

        // Wants water from two hours before the limit, as long as the limit
        // falls before it ripens.
        var due = NextWatering(berry, planted, watered);
        var from = WaterFrom(berry, planted, watered);
        return due < ReadyAt(berry, planted) && now >= from ? BerryState.NeedsWater : BerryState.Growing;
    }
}
