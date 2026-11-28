namespace KnfxHub.Core.Guides;

/// <summary>One guide on offer: what the list shows, and how to read it.</summary>
/// <remarks>
/// A guide with a <c>Cooldown</c> is a fight that comes back: once one of its
/// cards is ticked, the wait starts, and when it is over the ticks clear by
/// themselves, ready for the next time.
/// </remarks>
/// <remarks>A <c>Stepped</c> guide shows its table one turn at a time, with arrows: the raids.</remarks>
public sealed record GuideEntry(string Id, string Title, string Description, Func<Guide> Load, TimeSpan? Cooldown = null, bool Stepped = false);

/// <summary>
/// Every guide the Guides tab offers, in the order shown. A new guide is a
/// new text like <see cref="GymRerunVeteran" /> and one line here.
/// </summary>
public static class GuideCatalog
{
    /// <summary>A raid comes back three months after it is beaten: ninety days.</summary>
    public static readonly TimeSpan RaidCooldown = TimeSpan.FromDays(90);

    public static IReadOnlyList<GuideEntry> All { get; } =
    [
        new GuideEntry(
            "gym-rerun-veteran",
            "Gym Rerun 6 Pillars - Vétéran",
            "29 arènes · Hoenn, Kanto, Sinnoh, Johto, Unys",
            GymRerunVeteran.Load),
        new GuideEntry(
            "ho-oh-rematch",
            "Ho-Oh Rematch",
            "Rosalia, Tour Carillon - Johto",
            HoOhRematch.Load,
            TimeSpan.FromDays(7)),
        new GuideEntry(
            "dresseur-red",
            "Dresseur Red",
            "Mont Argenté - Johto",
            TrainerRed.Load,
            TimeSpan.FromDays(7)),
        new GuideEntry(
            "heatran",
            "Heatran 6☆",
            "Mont Abrupt - Sinnoh",
            Heatran.Load,
            RaidCooldown,
            Stepped: true),
        new GuideEntry(
            "cresselia",
            "Cresselia 6☆",
            "Île Pleine Lune - Sinnoh",
            Cresselia.Load,
            RaidCooldown,
            Stepped: true),
        new GuideEntry(
            "meloetta",
            "Meloetta 6☆",
            "Rotombourg - Unys",
            Meloetta.Load,
            RaidCooldown,
            Stepped: true),
        new GuideEntry(
            "cobalion",
            "Cobaltium 6☆",
            "Espace Guide - Unys",
            Cobalion.Load,
            RaidCooldown,
            Stepped: true),
        new GuideEntry(
            "terrakion",
            "Terrakium 6☆",
            "Route Victoire - Unys",
            Terrakion.Load,
            RaidCooldown,
            Stepped: true),
        new GuideEntry(
            "virizion",
            "Viridium 6☆",
            "Forêt d'Empoigne - Unys",
            Virizion.Load,
            RaidCooldown,
            Stepped: true),
    ];
}
