using System.Globalization;
using System.Text.Json;

namespace PkmHub.Core.Capture;

/// <summary>A Pokémon of the five regions, as the catch calculator needs it.</summary>
/// <param name="Number">The national Pokédex number, 1 to 649.</param>
/// <param name="CatchRate">The species' catch rate.</param>
/// <param name="NetTarget">Water or Bug type: the Net Ball works on it.</param>
/// <param name="English">The English name.</param>
/// <param name="French">The French name.</param>
/// <param name="Spanish">The Spanish name.</param>
public sealed record CatchSpecies(int Number, int CatchRate, bool NetTarget, string English, string French, string Spanish)
{
    /// <summary>The name in that language: French, Spanish, English otherwise.</summary>
    public string NameIn(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        return culture.TwoLetterISOLanguageName switch
        {
            "fr" => French,
            "es" => Spanish,
            _ => English,
        };
    }
}

/// <summary>
/// The 649 Pokémon of PokeMMO, with their catch rate. The table comes from
/// PokéAPI (BSD licence, see THIRD-PARTY-NOTICES.md) and travels inside the
/// assembly: the calculator works without a network.
/// </summary>
public static class CatchSpeciesCatalog
{
    private const string ResourceName = "PkmHub.Core.Capture.species.json";

    private static readonly Lazy<IReadOnlyList<CatchSpecies>> Loaded = new(Load);

    /// <summary>Every species, in Pokédex order.</summary>
    public static IReadOnlyList<CatchSpecies> All => Loaded.Value;

    private static List<CatchSpecies> Load()
    {
        using var stream = typeof(CatchSpeciesCatalog).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException(ResourceName + " is not embedded.");
        using var document = JsonDocument.Parse(stream);

        List<CatchSpecies> species = [];

        foreach (var row in document.RootElement.EnumerateArray())
        {
            species.Add(new CatchSpecies(
                row[0].GetInt32(),
                row[1].GetInt32(),
                row[2].GetInt32() == 1,
                row[3].GetString()!,
                row[4].GetString()!,
                row[5].GetString()!));
        }

        return species;
    }
}
