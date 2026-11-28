namespace KnfxHub.Core.Guides;

/// <summary>
/// "Viridium": the 6-star raid, from "Bird Up 3.0" by Jejgunz (The Council),
/// its turn table and explanations translated into French with the game's
/// French names; boss and allies from its "Opponent Info" tab (2026-11-25).
/// Four players, P1 to P4.
/// </summary>
public static class Virizion
{
    public const string Text = """
        # Viridium 6☆
        > Guide « Bird Up 3.0 » de Jejgunz ( The Council ), traduit en français
        > Équipe P1 : Lippoutou, Airmure, Étouraptor, Scorvol, Métalosse, Carchacrok
        > Équipe P2 : Lippoutou, Airmure, Étouraptor, Scorvol, Métalosse, Carchacrok
        > Équipe P3 : Lippoutou, Airmure, Étouraptor, Scorvol, Lumivole, Carchacrok
        > Équipe P4 : Coatox, Airmure, Étouraptor, Lippoutou, Métalosse, Carchacrok
        > Talents : Lippoutou et Lumivole Benêt · Étouraptor Intimidation ( P1, P2 ), Téméraire ( P3, P4 ) · Carchacrok Peau Dure · Coatox Anticipation ou Peau Sèche
        > Ad gauche : Gallame, Canarticho, Jungko, Clamiral, Insécateur, Absol
        > Ad : Gallame, Canarticho, Jungko, Clamiral, Insécateur, Absol
        > Fiche Viridium : Cœur Noble · Baie Lichii · Vit. 315 · Lame Sainte☆, Lame-Feuille☆, Lame de Roc☆, Plaie-Croix☆ · 100 % : agit toujours en premier, sauf contre un Pokémon au talent Benêt plus rapide que lui (pas pour ses alliés) · 86 % : Mur Lumière (deux Casse-Brique ou Anti-Brume pour le casser) · 76 % : efficacité des types normale puis inversée, un tour sur deux · 61 % : Danse-Lames · 41 % : Protection (deux Casse-Brique ou Anti-Brume pour la casser) · 26 % : 5 actions par tour au lieu de 4
        > Fiche Gallame : Tranchant · Ceinture Pro · Vit. 253 · Lame Sainte, Tranche-Nuit, Plaie-Croix, Coupe Psycho
        > Fiche Canarticho : Acharné · Bâton · Vit. 213 · Tranche, Aéropique, Lame-Feuille, Tranche-Nuit
        > Fiche Jungko : Engrais · Ceinture Force · Vit. 333 · Tranche-Nuit, Plaie-Croix, Lame-Feuille, Poison-Croix
        > Fiche Clamiral : Torrent · Joyau Eau · Vit. 233 · Lame d'Air, Coqui-Lame, Lame Sainte, Plaie-Croix
        > Fiche Insécateur : Technicien · Poudre Argentée · Vit. 303 · Coupe Psycho, Aéropique, Tranche-Nuit, Plaie-Croix
        > Fiche Absol : Chanceux · Orbe Vie · Vit. 243 · Coupe Psycho, Tranche-Nuit, Aéropique, Plaie-Croix

        == Forêt d'Empoigne ( Unys )
        * Viridium 6☆ | P1 - P2 - P3 - P4
        T1 : Lippoutou | Air Veinard sur ton équipe / Lippoutou | Protection sur ton équipe / Lippoutou | Tour de Magie sur Viridium / Coatox | Aéropique sur Viridium
        i Viridium : 100 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Lippoutou : Air Veinard, sur ton équipe (aucun coup critique ennemi pendant 5 tours).
        i P2 · Lippoutou : Protection, sur ton équipe (moins de dégâts physiques).
        i P3 · Lippoutou : Tour de Magie sur Viridium (lui donne son objet).
        i P4 · Coatox : Aéropique sur Viridium.
        i
        i Ce qui doit arriver : les trois Lippoutou tombent. Coatox ne prend que le Tranche-Nuit de Canarticho.
        i
        i Attention : les Lippoutou doivent avoir le talent Benêt.
        T2 : Airmure | Rapace sur Viridium / Airmure | Rapace sur Viridium / Airmure | Rapace sur Viridium / Coatox | Aéropique sur Viridium
        i Viridium : ~96,4 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Airmure : Rapace sur Viridium.
        i P2 · Airmure : Rapace sur Viridium.
        i P3 · Airmure : Rapace sur Viridium.
        i P4 · Coatox : Aéropique sur Viridium.
        i
        i Résumé du tour :
        i Viridium vise Coatox, qui frappe quand même puis tombe sous Canarticho. Les Airmure ne prennent qu'une attaque de Gallame, plus le contrecoup et l'Orbe Vie.
        i
        i Attention : Coatox doit être plus rapide que Canarticho.
        T3 : Airmure | Rapace sur Viridium / Airmure | Rapace sur Viridium / Airmure | Rapace sur Viridium / Airmure | Rapace sur Viridium
        i Viridium : ~80,7 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Airmure : Rapace sur Viridium.
        i P2 · Airmure : Rapace sur Viridium.
        i P3 · Airmure : Rapace sur Viridium.
        i P4 · Airmure : Rapace sur Viridium.
        i
        i Ce qui doit arriver : l'Airmure de P4 est la cible principale, mais tout le monde tient jusqu'à la fin du tour.
        T4 : Airmure | n'importe quelle attaque / Airmure | n'importe quelle attaque / Airmure | n'importe quelle attaque / Airmure | n'importe quelle attaque
        i Viridium : ~64,1 %.
        i
        i Ce que fait chaque joueur :
        i Tout le monde : n'importe quelle attaque, les Airmure tombent avant d'agir.
        i
        i Ce qui doit arriver : tout le monde tombe. C'est voulu.
        i
        i Attention : si un Airmure tient, il n'a pas son Orbe Vie.
        T5 : Étouraptor | Rapace sur Viridium / Étouraptor | Rapace sur Viridium / Étouraptor | Rapace sur Viridium / Étouraptor | Rapace sur Viridium
        i Viridium : ~63,6 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Étouraptor : Rapace sur Viridium.
        i P2 · Étouraptor : Rapace sur Viridium.
        i P3 · Étouraptor : Rapace sur Viridium.
        i P4 · Étouraptor : Rapace sur Viridium.
        i
        i Résumé du tour :
        i Les Étouraptor de P1 et P2 baissent l'Attaque des ennemis en entrant (Intimidation), ceux de P3 et P4 non. Les cibles sont au hasard, mais la Baie Charti fait tenir chaque Étouraptor.
        i
        i Attention : si Canarticho gagne un bonus (Acharné) ou si Viridium n'est pas à -2 en Attaque, les talents ne sont pas bons.
        T6 : Étouraptor | Tout ou Rien sur Viridium / Étouraptor | Tout ou Rien sur Viridium / Étouraptor | Tout ou Rien sur Viridium / Étouraptor | Tout ou Rien sur Viridium
        i Viridium : ~47,1 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Étouraptor : Tout ou Rien sur Viridium.
        i P2 · Étouraptor : Tout ou Rien sur Viridium.
        i P3 · Étouraptor : Tout ou Rien sur Viridium.
        i P4 · Étouraptor : Tout ou Rien sur Viridium.
        i
        i Ce qui doit arriver : tout le monde tombe. Les dégâts en plus de Tout ou Rien sont un bonus, souvent ils ne passent pas.
        T7 : Scorvol | Acrobatie sur Viridium / Scorvol | Acrobatie sur Viridium / Scorvol | Acrobatie sur Viridium / Lippoutou | Air Veinard sur ton équipe
        i Viridium : ~46,6 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Scorvol : Acrobatie sur Viridium.
        i P2 · Scorvol : Acrobatie sur Viridium.
        i P3 · Scorvol : Acrobatie sur Viridium.
        i P4 · Lippoutou : Air Veinard, sur ton équipe (aucun coup critique ennemi).
        i
        i Résumé du tour :
        i Lippoutou encaisse deux coups grâce à sa Ceinture Force, les Scorvol de P1 et P2 encaissent les deux autres. Avec le Joyau Vol, chaque Acrobatie frappe au maximum, même à travers Protection.
        i
        i Attention : si Viridium vise le Scorvol de P3, ses EV ne sont pas bons.
        T8 : Scorvol | n'importe quelle attaque / Scorvol | n'importe quelle attaque / Scorvol | Casse-Brique sur Viridium / Métalosse | Tour de Magie sur Viridium
        i Viridium : ~35 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Scorvol : n'importe quelle attaque, il tombe.
        i P2 · Scorvol : n'importe quelle attaque, il tombe.
        i P3 · Scorvol : Casse-Brique sur Viridium.
        i P4 · Métalosse : Tour de Magie sur Viridium.
        i
        i Résumé du tour :
        i Les Scorvol de P1 et P2 encaissent trois coups et tombent, celui de P3 n'en prend qu'un et lance Casse-Brique. Ce que fait Canarticho ne change rien à la suite.
        i
        i Ce qui doit arriver : il ne faut plus qu'un coup pour casser Protection.
        T9 : Métalosse | Casse-Brique sur Viridium / Métalosse | Protection sur ton équipe / Scorvol | n'importe quelle attaque / Métalosse | n'importe quelle attaque
        i Viridium : ~34,4 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Métalosse : Casse-Brique sur Viridium (casse sa Protection).
        i P2 · Métalosse : Protection, sur ton équipe (moins de dégâts physiques).
        i P3 · Scorvol : n'importe quelle attaque, il tombe.
        i P4 · Métalosse : n'importe quelle attaque, il tombe.
        i
        i Bon à savoir : le Scorvol de P3 et le Métalosse de P4 encaissent trois ou quatre coups, ça ne change rien.
        i
        i Attention : les Métalosse de P1 et P2 doivent tenir une Baie Jacoba, pour que Viridium vise celui de P4.
        T10 : Métalosse | Explosion sur tout le terrain / Métalosse | Explosion sur tout le terrain / Lumivole | Charme sur Viridium / Carchacrok | Séisme sur tout le terrain
        i Viridium : ~33,3 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Métalosse : Explosion, sur tout le terrain.
        i P2 · Métalosse : Explosion, sur tout le terrain.
        i P3 · Lumivole : Charme sur Viridium (baisse fort son Attaque jusqu'à la fin du tour suivant).
        i P4 · Carchacrok : Séisme, sur tout le terrain.
        i
        i Résumé du tour :
        i Lumivole encaisse un coup puis lance Charme. Les Explosion vident le terrain pour faire entrer les Carchacrok, souvent une seule passe. Séisme fait des dégâts en plus et met Canarticho K.O.
        i
        i Bon à savoir : si vous avez fait beaucoup de dégâts, Carchacrok prend une Lame de Roc, sans problème.
        T11 : Carchacrok | Tunnel sur Viridium / Carchacrok | Tunnel sur Viridium / Carchacrok | Tunnel sur Viridium / Carchacrok | Tunnel sur Viridium
        i Viridium : ~27,8 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Carchacrok : Tunnel sur Viridium (il creuse).
        i P2 · Carchacrok : Tunnel sur Viridium (il creuse).
        i P3 · Carchacrok : Tunnel sur Viridium (il creuse).
        i P4 · Carchacrok : Tunnel sur Viridium (il creuse).
        i
        i Résumé du tour :
        i La suite est simple : Tunnel jusqu'à la victoire. Les Carchacrok frappent fort et encaissent Lame Sainte et Lame-Feuille. Grâce au Charme, ils tiennent sans souci.
        T12 : Carchacrok | sort de terre et frappe / Carchacrok | sort de terre et frappe / Carchacrok | sort de terre et frappe / Carchacrok | sort de terre et frappe
        i Viridium : ~20,8 %.
        i
        i Rien à choisir : les Carchacrok sortent de terre et frappent. Les alliés de Viridium peuvent même le toucher.
        T13 : Carchacrok | Tunnel sur Viridium / Carchacrok | Tunnel sur Viridium / Carchacrok | Tunnel sur Viridium / Carchacrok | Tunnel sur Viridium
        i Viridium : ~12,3 %.
        i
        i Ce que fait chaque joueur :
        i Tout le monde : Tunnel sur Viridium.
        i
        i Bon à savoir : Air Veinard s'arrête, mais les Carchacrok ont assez de PV. Viridium devrait faire des coups critiques à chaque attaque pour les arrêter.
        T14 : Carchacrok | sort de terre et frappe / Carchacrok | sort de terre et frappe / Carchacrok | sort de terre et frappe / Carchacrok | sort de terre et frappe
        i Viridium : ~4,8 %.
        i
        i Rien à choisir : c'est presque fini.
        T15 : Carchacrok | n'importe quelle attaque / Carchacrok | n'importe quelle attaque / Carchacrok | n'importe quelle attaque / Carchacrok | n'importe quelle attaque
        i Viridium : ~1,3 %. Dernier tour.
        i
        i Ce qui doit arriver : Viridium tombe sur le Casque Brut et Peau Dure, peu importe l'attaque choisie.
        """;

    /// <summary>The guide, read from <see cref="Text" />.</summary>
    public static Guide Load() => GuideParser.Parse(Text);
}
