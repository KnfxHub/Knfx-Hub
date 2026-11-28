namespace KnfxHub.Core.Guides;

/// <summary>
/// "Dresseur Red": the Chinese guide "斩魄赤" as laid out in the English
/// "Red Fight Guide Paths" (branched solves), translated into French with
/// the game's French names. One card per team Red may bring, every lead of it written out in full.
/// </summary>
public static class TrainerRed
{
    public const string Text = """
        # Dresseur Red
        > Guide de « 斩魄赤 » ( guide chinois ), traduit en français
        > ! Toujours commencer avec Simiabraz !
        > Se sacrifier : utiliser une attaque sans risque (Danse Lames, Encore, Bâillement…) et laisser Red mettre ton Pokémon K.O., pour faire entrer le suivant sans perdre de tour.
        @ Simiabraz
        @ Voltali
        @ Scorvol
        @ Scalproie
        @ Dimoret
        @ Chapignon

        == Les équipes de Red
        * Kanto | Équipe de Red : Pikachu - Tortank - Dracaufeu - Ronflex - Florizarre - Mentali
        Il peut commencer avec : Pikachu, Tortank, Dracaufeu, Ronflex, Florizarre ou Mentali
        ? Il commence avec Pikachu, puis envoie Florizarre
        Simiabraz : Close Combat, Pikachu est K.O.
        Florizarre entre : rappelle Simiabraz pour Dimoret, qui se sacrifie
        Envoie Voltali → Bâillement
        • Voltali est K.O. : envoie Scalproie → Abri → Danse Lames
        • Voltali est toujours là : encore Bâillement, il se fait mettre K.O. → envoie Scalproie → Danse Lames
        Scalproie est prêt, il enchaîne : Balayage sur Ronflex, Coup Bas sur tous les autres
        ? Il commence avec Pikachu, puis envoie Dracaufeu
        Simiabraz : Close Combat, Pikachu est K.O.
        Dracaufeu entre : Simiabraz refait Close Combat et se fait mettre K.O.
        Envoie Voltali → Change Éclair
        • Dracaufeu est K.O. : envoie Chapignon, qui se sacrifie → envoie Scalproie → Danse Lames
        Scalproie est prêt, il enchaîne : Balayage sur Ronflex, Coup Bas sur tous les autres
        • Dracaufeu part, Ronflex entre : choisis Chapignon après Change Éclair
        Chapignon : Casse-Brique
        • Ronflex est K.O. : Chapignon se sacrifie → envoie Voltali → Bâillement
        • Ronflex tient et met Chapignon K.O. : envoie Scalproie → Balayage → rappelle Scalproie pour Dimoret, qui se sacrifie → envoie Voltali → Bâillement
        • Voltali est K.O. : envoie Scalproie → Abri → Danse Lames
        • Voltali est toujours là : encore Bâillement, il se fait mettre K.O. → envoie Scalproie → Danse Lames
        Scalproie est prêt, il enchaîne : Balayage sur Ronflex, Coup Bas sur tous les autres
        ? Il commence avec Pikachu, puis envoie Mentali
        Simiabraz : Close Combat, Pikachu est K.O.
        Mentali entre : rappelle Simiabraz pour Scalproie → Danse Lames
        Scalproie est prêt, il enchaîne : Balayage sur Ronflex, Coup Bas sur tous les autres
        ? Il commence avec Tortank
        Simiabraz : Close Combat, il est K.O.
        Envoie Chapignon, puis rappelle-le pour Voltali → Change Éclair
        • Dracaufeu est K.O. : envoie Chapignon, qui se sacrifie → envoie Scalproie → Danse Lames
        Scalproie est prêt, il enchaîne : Balayage sur Ronflex, Coup Bas sur tous les autres
        • Dracaufeu part, Ronflex entre : choisis Chapignon après Change Éclair
        Chapignon : Casse-Brique
        • Ronflex est K.O. : Chapignon se sacrifie → envoie Voltali → Bâillement
        • Ronflex tient et met Chapignon K.O. : envoie Scalproie → Balayage → rappelle Scalproie pour Dimoret, qui se sacrifie → envoie Voltali → Bâillement
        • Voltali est K.O. : envoie Scalproie → Abri → Danse Lames
        • Voltali est toujours là : encore Bâillement, il se fait mettre K.O. → envoie Scalproie → Danse Lames
        Scalproie est prêt, il enchaîne : Balayage sur Ronflex, Coup Bas sur tous les autres
        ? Il commence avec Dracaufeu
        Simiabraz : Encore, il se fait mettre K.O.
        Envoie Voltali → Change Éclair
        • Dracaufeu est K.O. : envoie Chapignon, qui se sacrifie → envoie Scalproie → Danse Lames
        Scalproie est prêt, il enchaîne : Balayage sur Ronflex, Coup Bas sur tous les autres
        • Dracaufeu part, Ronflex entre : choisis Chapignon après Change Éclair
        Chapignon : Casse-Brique
        • Ronflex est K.O. : Chapignon se sacrifie → envoie Voltali → Bâillement
        • Ronflex tient et met Chapignon K.O. : envoie Scalproie → Balayage → rappelle Scalproie pour Dimoret, qui se sacrifie → envoie Voltali → Bâillement
        • Voltali est K.O. : envoie Scalproie → Abri → Danse Lames
        • Voltali est toujours là : encore Bâillement, il se fait mettre K.O. → envoie Scalproie → Danse Lames
        Scalproie est prêt, il enchaîne : Balayage sur Ronflex, Coup Bas sur tous les autres
        ? Il commence avec Ronflex
        Rappelle Simiabraz pour Chapignon
        Chapignon : Casse-Brique
        • Ronflex est K.O. : Chapignon se sacrifie → envoie Voltali → Bâillement
        • Ronflex tient et met Chapignon K.O. : envoie Scalproie → Balayage → rappelle Scalproie pour Dimoret, qui se sacrifie → envoie Voltali → Bâillement
        • Voltali est K.O. : envoie Scalproie → Abri → Danse Lames
        • Voltali est toujours là : encore Bâillement, il se fait mettre K.O. → envoie Scalproie → Danse Lames
        Scalproie est prêt, il enchaîne : Balayage sur Ronflex, Coup Bas sur tous les autres
        ? Il commence avec Florizarre
        Simiabraz : Encore, il se fait mettre K.O.
        Envoie Voltali → Bâillement
        • Voltali est K.O. : envoie Scalproie → Abri → Danse Lames
        • Voltali est toujours là : encore Bâillement, il se fait mettre K.O. → envoie Scalproie → Danse Lames
        Scalproie est prêt, il enchaîne : Balayage sur Ronflex, Coup Bas sur tous les autres
        ? Il commence avec Mentali
        Rappelle Simiabraz pour Scalproie → Danse Lames
        Scalproie est prêt, il enchaîne : Balayage sur Ronflex, Coup Bas sur tous les autres
        * Unys | Équipe de Red : Pikachu - Roitiflam - Majaspic - Trioxhydre - Minotaupe - Clamiral
        Il peut commencer avec : Pikachu, Roitiflam, Majaspic, Trioxhydre, Minotaupe ou Clamiral
        ? Il commence avec Pikachu, puis envoie Clamiral
        Simiabraz : Close Combat, Pikachu est K.O.
        Clamiral entre : Close Combat, Simiabraz est K.O.
        Envoie Scalproie → Coup Bas, Clamiral est K.O.
        Roitiflam entre et utilise Hurlement, qui fait entrer un de tes Pokémon :
        • Voltali entre : Bâillement → il est K.O. → envoie Chapignon → Abri → Danse Lames
        • Un autre entre : rappelle-le pour Dimoret, qui se sacrifie → envoie Voltali → Bâillement → il est K.O. → envoie Chapignon → Abri → Danse Lames
        • Voltali est toujours là après Bâillement : encore Bâillement, il se fait mettre K.O., et Chapignon saute Abri
        Chapignon est prêt, il enchaîne : Casse-Brique sur Clamiral, Mach Punch sur tous les autres
        ? Il commence avec Roitiflam
        Roitiflam utilise Hurlement, qui fait entrer un de tes Pokémon :
        • Voltali entre : Bâillement → il est K.O. → envoie Chapignon → Abri → Danse Lames
        • Un autre entre : rappelle-le pour Dimoret, qui se sacrifie → envoie Voltali → Bâillement → il est K.O. → envoie Chapignon → Abri → Danse Lames
        • Voltali est toujours là après Bâillement : encore Bâillement, il se fait mettre K.O., et Chapignon saute Abri
        Chapignon est prêt, il enchaîne : Casse-Brique sur Clamiral, Mach Punch sur tous les autres
        ? Il commence avec Majaspic
        Simiabraz : Demi-Tour, choisis Scalproie
        • Tempête Verte touche : Scalproie → Coup Bas → rappelle-le pour Simiabraz → Demi-Tour, choisis Chapignon
        • Tempête Verte rate, ou Vampigraine : Scalproie → Coup Bas deux fois
        Majaspic est K.O.
        Roitiflam entre et utilise Hurlement, qui fait entrer un de tes Pokémon :
        • Voltali entre : Bâillement → il est K.O. → envoie Chapignon → Abri → Danse Lames
        • Un autre entre : rappelle-le pour Dimoret, qui se sacrifie → envoie Voltali → Bâillement → il est K.O. → envoie Chapignon → Abri → Danse Lames
        • Voltali est toujours là après Bâillement : encore Bâillement, il se fait mettre K.O., et Chapignon saute Abri
        Chapignon est prêt, il enchaîne : Casse-Brique sur Clamiral, Mach Punch sur tous les autres
        ? Il commence avec Trioxhydre ou Minotaupe
        Simiabraz : Close Combat, il est K.O.
        Clamiral entre : Close Combat, Simiabraz se fait mettre K.O.
        Envoie Scalproie → Coup Bas, Clamiral est K.O.
        Roitiflam entre et utilise Hurlement, qui fait entrer un de tes Pokémon :
        • Voltali entre : Bâillement → il est K.O. → envoie Chapignon → Abri → Danse Lames
        • Un autre entre : rappelle-le pour Dimoret, qui se sacrifie → envoie Voltali → Bâillement → il est K.O. → envoie Chapignon → Abri → Danse Lames
        • Voltali est toujours là après Bâillement : encore Bâillement, il se fait mettre K.O., et Chapignon saute Abri
        Chapignon est prêt, il enchaîne : Casse-Brique sur Clamiral, Mach Punch sur tous les autres
        ? Il commence avec Clamiral
        Simiabraz : Close Combat, il se fait mettre K.O.
        Envoie Scalproie → Coup Bas, Clamiral est K.O.
        Roitiflam entre et utilise Hurlement, qui fait entrer un de tes Pokémon :
        • Voltali entre : Bâillement → il est K.O. → envoie Chapignon → Abri → Danse Lames
        • Un autre entre : rappelle-le pour Dimoret, qui se sacrifie → envoie Voltali → Bâillement → il est K.O. → envoie Chapignon → Abri → Danse Lames
        • Voltali est toujours là après Bâillement : encore Bâillement, il se fait mettre K.O., et Chapignon saute Abri
        Chapignon est prêt, il enchaîne : Casse-Brique sur Clamiral, Mach Punch sur tous les autres
        * Sinnoh | Équipe de Red : Pikachu - Étouraptor - Simiabraz - Pingoléon - Carchacrok - Torterra
        Il peut commencer avec : Étouraptor
        ? Il commence avec Étouraptor, et Cyclone fait entrer Voltali
        Voltali : Change Éclair
        Rappelle Voltali pour Scalproie → Coup Bas, il se fait mettre K.O.
        Envoie Voltali → Bâillement → il est K.O. → envoie Dimoret → Abri → Danse Lames
        Dimoret est prêt, il enchaîne : Stalactite sur Pikachu, Carchacrok, Torterra · Casse-Brique sur Simiabraz, Pingoléon
        ? Il commence avec Étouraptor, et Cyclone fait entrer un autre
        Rappelle-le pour Simiabraz, qui se sacrifie (Encore s'il tient)
        Envoie Voltali → Change Éclair
        Rappelle Voltali pour Scalproie → Coup Bas, il se fait mettre K.O.
        Envoie Voltali → Bâillement → il est K.O. → envoie Dimoret → Abri → Danse Lames
        Dimoret est prêt, il enchaîne : Stalactite sur Pikachu, Carchacrok, Torterra · Casse-Brique sur Simiabraz, Pingoléon
        * Johto | Équipe de Red : Pikachu - Scorvol - Aligatueur - Méganium - Tyranocif - Typhlosion
        Il peut commencer avec : Scorvol
        ? Il commence avec Scorvol
        Rappelle Simiabraz pour Voltali, qui se sacrifie
        Envoie Simiabraz → Encore, il se fait mettre K.O.
        Envoie Scorvol → Danse Lames deux fois → Poliroche
        Scorvol est prêt, il enchaîne : Acrobatie sur Scorvol, Aligatueur, Méganium · Séisme sur Pikachu, Tyranocif, Typhlosion
        * Hoenn | Équipe de Red : Pikachu - Laggron - Drattak - Jungko - Braségali - Métalosse
        Il peut commencer avec : Laggron
        ? Il commence avec Laggron
        Rappelle Simiabraz pour Voltali, qui se sacrifie
        Envoie Simiabraz → Encore, il se fait mettre K.O.
        Envoie Scorvol → Danse Lames → Poliroche
        Scorvol est prêt, il enchaîne : Acrobatie sur Laggron, Drattak, Jungko · Séisme sur Pikachu, Braségali, Métalosse
        """;

    /// <summary>The guide, read from <see cref="Text" />.</summary>
    public static Guide Load() => GuideParser.Parse(Text);
}
