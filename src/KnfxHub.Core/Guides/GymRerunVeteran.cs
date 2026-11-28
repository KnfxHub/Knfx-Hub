namespace KnfxHub.Core.Guides;

/// <summary>
/// The player's own run, "Gym Rerun 6 Pillars - Vétéran", written by Knifx
/// in a Google Doc and copied here word for word (2026-11-24): only the
/// layout marks below are added, none of the player's words changed. One line per instruction:
///
/// <list type="bullet">
/// <item><c># Title</c>, <c>&gt; requirement</c>, <c>@ team member</c></item>
/// <item><c>== Region</c></item>
/// <item><c>* Arena | Lead - Lead | optional tag</c></item>
/// <item><c>? condition</c> opens a "if" block within the arena</item>
/// <item><c>T1 : move + move</c>, or any other text, is a line of the block</item>
/// <item><c>! text</c> an item swap, <c>+ text</c> a heal, between arenas</item>
/// </list>
/// </summary>
public static class GymRerunVeteran
{
    public const string Text = """
        # Gym Rerun 6 Pillars - Vétéran
        > Requis : Lunet. Choix / Mouch. Choix / Lunet. Noir
        > Vitesse + / Special +
        > Ocarina Surf - Coupe - Vol - Teleport
        > À prévoir : 2 Mouch. Choix, 1 Lunet. Choix, 1 Lunet. Noire
        > PP Max : Éruption, Gicledo, Mégaphone, Blizzard, Séisme
        > Soin rapide : Ocarina Téléport en raccourci, ou mettre l'équipe au PC puis la reprendre
        @ Tortank
        @ Togekiss
        @ Typhlosion
        @ Carchacrok
        @ Sorbouboul
        @ Smogogo

        == Hoenn
        * Vermilava | Tortank - Togekiss
        T1 : Gicledo + Coup d’Main
        ? Si Démolosse ou Arcanin Lvl 85
        T1 : Gicledo + Mégaphone
        4 Tours Possibles
        + Soin de la team si Tortank touché
        ! Enlever Lunet. Choix de Togekiss, et Mettre Mouch. Choix
        * Myokara | Tortank - Togekiss
        T1 : Gicledo + Mégaphone
        ! Enlever Mouch. Choix de Togekiss, et Mettre Lunet. Choix
        * Cimetronelle | Tortank - Smogogo
        T1 : Gicledo + Explosion
        Entrer Typhlosion + Togekiss
        T2 : Éruption + Mégaphone
        ? Si Hélédelle
        T1 : Bluff sur Hélédelle + Explosion
        Entrer Sorbouboul + Togekiss
        T2 : Blizzard + Mégaphone
        * Lavandia | Typhlosion - Carchacrok
        T1 : Éruption + Dracogriffe
        ? Si Zéblitz ( Ballon ) : Switch Carchacrok par Togekiss
        T1 : Éruption + Mégaphone
        + Soin de la team
        * Mérouville | Tortank - Smogogo
        T1 : Gicledo + Assurance

        == Kanto
        * Carmin sur Mer | Typhlosion - Carchacrok
        ? Si Electrode
        T1 : Éruption + Vitesse + sur Typhlosion
        T2 : Éruption + Dracogriffe
        ? Si Tarpaud
        T1 : Météor + Séisme ( Typhlosion K.O entrer Sorbouboul )
        T2 : Blizzard + Séisme ( Si Sorbouboul K.O entrer Togekiss )
        ? Le Reste
        T1 : Éruption + Dracogriffe
        + Soin de la team ( Si Tarpaud )
        ! Enlever Band. Choix de Smogogo, et Mettre Lunet. Noire
        * Cramois’iles | Tortank - Smogogo
        ? Si Arcanin ou Dracaufeu
        T1 : Gicledo + Switch Smogogo avec Sorbouboul
        T2 : Gicledo + Blizzard
        ? Contre le Reste
        T1 : Gicledo + Danse Pluie
        T2 : Gicledo + Assurance
        ! Enlever Lunet. Noire de Smogogo, et Mettre Band. Choix
        * Céladopole | Tortank - Smogogo
        T1 : Gicledo + Explosion
        Entrer Typhlosion + Togekiss
        T2 : Éruption + Mégaphone
        ? Si Empiflor
        T1 : Gicledo + Explosion
        Entrer Typhlosion + Carchacrok
        T2 : Éruption + Dracogriffe
        * Safrania | Typhlosion - Carchacrok
        T1 : Éruption + Dracogriffe
        ? Si Mentali ou Qulbutoké
        T1 : Éruption + Séisme ( Typhlosion K.O, Entrer Togekiss )
        T2 : Mégaphone + Séisme
        + Soin de la team
        * Argenta | Tortank - Smogogo | Optionelle
        ? Si Grolem ou Coatox
        T1 : Gicledo + Assurance
        ? Si Ludicolo ou Ptéra
        T1 : Gicledo + Explosion
        Entrer Togekiss + Carchacrok
        T2 : Mégaphone + Séisme
        ? Si Laggron
        T1 : Gicledo + Explosion
        Entrer Typhlosion + Togekiss
        T2 : Éruption + Mégaphone
        + Soin de la team et Go Sinnoh

        == Sinnoh
        * Rivamar | Tortank - Togekiss
        T1 : Gicledo + Mégaphone
        ? Si Lanturn
        T1 : Spécial + sur Togekiss + Mégaphone
        ? Si Voltali
        T1 : Gicledo + Coud’Main
        * Vestigion | Typhlosion - Togekiss
        T1 : Météor + Mégaphone
        ? Si Feunard
        T1 : Calcination + Mégaphone
        T2 : Calcination + Switch Togekiss par Smogogo
        T2 : Calcination + Assurance
        ? Si Roserade
        T1 : Éruption + Mégaphone
        ? Si Farfaduvet
        T1 : Éruption + Switch Togekiss par Smogogo
        T2 : Éruption + Calcination
        * Voilaroc | Typhlosion - Togekiss
        T1 : Éruption + Coup d’Main
        ? Si Simiabraz
        T1 : Spécial + sur Togekiss + Mégaphone
        Ou ( guide ) : Éruption + Mégaphone
        ? Si Shaofouine
        T1 : Calcination + Mégaphone
        + Changer de canal pour se téléporter à la sortie, soin si Typhlosion touché
        * Charbourg | Tortank - Smogogo
        T1 : Gicledo + Assurance
        ? Si Tarinorme
        T1 : Gicledo + Switch Smogogo par Sorbouboul
        T2 : Gicledo + Blizzard
        ? Si Tyranocif ou Minotaupe
        T1 : Gicledo + Assurance
        T2 : Gicledo + Assurance ( Sur Vacilys ) si Smogogo KO
        Entrer Sorbouboul
        + Soin de la team si Smogogo KO
        * Verchamps | Tortank - Smogogo
        T1 : Gicledo + Explosion
        Entrer Togekiss + Carchacrok
        T2 : Mégaphone + Séisme
        ? Si Sharpedo
        T1 : Bluff Sharpedo + Explosion
        Entrer Togekiss + Carchacrok
        T2 : Mégaphone + Séisme
        + Soin de la team si Carcha touché et Go Johto

        == Johto
        * Irisia | Carchacrok - Togekiss
        T1 : Séisme + Mégaphone
        ? Si Granbull
        T1 : Séisme + Mégaphone
        T2 : Spécial + sur Togekiss + Mégaphone
        T3 : Séisme + Mégaphone
        * Doublonville | Carchacrok - Togekiss
        T1 : Séisme + Mégaphone
        Entrer Typhlosion si Carchacrok K.O
        + Soin de la team
        * Oliville | Typhlosion - Smogogo
        T1 : Éruption + Assurance
        ? Si Métalosse
        T1 : Éruption + Spécial + sur Typhlosion
        T2 : Éruption + Assurance
        Ou ( guide ) : T1 Éruption + Explosion, T2 Mégaphone + Séisme, puis soin
        ! Enlever Mouch. Choix de Tortank, et Mettre Lunet. Choix
        * Ecorcia | Tortank - Smogogo
        T1 : Gicledo + Assurance
        ? Si Insecateur
        T1 : Gicledo + Calcination
        ! Enlever Lunet. Choix de Tortank, et Mettre Mouch. Choix
        * Mauville | Tortank - Sorbouboul
        T1 : Gicledo + Blizzard
        ? Si Roucarnage
        T1 : Vitesse + sur Sorbouboul + Blizzard
        T2 : Gicledo + Blizzard
        Attention : Ptéra ( Mouch. Choix ) peut apeurer avec Éboulement
        ? Si Bekipan Crachin
        T1 : Gicledo + Megaphone
        ? Si Électhor
        T1 : Gicledo + Mégaphone
        * Ebenelle | Tortank - Smogogo
        T1 : Gicledo + Explosion
        Entrer Togekiss et Sorbouboul
        T2 : Mégaphone + Blizzard
        ? Si Tortank
        T1 : Bluff + Explosion
        Entrer Togekiss et Sorbouboul
        T2 : Mégaphone + Blizzard
        + Soin de la team
        * Acajou | Smogogo - Carchacrok | Optionelle
        ? Si Artikodin ou Kaimorse
        T1 : Explosion + Dracogriffe sur Kaimorse
        Entrer Typhlosion et Togekiss
        T2 : Éruption + Mégaphone
        ? Si Momartik
        T1 : Explosion + Zenith
        Entrer Typhlosion et Tortank
        T2 : Éruption + Gicledo
        Restaurer les PP d'Éruption de Typhlosion après
        ? Si Oniglali
        T1 : Explosion + Switch Carca par Tortank
        Entrer Typhlosion et Carchacrok
        T2 : Éruption + Séisme
        Entrer Togekiss
        T3 : Mégaphone + Séisme
        ? Si Mammochon
        T1 : Explosion + Dracogriffe
        Entrer Typhlosion et Tortank
        T2 : Éruption + Gicledo
        + Soin de la team et Go Unys

        == Unys
        * Volucité | Tortank - Sorbouboul
        T1 : Gicledo + Blizzard
        * Ogoesse (x3)
        ? vs. Chili : Togekiss - Carchacrok
        T1 : Mégaphone + Séisme
        - Si Feunard ou Mastouffe
        Tx : Mégaphone + Coup d’Main
        ? vs. Cilan : Typhlosion + Togekiss
        T1 : Calcination + Mégaphone
        - Si Manternel
        Tx : Éruption + Mégaphone
        ? vs. Cress : Typhlosion + Togekiss
        T1 : Éruption + Mégaphone
        - Si Mustéflott
        T1 : Switch Typhlosion Entrer Sorbouboul + Mégaphone
        T2 : Mégaphone + Mégaphone
        * Parsemille | Tortank - Sorbouboul
        ? Si Gueriaigle ou Vaututrice
        T1 : Gicledo + Blizzard
        ? Si Lakmécygne ou Farfaduvet
        T1 : Blizzard + Blizzard
        ? Si Déflaisan
        T1 : Switch Tortank avec Smogogo + Blizzard
        T2 : Assurance + Blizzard
        + Soin de la team si besoin
        * Méanville | Tortank - Smogogo
        T1 : Gicledo ( Bluff sur/si Emolga ) + Explosion
        Entrer Typhlosion et Togekiss
        T2 : Éruption + Mégaphone
        ? Si Mygavolt
        T1 : Bluff sur Mygavolt + Explosion
        Entrer Typhlosion et Togekiss
        T2 : Météor + Mégaphone
        + Soin de la team
        * Janusia | Typhlosion - Sorbouboul
        T1 : Éruption + Blizzard
        - Si Roitiflam survit et tue Sorbouboul envoyer Tortank Blizzard
        - Si Lokhlass survit et tue Typhlosion envoyer Carchacrok Séisme
        - Si Clamiral survit et tue Typhlosion envoyer Togekiss Mégaphone
        + Soin de la team si besoin
        * Port Yoneuve | Tortank - Smogogo
        T1 : Gicledo + Danse Pluie
        ? Si Ténéfix
        T1 : “PrendTonBluff” + Explosion
        Entrer Togekiss + Typhlosion
        T2 : Mégaphone + Éruption
        ? Si Torterra
        T1 : Gicledo + Assurance
        + Soin de la team si besoin
        * Maillard | Smogogo - Carchacrok | Optionelle
        S'il reste au moins 2 min 45. Carchacrok doit tomber, Smogogo et Typhlosion doivent rester en vie
        T1 : Explosion + Zenith
        Entrer Typhlosion et Togekiss
        T2 : Éruption + Mégaphone
        ? Si Cerfrousse
        T1 : Explosion + Switch Carchacrok par Typhlosion
        Entrer Togekiss
        T2 : Mégaphone + Séisme
        """;

    /// <summary>The run, read from <see cref="Text" />.</summary>
    public static Guide Load() => GuideParser.Parse(Text);
}
