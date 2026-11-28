namespace KnfxHub.Core.Berries;

/// <summary>
/// What each berry does when held or used, as in the 5th-generation games
/// PokeMMO follows: shown when the pointer rests on a berry's icon.
/// </summary>
public static class BerryEffects
{
    private const string Ingredient = "Pas d'effet en combat : sert d'ingrédient (graines, Pokéblocs) et se revend.";
    private const string Pinch = "Tenue : quand les PV tombent à 25 % ou moins, ";
    private const string Resist = "Tenue : divise par deux les dégâts d'une attaque super efficace de type ";
    private const string Confuse = " (peut rendre confus si le Pokémon n'aime pas ce goût).";
    private const string Ev = " de 10 et augmente l'amitié.";

    private static readonly Dictionary<string, string> Effects = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Cheri"] = "Tenue : soigne la paralysie.",
        ["Chesto"] = "Tenue : réveille le Pokémon endormi.",
        ["Pecha"] = "Tenue : soigne l'empoisonnement.",
        ["Rawst"] = "Tenue : soigne la brûlure.",
        ["Aspear"] = "Tenue : dégèle le Pokémon.",
        ["Leppa"] = "Tenue : rend 10 PP à une capacité tombée à 0 PP.",
        ["Oran"] = "Tenue : rend 10 PV quand les PV passent sous la moitié.",
        ["Persim"] = "Tenue : soigne la confusion.",
        ["Lum"] = "Tenue : soigne n'importe quel problème de statut et la confusion.",
        ["Sitrus"] = "Tenue : rend 25 % des PV max quand les PV passent sous la moitié.",
        ["Figy"] = "Tenue : rend 1/8 des PV max quand les PV passent sous la moitié" + Confuse,
        ["Wiki"] = "Tenue : rend 1/8 des PV max quand les PV passent sous la moitié" + Confuse,
        ["Mago"] = "Tenue : rend 1/8 des PV max quand les PV passent sous la moitié" + Confuse,
        ["Aguav"] = "Tenue : rend 1/8 des PV max quand les PV passent sous la moitié" + Confuse,
        ["Iapapa"] = "Tenue : rend 1/8 des PV max quand les PV passent sous la moitié" + Confuse,
        ["Razz"] = Ingredient,
        ["Bluk"] = Ingredient,
        ["Nanab"] = Ingredient,
        ["Wepear"] = Ingredient,
        ["Pinap"] = Ingredient,
        ["Pomeg"] = "À donner : baisse les EV de PV" + Ev,
        ["Kelpsy"] = "À donner : baisse les EV d'Attaque" + Ev,
        ["Qualot"] = "À donner : baisse les EV de Défense" + Ev,
        ["Hondew"] = "À donner : baisse les EV d'Attaque Spéciale" + Ev,
        ["Grepa"] = "À donner : baisse les EV de Défense Spéciale" + Ev,
        ["Tamato"] = "À donner : baisse les EV de Vitesse" + Ev,
        ["Cornn"] = Ingredient,
        ["Magost"] = Ingredient,
        ["Rabuta"] = Ingredient,
        ["Nomel"] = Ingredient,
        ["Spelon"] = Ingredient,
        ["Pamtre"] = Ingredient,
        ["Watmel"] = Ingredient,
        ["Durin"] = Ingredient,
        ["Belue"] = Ingredient,
        ["Occa"] = Resist + "Feu.",
        ["Passho"] = Resist + "Eau.",
        ["Wacan"] = Resist + "Électrik.",
        ["Rindo"] = Resist + "Plante.",
        ["Yache"] = Resist + "Glace.",
        ["Chople"] = Resist + "Combat.",
        ["Kebia"] = Resist + "Poison.",
        ["Shuca"] = Resist + "Sol.",
        ["Coba"] = Resist + "Vol.",
        ["Payapa"] = Resist + "Psy.",
        ["Tanga"] = Resist + "Insecte.",
        ["Charti"] = Resist + "Roche.",
        ["Kasib"] = Resist + "Spectre.",
        ["Haban"] = Resist + "Dragon.",
        ["Colbur"] = Resist + "Ténèbres.",
        ["Babiri"] = Resist + "Acier.",
        ["Chilan"] = "Tenue : divise par deux les dégâts d'une attaque de type Normal.",
        ["Liechi"] = Pinch + "augmente l'Attaque.",
        ["Ganlon"] = Pinch + "augmente la Défense.",
        ["Salac"] = Pinch + "augmente la Vitesse.",
        ["Petaya"] = Pinch + "augmente l'Attaque Spéciale.",
        ["Apicot"] = Pinch + "augmente la Défense Spéciale.",
        ["Lansat"] = Pinch + "augmente le taux de coups critiques.",
        ["Starf"] = Pinch + "augmente fortement une statistique au hasard.",
        ["Enigma"] = "Tenue : rend 1/4 des PV max après une attaque super efficace.",
        ["Micle"] = Pinch + "la prochaine attaque est plus précise.",
        ["Custap"] = Pinch + "le Pokémon agit en premier au tour suivant.",
        ["Jaboca"] = "Tenue : si une attaque physique touche, l'attaquant perd 1/8 de ses PV.",
        ["Rowap"] = "Tenue : si une attaque spéciale touche, l'attaquant perd 1/8 de ses PV.",
    };

    public static string Of(Berry berry) => Effects.GetValueOrDefault(berry.Name, string.Empty);
}
