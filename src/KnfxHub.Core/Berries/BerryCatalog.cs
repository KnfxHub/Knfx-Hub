namespace KnfxHub.Core.Berries;

/// <summary>The five seed flavours a berry is planted from.</summary>
public enum Seed
{
    Bitter,
    Dry,
    Sour,
    Spicy,
    Sweet,
}

/// <summary>How many seeds of one flavour a berry takes.</summary>
public sealed record SeedCount(Seed Seed, int Count);

/// <summary>One berry: its growing time and what it gives back.</summary>
public sealed record Berry(string Name, string FrenchName, int GrowHours, int MinYield, int MaxYield, IReadOnlyList<SeedCount> Seeds)
{
    /// <summary>The name as the French game says it: "Baie Ceriz".</summary>
    public string DisplayName => "Baie " + FrenchName;

    public TimeSpan GrowTime => TimeSpan.FromHours(GrowHours);

    /// <summary>
    /// The watering cooldowns, as PokeMMO's berry guides give them: the
    /// short berries (16 to 20 h) want a first watering within 7 h, then one
    /// every 12 h; the long ones (42 h and more) within 8 h, then every 15 h.
    /// </summary>
    public TimeSpan FirstWatering => TimeSpan.FromHours(GrowHours <= 20 ? 7 : 8);

    public TimeSpan WateringCooldown => TimeSpan.FromHours(GrowHours <= 20 ? 12 : 15);

    /// <summary>
    /// When the reminder comes: two hours before each limit, so there is
    /// time to get to the plants. Only the guide's limits, no one's own
    /// rotation (2026-11-24).
    /// </summary>
    public static readonly TimeSpan Warning = TimeSpan.FromHours(2);
}

