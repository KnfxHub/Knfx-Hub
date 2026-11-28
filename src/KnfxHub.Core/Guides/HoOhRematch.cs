namespace KnfxHub.Core.Guides;

/// <summary>
/// "Ho-Oh Rematch": Biel's guide on the PokeMMO forum (topic 186374),
/// translated into French with the game's French names, written the same
/// way as <see cref="GymRerunVeteran" />.
/// </summary>
public static class HoOhRematch
{
    public const string Text = """
        # Ho-Oh Rematch
        > Guide de Biel ( forum PokeMMO ), traduit en français
        @ Lugulabre
        @ Motisma
        @ Séléroc

        == Tour Carillon
        * Ho-Oh | Lugulabre - Motisma - Séléroc
        T1 : Rune Protect / Machination / Abri
        T2 : Abri / Machination / Distorsion
        T3 : Échanger avec Séléroc / Entei, Raikou : Puissance Cachée | Suicune : Tonnerre / Boost sur Motisma
        T4 : Échanger avec Séléroc / Entei, Raikou : Puissance Cachée | Suicune : Tonnerre / Rayon Gemme sur Ho-Oh
        T5 : Échanger avec Séléroc / Tonnerre / Rayon Gemme sur Ho-Oh
        T6 : Échanger avec Séléroc / Entei, Raikou : Puissance Cachée | Suicune : Tonnerre / Rayon Gemme
        T7 : Échanger avec Séléroc / Mur Lumière / Distorsion
        T8 : Boost sur Motisma / Machination / Rayon Gemme
        T9 : Ball'Ombre / Tonnerre / Rayon Gemme
        T10 : Attaquer Ho-Oh avec les deux Pokémon qui restent
        ? À savoir
        Chaque colonne est l'action du Pokémon, quelle que soit sa place : Lugulabre et Séléroc échangent leur place à chaque tour de T3 à T7.
        Boost sur Motisma : pour copier ses stats.
        Tour 6 : Séléroc ne doit pas faire de coup critique, sinon Ho-Oh tombe trop tôt.
        Fin du tour 9 : Ho-Oh met souvent un de tes Pokémon K.O. Pas grave, finis-le au tour 10 avec les deux qui restent.
        """;

    /// <summary>The guide, read from <see cref="Text" />.</summary>
    public static Guide Load() => GuideParser.Parse(Text);
}
