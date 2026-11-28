namespace KnfxHub.Core.Guides;

/// <summary>
/// "Terrakium": the 6-star raid, from "Lucid Clay" by Jejgunz, Chaz,
/// Veldmuus and Rainer (The Council), its turn table and explanations
/// translated into French with the game's French names; boss and allies
/// from its "Opponent Info" tab (2026-11-25). Four players, P1 to P4.
/// </summary>
public static class Terrakion
{
    public const string Text = """
        # Terrakium 6☆
        > Guide « Lucid Clay » de Jejgunz, Chaz, Veldmuus et Rainer ( The Council ), traduit en français
        > Équipe P1 : Cerfrousse, Clamiral, Tartard, Kaorine, Ténéfix, Torterra
        > Équipe P2 : Cerfrousse, Clamiral, Kaorine, Noacier, Ténéfix, Torterra
        > Équipe P3 : Cornèbre, Clamiral, Kaorine, Noacier, Charmina, Carchacrok
        > Équipe P4 : Bekipan, Jirachi, Kaorine, Queulorior, Gallame, Bétochef
        > Talents cachés : Ténéfix Farceur · Torterra Coque Armure · Cornèbre Farceur · Carchacrok Peau Dure
        > Capacités Œuf : Torterra Garde Large et Chatouille
        > Ad gauche : Minotaupe, Mastouffe, Gigalithe, Sablaireau, Hippodocus, Triopikeur
        > Ad : Minotaupe, Mastouffe, Gigalithe, Sablaireau, Hippodocus, Triopikeur
        > Fiche Terrakium : Cœur Noble · Baie Prine · Vit. 315 · Séisme☆, Lame Sainte☆, Lame de Roc☆, Direct Toxik☆ · 100 % : bouclier progressif (chaque attaque du même type le rend 9 % plus résistant à ce type) · 80,9 % : Danse-Lames · 66,9 % : tempête de sable permanente · 50,9 % : rafale (+1 en priorité à toutes ses actions au tour suivant) · 33,9 % : Abri (dure 3 de ses actions) · 20,9 % : Bluff sans type sur le premier Pokémon qui agit
        > Fiche Minotaupe : Baigne Sable · Sable Doux · Vit. 269 ( 538 sous le sable ) · Éboulement, Séisme, Plaie-Croix, Tête de Fer
        > Fiche Mastouffe : Baigne Sable · Mouchoir Soie · Vit. 253 ( 506 sous le sable ) · Crocs Feu, Éclair Fou, Retour, Mâchouille
        > Fiche Gigalithe : Force Sable · Joyau Normal · Vit. 143 · Explosion, Séisme, Lame de Roc, Surpuissance
        > Fiche Sablaireau : Baigne Sable · Joyau Sol · Vit. 223 ( 446 sous le sable ) · Séisme, Vampirisme, Frappe Atlas, Lame de Roc
        > Fiche Hippodocus : Force Sable · Plaque Terre · Vit. 187 · Séisme, Crocs Éclair, Lame de Roc, Mâchouille
        > Fiche Triopikeur : Force Sable · Joyau Ténèbres · Vit. 333 · Tricherie, Séisme, Lame de Roc, Tranche-Nuit

        == Route Victoire ( Unys )
        * Terrakium 6☆ | P1 - P2 - P3 - P4
        T1 : Cerfrousse | Protection sur ton équipe / Cerfrousse | Tour de Magie sur Terrakium / Cornèbre | Vent Arrière sur ton équipe / Bekipan | Anti-Brume sur tout le terrain
        i Terrakium : 100 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Cerfrousse : Protection, sur ton équipe (moins de dégâts physiques).
        i P2 · Cerfrousse : Tour de Magie sur Terrakium (lui donne l'Orbe Flamme, il sera brûlé).
        i P3 · Cornèbre : Vent Arrière, sur ton équipe.
        i P4 · Bekipan : Anti-Brume, sur tout le terrain.
        i
        i Bon à savoir : les deux Cerfrousse baissent l'Attaque de Terrakium en entrant (Intimidation).
        i
        i Ce qui doit arriver : chacun joue son attaque, puis tout le monde tombe. C'est voulu.
        T2 : Clamiral | Hydrocanon sur Terrakium / Clamiral | Hydrocanon sur Terrakium / Clamiral | Hydrocanon sur Terrakium / Jirachi | Air Veinard sur ton équipe
        i Terrakium : ~86,3 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Clamiral : Hydrocanon sur Terrakium.
        i P2 · Clamiral : Hydrocanon sur Terrakium.
        i P3 · Clamiral : Hydrocanon sur Terrakium.
        i P4 · Jirachi : Air Veinard, sur ton équipe (aucun coup critique ennemi pendant 5 tours).
        i
        i Ce qui doit arriver : Terrakium reste à -2 en Attaque à la fin du tour.
        i
        i Attention : le Clamiral de P3 doit être le plus rapide des trois, ceux de P1 et P2 doivent finir dans la zone de Torrent.
        T3 : Clamiral | Hydroblast sur Terrakium / Clamiral | Hydroblast sur Terrakium / Clamiral | Hydroblast sur Terrakium / Jirachi | Vœu sur lui-même
        i Terrakium : ~74 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Clamiral : Hydroblast sur Terrakium.
        i P2 · Clamiral : Hydroblast sur Terrakium.
        i P3 · Clamiral : Hydroblast sur Terrakium.
        i P4 · Jirachi : Vœu (soigne le Kaorine qui le remplace au tour suivant).
        i
        i Résumé du tour :
        i Le Clamiral de P3 agit en premier. Ceux de P1 et P2 sont sous 33 % de PV, Torrent renforce leur attaque. Terrakium lance Danse-Lames après le deuxième Hydroblast, mais l'Intimidation du T1 l'annule.
        i
        i Bon à savoir : Mastouffe sera à +2 en Attaque, on s'en occupe au tour suivant.
        T4 : Tartard | Cognobidon sur lui-même / Kaorine | Boost sur le Tartard de P1 / Kaorine | Distorsion sur tout le terrain / Kaorine | Permuforce sur Mastouffe
        i Terrakium : ~72,5 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Tartard : Cognobidon, sur lui-même (Attaque au maximum).
        i P2 · Kaorine : Boost sur le Tartard de P1 (copie son Attaque à +6).
        i P3 · Kaorine : Distorsion, sur tout le terrain.
        i P4 · Kaorine : Permuforce sur Mastouffe (lui prend son +2 en Attaque).
        i
        i Ce qui doit arriver : le Kaorine de P2 est à +6, Mastouffe n'a plus de bonus.
        i
        i Bon à savoir : Tartard doit être le plus rapide. Qu'il tombe en un ou deux coups ne change rien, le Vœu soigne le Kaorine de P4.
        T5 : Kaorine | Boost sur le Kaorine de P2 / Kaorine | Psykoud'Boul sur Terrakium / Kaorine | Boost sur le Kaorine de P2 / Kaorine | Rune Protect sur ton équipe
        i Terrakium : ~68 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Kaorine : Boost sur le Kaorine de P2 (copie son +6).
        i P2 · Kaorine : Psykoud'Boul sur Terrakium.
        i P3 · Kaorine : Boost sur le Kaorine de P2 (copie son +6).
        i P4 · Kaorine : Rune Protect, sur ton équipe (protège du poison et des brûlures).
        i
        i Ce qui doit arriver : les Kaorine de P1 et P3 sont à +6.
        i
        i Bon à savoir : Psykoud'Boul passe avant Tunnelier pour éviter des apeurements au T7.
        T6 : Kaorine | Protection sur ton équipe / Kaorine | Psykoud'Boul sur Terrakium / Kaorine | Psykoud'Boul sur Terrakium / Kaorine | Gravité sur tout le terrain
        i Terrakium : ~57,1 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Kaorine : Protection, sur ton équipe (moins de dégâts physiques).
        i P2 · Kaorine : Psykoud'Boul sur Terrakium.
        i P3 · Kaorine : Psykoud'Boul sur Terrakium.
        i P4 · Kaorine : Gravité, sur tout le terrain (nos attaques ne ratent plus).
        i
        i Attention : le Kaorine de P4 doit agir en premier sous Distorsion.
        i
        i Bon à savoir : Gravité aide aussi les Kaorine à perdre des PV, pour qu'ils tombent au tour suivant.
        T7 : Kaorine | Tunnelier sur Terrakium / Kaorine | Tunnelier sur Terrakium / Kaorine | Tunnelier sur Terrakium / Queulorior | Air Veinard sur ton équipe
        i Terrakium : ~48,2 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Kaorine : Tunnelier sur Terrakium.
        i P2 · Kaorine : Tunnelier sur Terrakium.
        i P3 · Kaorine : Tunnelier sur Terrakium.
        i P4 · Queulorior : Air Veinard, sur ton équipe (aucun coup critique ennemi).
        i
        i Résumé du tour :
        i La rafale de Terrakium arrive en fin de tour. Le Kaorine de P2 a perdu son bonus, il frappe en dernier sous Distorsion.
        i
        i Attention : l'ordre des Kaorine doit être P1, P3, puis P2.
        i
        i Ce qui doit arriver : tout le monde tombe. C'est voulu.
        T8 : Ténéfix | Chatouille sur Terrakium / Noacier | Gyroballe sur Terrakium / Noacier | Gyroballe sur Terrakium / Gallame | Prévention sur ton équipe
        i Terrakium : ~39,8 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Ténéfix : Chatouille sur Terrakium (baisse son Attaque et sa Défense).
        i P2 · Noacier : Gyroballe sur Terrakium.
        i P3 · Noacier : Gyroballe sur Terrakium.
        i P4 · Gallame : Prévention, sur ton équipe (bloque les attaques prioritaires).
        i
        i Résumé du tour :
        i Un des tours les plus importants : la rafale nous aide. Grâce à Prévention, chaque attaque ne fait que 25 % de ses dégâts.
        i
        i Attention : si un Noacier ou Ténéfix est plus fragile que son build, Terrakium peut le viser au lieu de lancer deux Séisme.
        T9 : Ténéfix | À la Queue sur Terrakium / Noacier | Gyroballe sur Terrakium / Noacier | Gyroballe sur Terrakium / Gallame | Distorsion sur tout le terrain
        i Terrakium : ~31,1 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Ténéfix : À la Queue sur Terrakium (il agit en dernier).
        i P2 · Noacier : Gyroballe sur Terrakium.
        i P3 · Noacier : Gyroballe sur Terrakium.
        i P4 · Gallame : Distorsion, sur tout le terrain.
        i
        i Résumé du tour :
        i À la Queue permet de relancer Distorsion avant que Terrakium agisse, il faut juste encaisser ses alliés. Après les deux Gyroballe, Terrakium lance Abri, qui s'arrête en fin de tour s'il frappe une cible à la fois.
        i
        i Attention : s'il utilise Séisme, quelque chose s'est mal passé.
        i
        i Ce qui doit arriver : Gallame est encore là à la fin du tour.
        T10 : Torterra | Martobois sur Terrakium / Ténéfix | Feu Follet sur Terrakium / Charmina | Close Combat sur Terrakium / Gallame | Close Combat sur Terrakium
        i Terrakium : ~19 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Torterra : Martobois sur Terrakium.
        i P2 · Ténéfix : Feu Follet sur Terrakium (le brûle).
        i P3 · Charmina : Close Combat sur Terrakium.
        i P4 · Gallame : Close Combat sur Terrakium.
        i
        i Bon à savoir : après la dernière attaque, le Bluff de Terrakium se déclenche, sans toucher personne ce tour-ci. Close Combat assure que Charmina et Gallame tombent, pour faire entrer les derniers Pokémon.
        T11 : Torterra | Garde Large sur ton équipe / Torterra | Chatouille sur Terrakium / Carchacrok | Coup d'Main sur n'importe qui / Bétochef | Balayage sur Terrakium
        i Terrakium : ~11,6 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Torterra : Garde Large, sur ton équipe (les attaques de zone ne font que 25 % de leurs dégâts).
        i P2 · Torterra : Chatouille sur Terrakium.
        i P3 · Carchacrok : Coup d'Main, sur n'importe qui.
        i P4 · Bétochef : Balayage sur Terrakium.
        i
        i Résumé du tour :
        i Coup d'Main passe avant Garde Large : Carchacrok se fait apeurer, et Terrakium se blesse deux fois sur le Casque Brut et Peau Dure. Terrakium lance un seul Séisme, presque sans dégâts.
        i
        i Ce qui doit arriver : tout le monde reste pour le tour suivant.
        T12 : Torterra | Martobois sur Terrakium / Torterra | Martobois sur Terrakium / Carchacrok | Coup d'Main sur n'importe qui / Bétochef | Balayage sur Terrakium
        i Terrakium : ~0,7 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Torterra : Martobois sur Terrakium.
        i P2 · Torterra : Martobois sur Terrakium.
        i P3 · Carchacrok : Coup d'Main, sur n'importe qui.
        i P4 · Bétochef : Balayage sur Terrakium.
        i
        i Bon à savoir : on frappe fort, la victoire peut tomber ici. Sinon, les Torterra et Carchacrok ont encore beaucoup de PV.
        T13 : Torterra | Martobois sur Terrakium / Torterra | Martobois sur Terrakium / Carchacrok | Coup d'Main sur n'importe qui / – | rien
        i Si Terrakium tient encore.
        i
        i Ce que fait chaque joueur :
        i P1 · Torterra : Martobois sur Terrakium.
        i P2 · Torterra : Martobois sur Terrakium.
        i P3 · Carchacrok : Coup d'Main, sur n'importe qui.
        i
        i Bon à savoir : Terrakium n'a presque plus de PV. Le Casque Brut et Peau Dure doivent suffire, Martobois finit le travail.
        T14 : Torterra | Martobois sur Terrakium / – | rien / – | rien / – | rien
        i Seulement si quelque chose s'est mal passé.
        i
        i Ce que fait chaque joueur :
        i P1 · Torterra : Martobois sur Terrakium.
        i
        i Bon à savoir : le Casque Brut peut encore faire les derniers dégâts.
        """;

    /// <summary>The guide, read from <see cref="Text" />.</summary>
    public static Guide Load() => GuideParser.Parse(Text);
}
