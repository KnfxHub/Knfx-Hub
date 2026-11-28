namespace KnfxHub.Core.Guides;

/// <summary>
/// "Meloetta": the 6-star raid, from Phobos's "Starfall" guide (PDF, English
/// version, 14/05/2026), its turn-by-turn table translated into French with
/// the game's French names; the boss's mechanics from the sheet the player
/// gave (2026-11-25). Four players, P1 to P4, one column each.
/// </summary>
public static class Meloetta
{
    public const string Text = """
        # Meloetta 6☆
        > Guide « Starfall » de Phobos, traduit en français
        > Équipe P1 : Raichu, Scarhino, Suicune, Colhomard, Flagadoss, Bétochef
        > Équipe P2 : M. Mime, Crocorible, Arcanin ( ou Entei ), Lançargot, Téraclope, Flagadoss
        > Équipe P3 : Crocorible, Brutapode, Pyrax, Colhomard, Symbios, Flagadoss
        > Équipe P4 : Jirachi, Corboss, Lançargot, Mushana, Symbios, Flagadoss
        > Vitesse des Flagadoss : [P1 : 67]  ·  [P2 : 63]  ·  [P3 : 72]  ·  [P4 : 76]
        > Vitesse des Colhomard : [P1 : 51]  ·  [P3 : 53]
        > Vitesse des Lançargot : [P2 : 52]  ·  [P4 : 89 ou plus]
        > Vitesse du Symbios : [P4 : 58]
        > Fiche Éoko : allié de Meloetta · cherche à rendre confus (vise en priorité le Flagadoss Benêt de P1)
        > Fiche Meloetta : 100 % : alternance Ténèbres / Insecte (jamais deux attaques du même type de suite, les attaques de statut ne comptent pas) · 85,9 % : Concert, 2 tours (seules les attaques sonores la touchent, +1 Atq. Spé et +1 Déf. Spé à qui réussit, aucun bonus si deux mêmes Pokémon frappent le même tour, échec si un même Pokémon est utilisé deux fois) · 75,9 % : Tempo, jusqu'à la fin (Vit. +2 = 558, sous Distorsion -6 = 69) · 66,9 % : Distorsion · 50,9 % : Chant Antique (gros dégâts sur tout le monde et sommeil, puis forme Danse) · 33,9 % : Distorsion à nouveau (une Distorsion lancée ensuite l'annule)
        > Fiche Brouhabam : allié de Meloetta · vise le Pokémon à la Déf. Spé la plus basse

        == Rotombourg ( Unys )
        * Meloetta 6☆ | P1 - P2 - P3 - P4
        T1 : Raichu | Air Veinard sur ton équipe / M. Mime | Tour de Magie sur Éoko / Crocorible | Dégommage sur Meloetta / Jirachi | Gravité sur tout le terrain
        i Meloetta : 96,4 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Raichu : Air Veinard, sur ton équipe (aucun coup critique ennemi pendant 5 tours).
        i P2 · M. Mime : Tour de Magie sur Éoko (lui donne le Mouchoir Choix, il reste bloqué sur une attaque).
        i P3 · Crocorible : Dégommage sur Meloetta (lance son Pic Venin, l'empoisonne).
        i P4 · Jirachi : Gravité, sur tout le terrain.
        i
        i Attention : recommencez si Meloetta vise Jirachi au lieu de Raichu.
        i
        i Bon à savoir : l'objet donné par M. Mime doit être un Mouchoir Choix, un autre objet change le comportement de l'ennemi.
        T2 : Scarhino | Mégacorne sur Meloetta / Crocorible | Assurance sur Meloetta / Brutapode | Mégacorne sur Meloetta / Jirachi | Rune Protect sur ton équipe
        i Meloetta : 84,4 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Scarhino : Mégacorne sur Meloetta.
        i P2 · Crocorible : Assurance sur Meloetta.
        i P3 · Brutapode : Mégacorne sur Meloetta.
        i P4 · Jirachi : Rune Protect, sur ton équipe (protège de la confusion et des statuts).
        i
        i Attention : recommencez si Éoko rend Crocorible confus et qu'il se blesse.
        T3 : Suicune | Aboiement sur les ennemis / Arcanin | Aboiement sur les ennemis / Pyrax | Bourdon sur Meloetta / Jirachi | Strido-Son sur Meloetta
        i Meloetta : 76,2 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Suicune : Aboiement, sur les ennemis (attaque sonore).
        i P2 · Arcanin ( ou Entei ) : Aboiement, sur les ennemis (attaque sonore).
        i P3 · Pyrax : Bourdon sur Meloetta (attaque sonore).
        i P4 · Jirachi : Strido-Son sur Meloetta (attaque sonore).
        i
        i Bon à savoir : c'est le Concert, seules les attaques sonores la touchent, et quatre Pokémon différents.
        i
        i Attention : recommencez si Meloetta ne met pas Jirachi K.O. en deux Rayon Chargé.
        T4 : Suicune | À la Queue sur Meloetta / Lançargot | Mégacorne sur Meloetta / Pyrax | Bourdon sur Meloetta / Corboss | Assurance sur Meloetta
        i Meloetta : 65,5 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Suicune : À la Queue sur Meloetta (elle agit en dernier).
        i P2 · Lançargot : Mégacorne sur Meloetta.
        i P3 · Pyrax : Bourdon sur Meloetta.
        i P4 · Corboss : Assurance sur Meloetta.
        i
        i Attention : recommencez si Lançargot tombe.
        T5 : Colhomard | Dégommage sur Meloetta / Lançargot | Piqûre sur Meloetta / Colhomard | Dégommage sur Meloetta / Lançargot | Mégacorne sur Meloetta
        i Meloetta : 49,9 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Colhomard : Dégommage sur Meloetta (lance sa Balle Fer).
        i P2 · Lançargot : Piqûre sur Meloetta.
        i P3 · Colhomard : Dégommage sur Meloetta (lance sa Balle Fer).
        i P4 · Lançargot : Mégacorne sur Meloetta.
        i
        i Attention : recommencez si Meloetta ne change pas de forme avec au moins +4 en Atq. Spé.
        T6 : Flagadoss | Boost sur Meloetta / Téraclope | Dégommage sur Meloetta / Symbios | Protection sur ton équipe / Mushana | Air Veinard sur ton équipe
        i Meloetta : 44,5 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Flagadoss : Boost sur Meloetta (copie ses hausses de stats).
        i P2 · Téraclope : Dégommage sur Meloetta (lance son Orbe Flamme, la brûle).
        i P3 · Symbios : Protection, sur ton équipe (moins de dégâts physiques).
        i P4 · Mushana : Air Veinard, sur ton équipe (aucun coup critique ennemi).
        i
        i Attention : recommencez si Meloetta met Symbios K.O.
        T7 : Flagadoss | Psyko sur Meloetta / Flagadoss | Boost sur Meloetta / Symbios | Rune Protect sur ton équipe / Mushana | Gravité sur tout le terrain
        i Meloetta : 38,8 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Flagadoss : Psyko sur Meloetta.
        i P2 · Flagadoss : Boost sur Meloetta (copie ses hausses de stats).
        i P3 · Symbios : Rune Protect, sur ton équipe (protège de la confusion et des statuts).
        i P4 · Mushana : Gravité, sur tout le terrain.
        i
        i Attention : le Flagadoss de P2 doit être plus lent que celui de P1.
        T8 : Flagadoss | Psyko sur Meloetta / Flagadoss | Exploforce sur Meloetta / Flagadoss | Distorsion sur tout le terrain / Symbios | Charme sur Meloetta
        i Meloetta : 26,2 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Flagadoss : Psyko sur Meloetta.
        i P2 · Flagadoss : Exploforce sur Meloetta.
        i P3 · Flagadoss : Distorsion, sur tout le terrain.
        i P4 · Symbios : Charme sur Meloetta (baisse fort son Attaque).
        i
        i Attention : Symbios doit être plus lent que les Flagadoss de P1 et P2.
        T9 : Flagadoss | Mur de Fer sur lui-même / Flagadoss | Exploforce sur Meloetta / Flagadoss | Boost sur le Flagadoss de P2 / Flagadoss | Boost sur le Flagadoss de P3
        i Meloetta : 22,2 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Flagadoss : Mur de Fer, sur lui-même (hausse forte de sa Défense).
        i P2 · Flagadoss : Exploforce sur Meloetta.
        i P3 · Flagadoss : Boost sur le Flagadoss de P2 (copie ses hausses de stats).
        i P4 · Flagadoss : Boost sur le Flagadoss de P3 (copie ses hausses de stats).
        i
        i Ce qui doit arriver : Meloetta vise en priorité le Flagadoss de P4.
        T10 : Flagadoss | Paresse sur lui-même / Flagadoss | Boost sur n'importe qui / Flagadoss | Psyko sur Meloetta / Flagadoss | Exploforce sur Meloetta
        i Meloetta : 11,9 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Flagadoss : Paresse, sur lui-même (récupère des PV).
        i P2 · Flagadoss : Boost, sur n'importe qui.
        i P3 · Flagadoss : Psyko sur Meloetta.
        i P4 · Flagadoss : Exploforce sur Meloetta.
        i
        i Ce qui doit arriver : Meloetta s'acharne sur P1 ce tour-ci, P4 a le champ libre.
        T11 : Bétochef | Close Combat sur Meloetta / Flagadoss | Psyko sur Meloetta / Flagadoss | Exploforce sur Meloetta / Flagadoss | Psyko sur Meloetta
        i Dernier tour.
        i
        i Ce que fait chaque joueur :
        i P1 · Bétochef : Close Combat sur Meloetta.
        i P2 · Flagadoss : Psyko sur Meloetta.
        i P3 · Flagadoss : Exploforce sur Meloetta.
        i P4 · Flagadoss : Psyko sur Meloetta.
        i
        i Ce qui doit arriver : Meloetta est K.O.
        """;

    /// <summary>The guide, read from <see cref="Text" />.</summary>
    public static Guide Load() => GuideParser.Parse(Text);
}
