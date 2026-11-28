namespace KnfxHub.Core.Guides;

/// <summary>
/// "Cresselia": the 6-star raid, from "The Three Musketeers" v2.1 by Cadoiz
/// (The Council), its moves table and walkthrough translated into French
/// with the game's French names. Four players, P1 to P4, one column each.
/// </summary>
public static class Cresselia
{
    public const string Text = """
        # Cresselia 6☆
        > Guide « The Three Musketeers » v2.1 de Cadoiz ( The Council ), traduit en français
        > Équipe P1 : Hippodocus, Farfaduvet, Fermite, Gueriaigle, Milobellus, Pingoléon
        > Équipe P2 : Dimoret, Scalproie, Sharpedo, Gueriaigle, Milobellus, Pingoléon
        > Équipe P3 : Chapignon, Scalproie, Nostenfer, Sidérella, Colhomard, Tyranocif
        > Équipe P4 : Xatu, Scalproie, Ectoplasma, Sidérella, Lippoutou, Crocorible
        > Fiche Feunard : à gauche · Sécheresse (met le soleil) · Loupe · Vit. 293 · Lance-Flammes, Tricherie, Lance-Soleil, Hypnose
        > Fiche Cresselia : Lévitation · Ceinture Pro · Vit. 269 · Psyko☆, Rayon Gemme☆, Tonnerre☆, Ball'Ombre☆ · 100 % : Lien Miroir (deux mêmes Pokémon dans le groupe : -1 Atq., -1 Atq. Spé, -2 Vit., et si l'un tombe, l'autre aussi) · 80 % : Plénitude · 75 % : alternance physique / spécial (on doit alterner pour la toucher) · 66 % : Distorsion · 50 % : alternance des types (jamais deux fois de suite le même type) · 25 % : Plénitude
        > Fiche Fragilady : à droite · Chlorophylle · Ceinture Force · Vit. 273 (546 au soleil) · Lance-Soleil, Ball'Météo, Mur Lumière, Poudre Dodo

        == Île Pleine Lune ( Sinnoh )
        * Cresselia 6☆ | P1 - P2 - P3 - P4
        T1 : Hippodocus | Séduction sur Cresselia / Dimoret | Dégommage sur Cresselia / Chapignon | Rune Protect sur ton équipe / Xatu | Air Veinard sur ton équipe
        i Cresselia : 100 % des PV.
        i
        i Ce que fait chaque joueur :
        i P1 · Hippodocus : Séduction sur Cresselia (baisse fort son Atq. Spé).
        i P2 · Dimoret : Dégommage sur Cresselia (lance son Pic Venin, l'empoisonne).
        i P3 · Chapignon : Rune Protect, sur ton équipe (protège du sommeil et des statuts).
        i P4 · Xatu : Air Veinard, sur ton équipe (aucun coup critique ennemi pendant 5 tours).
        i
        i Résumé du tour :
        i P2, P3 et P4 agissent d'abord. Feunard tire Lance-Flammes sur P2 et Fragilady Ball'Météo sur P4. Cresselia frappe trois fois et met K.O. P2, P3 et P4. Hippodocus (P1) lance alors Séduction, puis Cresselia le frappe avec Psyko.
        i
        i Ce qui doit arriver : P2, P3 et P4 tombent. C'est voulu.
        i
        i Attention : Hippodocus doit avoir au moins 189 de Vitesse, pour que Séduction passe avant qu'il soit touché.
        T2 : Hippodocus | n'importe quelle attaque / Scalproie | Coup Bas sur Cresselia / Scalproie | Coup Bas sur Cresselia / Scalproie | Coup Bas sur Cresselia
        i Cresselia : ~98 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Hippodocus : n'importe quelle attaque, il va tomber.
        i P2 · Scalproie : Coup Bas sur Cresselia.
        i P3 · Scalproie : Coup Bas sur Cresselia.
        i P4 · Scalproie : Coup Bas sur Cresselia.
        i
        i Résumé du tour :
        i Les trois Scalproie (P2, P3 et P4) attaquent. Feunard vise P2 et Fragilady vise P3 avec Ball'Météo. Cresselia frappe deux fois Hippodocus (P1) avec Psyko et le met K.O., puis frappe deux fois P3 avec Tonnerre, sans le mettre K.O.
        i
        i Ce qui doit arriver : P1 tombe. Son Herbe Blanche lui fait tenir les deux coups.
        i
        i Bon à savoir : les trois Scalproie sont liés par le Lien Miroir. Si l'un tombe, les trois tombent.
        T3 : Farfaduvet | Mur Lumière sur ton équipe / Scalproie | Coup Bas sur Cresselia / Scalproie | Coup Bas sur Cresselia / Scalproie | Coup Bas sur Cresselia
        i Cresselia : ~86 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Farfaduvet : Mur Lumière, sur ton équipe (moins de dégâts spéciaux).
        i P2 · Scalproie : Coup Bas sur Cresselia.
        i P3 · Scalproie : Coup Bas sur Cresselia.
        i P4 · Scalproie : Coup Bas sur Cresselia.
        i
        i Résumé du tour :
        i Les trois Scalproie attaquent : Cresselia passe 80 % (Plénitude) puis 75 % (alternance physique / spécial). Feunard vise P1 ou P2, Fragilady vise P3, qui peut tomber. Cresselia met K.O. P3, et les deux autres Scalproie tombent avec lui. Elle frappe ensuite trois fois Farfaduvet (P1).
        i
        i Ce qui doit arriver : tout le monde tombe. C'est voulu.
        i
        i Bon à savoir : plusieurs déroulés sont possibles, tous bons. Farfaduvet doit juste tomber sur les dernières attaques de Cresselia (avec la tempête de sable).
        T4 : Fermite | Plaie-Croix sur Cresselia / Sharpedo | Assurance sur Cresselia / Nostenfer | Bombe Acide sur Cresselia / Ectoplasma | Châtiment sur Cresselia
        i Cresselia : ~73 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Fermite : Plaie-Croix sur Cresselia.
        i P2 · Sharpedo : Assurance sur Cresselia.
        i P3 · Nostenfer : Bombe Acide sur Cresselia (baisse fort sa Déf. Spé).
        i P4 · Ectoplasma : Châtiment sur Cresselia.
        i
        i Résumé du tour :
        i Nostenfer (P3) joue en premier, puis Feunard frappe P1. Sharpedo (P2) attaque, Fragilady frappe P3, puis Ectoplasma (P4) attaque et Cresselia, à 66 %, lance Distorsion. Fermite (P1) attaque en dernier, puis Cresselia frappe quatre fois et met tout le monde K.O.
        i
        i Ce qui doit arriver : tout le monde tombe. C'est voulu.
        i
        i Attention : l'ordre doit être P3, P2, P4, Distorsion, puis P1. Sinon, vérifiez vos stats et recommencez le raid.
        T5 : Gueriaigle | Assurance sur Cresselia / Gueriaigle | Assurance sur Cresselia / Sidérella | Ball'Ombre sur Cresselia / Sidérella | Ball'Ombre sur Cresselia
        i Cresselia : ~64 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Gueriaigle : Assurance sur Cresselia.
        i P2 · Gueriaigle : Assurance sur Cresselia.
        i P3 · Sidérella : Ball'Ombre sur Cresselia.
        i P4 · Sidérella : Ball'Ombre sur Cresselia.
        i
        i Résumé du tour :
        i Sous Distorsion, l'ordre est P3, P2, P4, puis Cresselia passe 50 % (alternance des types), puis P1. Cresselia frappe deux fois Gueriaigle (P1) avec Tonnerre, puis deux fois Sidérella (P4) avec Ball'Ombre. Chacun entraîne son jumeau avec lui (Lien Miroir).
        i
        i Ce qui doit arriver : tout le monde tombe. C'est voulu.
        i
        i Attention : la Baie Pommo de Gueriaigle (P1) blesse Cresselia quand il est touché.
        T6 : Milobellus | Rune Protect sur ton équipe / Milobellus | Saumure sur Cresselia / Colhomard | Dégommage sur Cresselia / Lippoutou | Air Veinard sur ton équipe
        i Cresselia : ~45 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Milobellus : Rune Protect, sur ton équipe (protège du sommeil et des statuts).
        i P2 · Milobellus : Saumure sur Cresselia.
        i P3 · Colhomard : Dégommage sur Cresselia (lance son Pic Venin, l'empoisonne).
        i P4 · Lippoutou : Air Veinard, sur ton équipe (aucun coup critique ennemi).
        i
        i Résumé du tour :
        i Les quatre joueurs agissent dans l'ordre P1, P2, P3, P4. Cresselia frappe deux fois Colhomard (P3), puis deux fois Lippoutou (P4). Fragilady charge Lance-Soleil et Feunard tire Lance-Flammes sur P1 ou P2.
        i
        i Ce qui doit arriver : P3 et P4 tombent. C'est voulu.
        i
        i Attention : la Baie Pommo de Lippoutou (P4) blesse Cresselia quand il est touché.
        T7 : Milobellus | Lance-Boue sur tout le terrain / Milobellus | Saumure sur Cresselia / Tyranocif | Séduction sur Cresselia / Crocorible | Assurance sur Cresselia
        i Cresselia : ~39 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Milobellus : Lance-Boue, sur tout le terrain (réduit les attaques Électrik, donc Tonnerre).
        i P2 · Milobellus : Saumure sur Cresselia.
        i P3 · Tyranocif : Séduction sur Cresselia (baisse fort son Atq. Spé).
        i P4 · Crocorible : Assurance sur Cresselia.
        i
        i Résumé du tour :
        i L'ordre est P1, P3, P2, P4. Cresselia frappe une fois avec Tonnerre puis trois fois avec Psyko, toujours sur les deux Milobellus (P1 et P2), qui tiennent. Fragilady lance Lance-Soleil sur P3 et Feunard Tricherie sur P1 ou P2.
        i
        i Ce qui doit arriver : personne ne tombe.
        T8 : Milobellus | Saumure sur Cresselia / Milobellus | Saumure sur Cresselia / Tyranocif | Assurance sur Cresselia / Crocorible | Assurance sur Cresselia
        i Cresselia : ~32 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Milobellus : Saumure sur Cresselia.
        i P2 · Milobellus : Saumure sur Cresselia.
        i P3 · Tyranocif : Assurance sur Cresselia.
        i P4 · Crocorible : Assurance sur Cresselia.
        i
        i Résumé du tour :
        i L'ordre est P1, P3, P2, puis Cresselia passe 25 % (Plénitude), puis P4. Cresselia frappe les Milobellus (P1 et P2) avec Psyko jusqu'à ce qu'ils tombent, avec la tempête de sable en fin de tour. S'il lui reste des attaques, Tyranocif (P3) encaisse Rayon Gemme. Fragilady charge Lance-Soleil et Feunard lance Tricherie sur P1 ou P2.
        i
        i Ce qui doit arriver : P1 et P2 tombent. C'est voulu.
        T9 : Pingoléon | Brume sur ton équipe / Pingoléon | Saumure sur Cresselia / Tyranocif | Séduction sur Cresselia / Crocorible | Assurance sur Cresselia
        i Cresselia : ~21 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Pingoléon : Brume, sur ton équipe (bloque les baisses de stats).
        i P2 · Pingoléon : Saumure sur Cresselia.
        i P3 · Tyranocif : Séduction sur Cresselia (baisse fort son Atq. Spé).
        i P4 · Crocorible : Assurance sur Cresselia.
        i
        i Résumé du tour :
        i L'ordre est P1, P3, P2, P4. Cresselia frappe quatre fois Pingoléon (P1) avec Tonnerre ou Psyko, et Feunard aussi : il tient. Fragilady lance Lance-Soleil sur P3 ou P4.
        i
        i Ce qui doit arriver : personne ne tombe.
        T10 : Pingoléon | Atterrissage sur lui-même / Pingoléon | Saumure sur Cresselia / Tyranocif | Groz'Yeux sur Cresselia / Crocorible | Assurance sur Cresselia
        i Cresselia : ~14 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Pingoléon : Atterrissage, sur lui-même (récupère des PV).
        i P2 · Pingoléon : Saumure sur Cresselia.
        i P3 · Tyranocif : Groz'Yeux sur Cresselia (baisse sa Défense).
        i P4 · Crocorible : Assurance sur Cresselia.
        i
        i Résumé du tour :
        i L'ordre est P1, P3, P2, P4. Pingoléon (P1) encaisse encore les quatre attaques de Cresselia et le Lance-Flammes de Feunard. Fragilady charge Lance-Soleil.
        i
        i Bon à savoir : Cresselia peut déjà tomber à ce tour.
        T11 : Pingoléon | Saumure sur Cresselia / Pingoléon | Saumure sur Cresselia / Tyranocif | Assurance sur Cresselia / Crocorible | Assurance sur Cresselia
        i Cresselia : ~7 %. Dernier tour.
        i
        i Ce que fait chaque joueur :
        i P1 · Pingoléon : Saumure sur Cresselia.
        i P2 · Pingoléon : Saumure sur Cresselia.
        i P3 · Tyranocif : Assurance sur Cresselia.
        i P4 · Crocorible : Assurance sur Cresselia.
        i
        i Résumé du tour :
        i Tout le monde attaque dans l'ordre P1, P3, P2, P4, et Cresselia est K.O.
        """;

    /// <summary>The guide, read from <see cref="Text" />.</summary>
    public static Guide Load() => GuideParser.Parse(Text);
}