/// <summary>
/// Every berry PokeMMO grows, as PokeMMO Hub's Berries Helper lists them
/// (pokemmohub.com/tools/berries, read 2026-11-24), with the French
/// game's names: those the site gives in French, the others from the games.
/// </summary>
public static class BerryCatalog
{
    public static IReadOnlyList<Berry> All { get; } =
    [
        new("Aguav", "Gowav", 20, 4, 7, [new(Seed.Bitter, 4)]),
        new("Apicot", "Abriko", 67, 10, 13, [new(Seed.Dry, 2), new(Seed.Sour, 2), new(Seed.Spicy, 1)]),
        new("Aspear", "Willia", 16, 3, 6, [new(Seed.Sour, 3)]),
        new("Babiri", "Babiri", 42, 7, 9, [new(Seed.Dry, 2), new(Seed.Spicy, 3)]),
        new("Belue", "Myrte", 42, 7, 9, [new(Seed.Sour, 4), new(Seed.Spicy, 1)]),
        new("Bluk", "Remu", 16, 3, 6, [new(Seed.Dry, 1), new(Seed.Sweet, 2)]),
        new("Charti", "Charti", 42, 7, 9, [new(Seed.Dry, 3), new(Seed.Spicy, 2)]),
        new("Cheri", "Ceriz", 16, 3, 6, [new(Seed.Spicy, 3)]),
        new("Chesto", "Maron", 16, 3, 6, [new(Seed.Dry, 3)]),
        new("Chilan", "Zalis", 42, 7, 9, [new(Seed.Dry, 3), new(Seed.Sweet, 2)]),
        new("Chople", "Pomroz", 42, 7, 9, [new(Seed.Bitter, 2), new(Seed.Spicy, 3)]),
        new("Coba", "Cobaba", 42, 7, 9, [new(Seed.Bitter, 3), new(Seed.Dry, 2)]),
        new("Colbur", "Lampou", 42, 7, 9, [new(Seed.Sour, 3), new(Seed.Spicy, 2)]),
        new("Cornn", "Siam", 20, 4, 7, [new(Seed.Dry, 3), new(Seed.Sweet, 1)]),
        new("Custap", "Chérim", 44, 7, 10, [new(Seed.Bitter, 2), new(Seed.Sweet, 4)]),
        new("Durin", "Durin", 42, 7, 9, [new(Seed.Bitter, 4), new(Seed.Sour, 1)]),
        new("Enigma", "Enigma", 42, 7, 10, [new(Seed.Dry, 2), new(Seed.Spicy, 4)]),
        new("Figy", "Figuy", 20, 4, 7, [new(Seed.Spicy, 4)]),
        new("Ganlon", "Lingan", 67, 10, 13, [new(Seed.Bitter, 2), new(Seed.Dry, 2), new(Seed.Sweet, 1)]),
        new("Grepa", "Resin", 44, 7, 9, [new(Seed.Sour, 3), new(Seed.Sweet, 1)]),
        new("Haban", "Fraigo", 42, 7, 9, [new(Seed.Bitter, 3), new(Seed.Sweet, 2)]),
        new("Hondew", "Lonme", 44, 7, 9, [new(Seed.Bitter, 3), new(Seed.Dry, 1)]),
        new("Iapapa", "Papaya", 20, 4, 7, [new(Seed.Sour, 4)]),
        new("Jaboca", "Jaboca", 44, 7, 10, [new(Seed.Bitter, 4), new(Seed.Sour, 2)]),
        new("Kasib", "Sédra", 42, 7, 9, [new(Seed.Dry, 2), new(Seed.Sweet, 3)]),
        new("Kebia", "Kébia", 42, 7, 9, [new(Seed.Dry, 3), new(Seed.Sour, 2)]),
        new("Kelpsy", "Alga", 44, 7, 9, [new(Seed.Dry, 3), new(Seed.Sour, 1)]),
        new("Lansat", "Lansat", 67, 11, 13, [new(Seed.Sour, 2), new(Seed.Spicy, 2), new(Seed.Sweet, 2)]),
        new("Leppa", "Mepo", 20, 5, 7, [new(Seed.Bitter, 1), new(Seed.Spicy, 2), new(Seed.Sweet, 1)]),
        new("Liechi", "Lichii", 67, 10, 13, [new(Seed.Dry, 1), new(Seed.Spicy, 2), new(Seed.Sweet, 2)]),
        new("Lum", "Prine", 44, 7, 10, [new(Seed.Dry, 2), new(Seed.Spicy, 2), new(Seed.Sweet, 2)]),
        new("Mago", "Mago", 20, 4, 7, [new(Seed.Sweet, 4)]),
        new("Magost", "Mangou", 20, 4, 7, [new(Seed.Bitter, 1), new(Seed.Sweet, 3)]),
        new("Micle", "Micle", 44, 7, 10, [new(Seed.Dry, 4), new(Seed.Sweet, 2)]),
        new("Nanab", "Nanab", 16, 3, 6, [new(Seed.Bitter, 1), new(Seed.Sweet, 2)]),
        new("Nomel", "Tronci", 20, 4, 7, [new(Seed.Sour, 3), new(Seed.Spicy, 1)]),
        new("Occa", "Chocco", 42, 7, 9, [new(Seed.Spicy, 3), new(Seed.Sweet, 2)]),
        new("Oran", "Oran", 16, 3, 6, [new(Seed.Bitter, 1), new(Seed.Dry, 1), new(Seed.Sour, 1)]),
        new("Pamtre", "Palma", 42, 7, 9, [new(Seed.Dry, 4), new(Seed.Sweet, 1)]),
        new("Passho", "Pocpoc", 42, 7, 9, [new(Seed.Bitter, 2), new(Seed.Dry, 3)]),
        new("Payapa", "Yapap", 42, 7, 9, [new(Seed.Sour, 3), new(Seed.Sweet, 2)]),
        new("Pecha", "Pêcha", 16, 3, 6, [new(Seed.Sweet, 3)]),
        new("Persim", "Kika", 16, 3, 6, [new(Seed.Dry, 1), new(Seed.Spicy, 1), new(Seed.Sweet, 1)]),
        new("Petaya", "Pitaye", 67, 10, 13, [new(Seed.Bitter, 2), new(Seed.Sour, 1), new(Seed.Spicy, 2)]),
        new("Pinap", "Nanana", 16, 3, 6, [new(Seed.Sour, 2), new(Seed.Spicy, 1)]),
        new("Pomeg", "Grena", 44, 7, 9, [new(Seed.Bitter, 1), new(Seed.Spicy, 3)]),
        new("Qualot", "Qualot", 44, 7, 9, [new(Seed.Spicy, 1), new(Seed.Sweet, 3)]),
        new("Rabuta", "Rabuta", 20, 4, 7, [new(Seed.Bitter, 3), new(Seed.Sour, 1)]),
        new("Rawst", "Fraive", 16, 3, 6, [new(Seed.Bitter, 3)]),
        new("Razz", "Framby", 16, 3, 6, [new(Seed.Dry, 2), new(Seed.Spicy, 1)]),
        new("Rindo", "Ratam", 42, 7, 9, [new(Seed.Bitter, 3), new(Seed.Spicy, 2)]),
        new("Rowap", "Pommo", 44, 7, 10, [new(Seed.Sour, 4), new(Seed.Spicy, 2)]),
        new("Salac", "Sailak", 67, 10, 13, [new(Seed.Bitter, 1), new(Seed.Sour, 2), new(Seed.Sweet, 2)]),
        new("Shuca", "Jouca", 42, 7, 9, [new(Seed.Spicy, 2), new(Seed.Sweet, 3)]),
        new("Sitrus", "Sitrus", 44, 7, 10, [new(Seed.Bitter, 2), new(Seed.Sour, 2), new(Seed.Sweet, 2)]),
        new("Spelon", "Kiwan", 42, 7, 9, [new(Seed.Dry, 1), new(Seed.Spicy, 4)]),
        new("Starf", "Frista", 67, 11, 13, [new(Seed.Bitter, 2), new(Seed.Dry, 2), new(Seed.Sweet, 2)]),
        new("Tamato", "Tamato", 44, 7, 9, [new(Seed.Dry, 1), new(Seed.Spicy, 3)]),
        new("Tanga", "Panga", 42, 7, 9, [new(Seed.Sour, 2), new(Seed.Spicy, 3)]),
        new("Wacan", "Parma", 42, 7, 9, [new(Seed.Sour, 2), new(Seed.Sweet, 3)]),
        new("Watmel", "Stekpa", 42, 7, 9, [new(Seed.Bitter, 1), new(Seed.Sweet, 4)]),
        new("Wepear", "Repoi", 16, 3, 6, [new(Seed.Bitter, 1), new(Seed.Sour, 2)]),
        new("Wiki", "Wiki", 20, 4, 7, [new(Seed.Dry, 4)]),
        new("Yache", "Nanone", 42, 7, 9, [new(Seed.Dry, 2), new(Seed.Sour, 3)]),
    ];

    public static Berry? Find(string name) =>
        All.FirstOrDefault(b => string.Equals(b.Name, name, StringComparison.OrdinalIgnoreCase));
}
