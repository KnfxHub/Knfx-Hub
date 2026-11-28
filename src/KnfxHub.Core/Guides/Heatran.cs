namespace KnfxHub.Core.Guides;

/// <summary>
/// "Heatran": the 6-star raid, from "Cloud Five" v0.74 by Cadoiz (The
/// Council), its moves table translated into French with the game's French
/// names. Four players, P1 to P4, one column each.
/// </summary>
public static class Heatran
{
    public const string Text = """
        # Heatran 6☆
        > Guide « Cloud Five » v0.74 de Cadoiz ( The Council ), traduit en français
        > Équipe P1 : Akwakwak, Altaria, Rhinolove, Bekipan, Lakmécygne, Hyporoi
        > Équipe P2 : Lakmécygne, Libégon, Dracolosse, Crapustule, Bekipan, Tarpaud
        > Équipe P3 : Simiabraz, Laggron, Crapustule, Drattak, Octillery, Hyporoi
        > Équipe P4 : Farfaduvet, Libégon, Octillery, Feunard, Bekipan, Tarpaud
        > Ad : Maganon, Dracaufeu, Drattak = le Drattak ennemi, Grolem, Carchacrok
        > Fiche Chartor : toujours là au début, et peut revenir · Sécheresse (met le soleil) · Ballon · Vit. 133 · Coup d'Main, Éruption, Surpuissance, Lance-Soleil
        > Fiche Heatran : Torche · Restes · Lance-Soleil, Telluriforce, Vortex Magma☆, Rayon Gemme · 100 % : Bassin de Magma☆ · 80 % : Piège de Roc☆ · 67 % : Hurlement · 50 % : Mur de Fer · 40 % : Adaptation (résiste au type qui l'a le plus touché) · 25 % : Barrière
        > Fiche Maganon : Ceinture Pro · Vit. 259 · Psyko, Ball'Météo, Canicule, Tonnerre
        > Fiche Dracaufeu : Brasier · Mouchoir Choix · Vit. 293 (439 avec le Mouchoir) · Draco-Choc, Lance-Flammes, Canicule, Lance-Soleil
        > Fiche Drattak : Orbe Vie · Vit. 293 · Draco-Météore, Lame d'Air, Dracogriffe, Casse-Brique
        > Fiche Grolem : Fermeté · Baie Chérim · Vit. 183 · Explosion, Marteau Poing, Séisme, Éboulement
        > Fiche Carchacrok : Joyau Dragon · Vit. 297 · Draco-Météore, Dracogriffe, Séisme, Casse-Brique

        == Mont Abrupt ( Sinnoh )
        * Heatran 6☆ | P1 - P2 - P3 - P4
        T1 : Akwakwak | Tourniquet sur tout le terrain / Lakmécygne | Air Veinard sur ton équipe / Simiabraz | {{sur l'Ad (voir dessous) ~ Maganon, Dracaufeu: Séduction sur @Ad ~ Drattak: Grimace sur @Ad ~ Grolem, Carchacrok: Passe-Passe sur @Ad}} / Farfaduvet | {{sur l'Ad (voir dessous) ~ Maganon, Dracaufeu: Passe-Passe sur @Ad ~ Drattak: Passe-Passe sur @Ad ~ Grolem, Carchacrok: Charme sur @Ad}}
        i Heatran : 100 % des PV.
        i
        i Ce que fait chaque joueur :
        i P1 · Akwakwak : Tourniquet, sur tout le terrain (réduit les attaques Feu).
        i P2 · Lakmécygne : Air Veinard, sur ton équipe (aucun coup critique ennemi pendant 5 tours).
        i P3 · {{Simiabraz, sur l'Ad. Maganon/Dracaufeu : Séduction (baisse son Atq. Spé) · Drattak : Grimace (baisse sa Vitesse) · Grolem/Carchacrok : Passe-Passe (lui donne ton Mouchoir Choix). ~ Maganon, Dracaufeu: Simiabraz : Séduction sur @Ad (baisse son Atq. Spé). ~ Drattak: Simiabraz : Grimace sur @Ad (baisse sa Vitesse). ~ Grolem, Carchacrok: Simiabraz : Passe-Passe sur @Ad (lui donne ton Mouchoir Choix).}}
        i P4 · {{Farfaduvet, sur l'Ad. Maganon/Dracaufeu : Passe-Passe (lui retire son Mouchoir Choix) · Drattak : Passe-Passe · Grolem/Carchacrok : Charme (baisse son Attaque). ~ Maganon, Dracaufeu: Farfaduvet : Passe-Passe sur @Ad (lui retire son Mouchoir Choix). ~ Drattak: Farfaduvet : Passe-Passe sur @Ad. ~ Grolem, Carchacrok: Farfaduvet : Charme sur @Ad (baisse son Attaque).}}
        i
        i Résumé du tour :
        i Chartor commence en renforçant Heatran (Coup d'Main). Farfaduvet (P4) agit sur @Ad, puis Lakmécygne (P2) protège l'équipe des critiques, puis Simiabraz (P3) agit sur @Ad. Akwakwak (P1) lance Tourniquet {{avant l'Ad si c'est Maganon, Dracaufeu ou Drattak, après lui si c'est Grolem ou Carchacrok ~ Maganon, Dracaufeu: avant @Ad ~ Drattak: avant @Ad ~ Grolem, Carchacrok: après @Ad}}. Enfin Heatran attaque 4 fois et met K.O. Lakmécygne (P2) et Simiabraz (P3).
        i
        i Ce qui doit arriver : P2 et P3 tombent. C'est voulu.
        i
        i Bon à savoir : sans soleil, Heatran croit que Lance-Soleil part en un tour. Toute la strat repose là-dessus.
        T2 : Akwakwak | Sabotage sur Heatran / Libégon | Telluriforce sur Heatran / Laggron | {{sur l'Ad (voir dessous) ~ Maganon, Dracaufeu: Grimace sur @Ad ~ Drattak: Séduction sur @Ad ~ Grolem, Carchacrok: Dégommage sur @Ad}} / Libégon | Telluriforce sur Heatran
        i Heatran : ~92 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Akwakwak : Sabotage sur Heatran (lui retire son objet).
        i P2 · Libégon : Telluriforce sur Heatran.
        i P3 · {{Laggron, sur l'Ad (finit de l'affaiblir). Maganon/Dracaufeu : Grimace · Drattak : Séduction · Grolem/Carchacrok : Dégommage. ~ Maganon, Dracaufeu: Laggron : Grimace sur @Ad (finit de l'affaiblir). ~ Drattak: Laggron : Séduction sur @Ad (finit de l'affaiblir). ~ Grolem, Carchacrok: Laggron : Dégommage sur @Ad (finit de l'affaiblir).}}
        i P4 · Libégon : Telluriforce sur Heatran.
        i
        i Résumé du tour :
        i Akwakwak (P1) retire l'objet de Heatran, les deux Libégon (P2 et P4) l'attaquent avec Telluriforce. Heatran commence à préparer Lance-Soleil. Laggron (P3) affaiblit @Ad, puis Heatran le met K.O. avec Lance-Soleil et frappe deux fois Akwakwak (P1), qui tombe. Chartor finit avec Surpuissance sur Libégon (P2).
        i
        i Ce qui doit arriver : P1 et P3 tombent. C'est voulu.
        T3 : Altaria | Anti-Brume sur @Ad / Libégon | Telluriforce sur Heatran / Crapustule | Telluriforce sur Heatran / Libégon | Telluriforce sur Heatran
        i Heatran : ~80 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Altaria : Anti-Brume sur @Ad (enlève Piège de Roc et le Bassin de Magma).
        i P2 · Libégon : Telluriforce sur Heatran.
        i P3 · Crapustule : Telluriforce sur Heatran.
        i P4 · Libégon : Telluriforce sur Heatran.
        i
        i Résumé du tour :
        i Chartor renforce Heatran. Les deux Libégon (P2 et P4) attaquent Heatran, qui prépare Lance-Soleil. Crapustule (P3) attaque, puis Heatran le met K.O. Altaria (P1) passe ensuite Anti-Brume pour enlever le Piège de Roc tout juste posé, et Heatran le frappe deux fois avec Rayon Gemme.
        i
        i Attention : vers 80 %, Heatran pose Piège de Roc. L'Anti-Brume de P1 doit passer après pour l'enlever.
        i
        i Ce qui doit arriver : P3 tombe. P1 encaisse les Rayon Gemme, sa Baie Gowav le soigne.
        T4 : Rhinolove | Tour de Magie sur @Ad / Libégon | Telluriforce sur Heatran / Drattak | Anti-Brume sur Heatran / Libégon | Telluriforce sur Heatran
        i Heatran : ~72 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Rhinolove : Tour de Magie sur @Ad (lui donne tes Lunettes Choix).
        i P2 · Libégon : Telluriforce sur Heatran.
        i P3 · Drattak : Anti-Brume sur Heatran (2e passage). {{En entrant, son Intimidation affaiblit l'Ad si c'est Grolem ou Carchacrok. ~ Maganon, Dracaufeu: ~ Drattak: ~ Grolem, Carchacrok: En entrant, son Intimidation affaiblit @Ad.}}
        i P4 · Libégon : Telluriforce sur Heatran.
        i
        i Résumé du tour :
        i Les 4 joueurs agissent d'abord : Rhinolove (P1) passe ses Lunettes Choix (Tour de Magie sur @Ad), Drattak (P3) repasse Anti-Brume, les deux Libégon (P2 et P4) attaquent. Puis Heatran, avec le soleil, attaque 4 fois et met tout le monde K.O. Chartor termine avec Éruption.
        i
        i Ce qui doit arriver : tout le monde tombe. C'est voulu.
        T5 : Bekipan | Hydrocanon sur Heatran / Dracolosse | Mur Lumière sur ton équipe / Octillery | Hydrocanon sur Heatran / Octillery | Hydrocanon sur Heatran
        i Heatran : ~61 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Bekipan : Hydrocanon sur Heatran. En entrant, son talent Crachin remet la pluie.
        i P2 · Dracolosse : Mur Lumière, sur ton équipe (moins de dégâts spéciaux).
        i P3 · Octillery : Hydrocanon sur Heatran.
        i P4 · Octillery : Hydrocanon sur Heatran.
        i
        i Résumé du tour :
        i Dracolosse (P2) pose Mur Lumière en premier. Heatran frappe Bekipan (P1), qui répond avec Hydrocanon, puis Heatran le met K.O. et frappe deux fois Dracolosse (P2), qui tombe aussi. Heatran lance alors Hurlement, et les deux Octillery (P3 et P4) attaquent juste après.
        i
        i Attention : P1 et P2 doivent tomber avant Hurlement, sinon P3 et P4 n'attaquent pas. Pas de Ceinture Force sur Bekipan.
        T6 : Lakmécygne | Air Veinard sur ton équipe / Crapustule | Tir de Boue sur Heatran / Octillery | Hydrocanon sur Heatran / Octillery | Hydrocanon sur Heatran
        i Heatran : ~51 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Lakmécygne : Air Veinard, sur ton équipe (de nouveau, anti-critiques).
        i P2 · Crapustule : Tir de Boue sur Heatran (baisse sa Vitesse).
        i P3 · Octillery : Hydrocanon sur Heatran.
        i P4 · Octillery : Hydrocanon sur Heatran.
        i
        i Résumé du tour :
        i Lakmécygne (P1) remet Air Veinard, puis Crapustule (P2) ralentit Heatran avec Tir de Boue. Grâce à ça, les deux Octillery (P3 et P4) attaquent avant lui. Heatran lance Mur de Fer, puis attaque 4 fois.
        T7 : Hyporoi | Siphon sur Heatran / Bekipan | Puissance Cachée sur Heatran / Octillery | Hydrocanon sur Heatran / Octillery | Saumure sur Heatran
        i Heatran : ~38 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Hyporoi : Siphon sur Heatran (le piège et le blesse chaque tour).
        i P2 · Bekipan : Puissance Cachée sur Heatran.
        i P3 · Octillery : Hydrocanon sur Heatran.
        i P4 · Octillery : Saumure sur Heatran (plus forte sous 50 % de PV).
        i
        i Résumé du tour :
        i Hyporoi (P1) piège Heatran avec Siphon, puis Bekipan (P2) l'attaque. Les deux Octillery (P3 et P4) frappent ensuite. Heatran lance Adaptation, puis attaque 4 fois et met K.O. les deux Octillery (au moins celui de P4).
        i
        i Ce qui doit arriver : si l'Octillery de P3 survit, il jouera trop tard au tour suivant. Ce n'est pas grave, on continue.
        T8 : Hyporoi | Saumure sur Heatran / Tarpaud | Tourniquet sur tout le terrain / Hyporoi | Saumure sur Heatran / Feunard | Croco Larme sur Heatran
        i Heatran : ~27 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Hyporoi : Saumure sur Heatran.
        i P2 · Tarpaud : Tourniquet, sur tout le terrain (réduit les attaques Feu). Son talent Crachin garde la pluie.
        i P3 · Hyporoi : Saumure sur Heatran.
        i P4 · Feunard : Croco Larme sur Heatran (sa Déf. Spé −2, prépare la Barrière).
        i
        i Résumé du tour :
        i Hyporoi (P1), Tarpaud (P2) et Hyporoi (P3) agissent en premier. Heatran frappe Feunard (P4), qui baisse sa Déf. Spé avec Croco Larme. Heatran le frappe encore, puis attaque deux fois Tarpaud (P2). Chartor finit avec Éruption.
        T9 : Hyporoi | Saumure sur Heatran / Tarpaud | Ball'Météo sur Heatran / Hyporoi | Saumure sur Heatran / Bekipan | Saumure sur Heatran
        i Heatran : ~10 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Hyporoi : Saumure sur Heatran.
        i P2 · Tarpaud : Ball'Météo sur Heatran (type Eau et plus forte sous la pluie).
        i P3 · Hyporoi : Saumure sur Heatran.
        i P4 · Bekipan : Saumure sur Heatran.
        i
        i Résumé du tour :
        i Hyporoi (P1) attaque, puis Heatran crée sa Barrière. Hyporoi (P3) et Tarpaud (P2) attaquent, Heatran frappe une fois, Bekipan (P4) attaque, puis Heatran frappe encore trois fois.
        i
        i Attention : il faut 4 coups forts pour casser la Barrière : un critique, ou une attaque spéciale grâce au Croco Larme du T8.
        T10 : Hyporoi | Saumure sur Heatran / – / Hyporoi | Saumure sur Heatran / Tarpaud | Ball'Météo sur Heatran
        i Heatran : presque 0 %.
        i
        i Ce que fait chaque joueur :
        i P1 · Hyporoi : Saumure sur Heatran.
        i P2 · plus de Pokémon, il ne joue pas.
        i P3 · Hyporoi : Saumure sur Heatran.
        i P4 · Tarpaud : Ball'Météo sur Heatran.
        i
        i Résumé du tour :
        i Les deux Hyporoi (P1 et P3) et Tarpaud (P4) attaquent, puis Heatran riposte. P2 n'a plus de Pokémon.
        T11 : – / – / Hyporoi | Saumure sur Heatran / –
        i Dernier tour.
        i
        i P3 · Hyporoi : Saumure sur Heatran, qui est K.O.
        i Les autres joueurs n'ont plus de Pokémon.
        """;

    /// <summary>The guide, read from <see cref="Text" />.</summary>
    public static Guide Load() => GuideParser.Parse(Text);
}
