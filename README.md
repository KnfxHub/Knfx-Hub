<div align="center">

<img src="assets/app.png" alt="PkmHub" width="112" height="112">

# PkmHub

**Tes tablettes PokeMMO côte à côte sur le PC, avec les guides, les baies et les events sous la main.**

[**Télécharger la dernière version**](https://github.com/KnfxHub/PkmHub/releases/latest)

</div>

---

PkmHub n'est pas un émulateur : PokeMMO tourne sur tes tablettes Android, et
PkmHub affiche leur écran dans des fenêtres sur ton PC. Tu joues avec ta
souris et ton clavier, une fenêtre à la fois.

Il n'y a **aucune automatisation** : pas de bot, pas de macro, rien ne joue à
ta place. Chaque action dans le jeu est un clic ou une touche que tu fais
toi-même.

## Ce qu'il faut

- Un PC sous **Windows 10 ou 11**.
- Pour jouer sur tablettes : une ou plusieurs **tablettes Android** avec
  PokeMMO, branchées en USB ou sur le même Wi-Fi que le PC, et le **débogage
  USB** activé sur chacune. L'appli t'explique comment faire quand tu ajoutes
  ta première tablette.

**Les tablettes ne sont pas obligatoires.** Sans en brancher aucune, tu peux
te servir des guides, du suivi des baies, des annonces d'essaims et d'alphas,
et du rangement de la fenêtre de PokeMMO PC.

## Installer

1. Télécharge **PkmHub.exe** sur la
   [page de la dernière version](https://github.com/KnfxHub/PkmHub/releases/latest),
   dans la rubrique **Assets**.
2. Range-le dans un dossier à toi, puis lance-le. Il n'y a rien d'autre à
   installer.
3. Au premier lancement, Windows peut afficher « Windows a protégé votre
   ordinateur ». C'est parce que l'appli n'est pas signée par un certificat
   payant. Clique sur **Informations complémentaires**, puis sur **Exécuter
   quand même**.
4. Si tu joues sur tablettes, ajoute-les dans l'onglet **Appareils** et
   laisse-toi guider. Sinon, tu peux passer directement aux autres onglets.

Les **mises à jour** arrivent toutes seules : la nouvelle version se
télécharge en arrière-plan et s'installe quand tu quittes l'appli. Une case
dans les réglages permet de les couper.

## Ce que fait l'appli

### Appareils

Tes tablettes et les jeux ouverts sur chacune. **Tout lancer** ouvre d'un coup les
tablettes cochées et PokeMMO PC, puis remet chaque fenêtre à sa place. Un
compteur indique depuis combien de temps tu joues, et les écrans des tablettes
s'éteignent tout seuls après une minute pour économiser la batterie.

### Les fenêtres

Côte à côte, en grille, dans un cadre à onglets ou en plein écran, avec des
tailles prédéfinies et un placement mémorisé. Une fenêtre verrouillée ne bouge
plus à la souris. Le client PokeMMO PC peut se ranger à côté des autres.

### Guides

Les raids 6☆ (Heatran, Cresselia, Meloetta, Cobaltium, Terrakium, Viridium),
traduits tour par tour avec les équipes et la cible de chaque attaque. Les
rematchs de Ho-Oh et de Red, avec le temps avant le prochain. Ce sont des textes à lire : c'est toi qui joues.

### Baies

Tes plantations, avec les gouttes d'eau, l'heure d'arrosage et l'heure de
récolte. Un clic sur le titre d'une colonne passe du temps restant à l'heure
fixe. Une notification te prévient quand il faut arroser ou récolter.

### Event

Les essaims et les alphas du moment, traduits en français, avec une
notification et un son pour chaque nouvelle annonce. Rien à régler : les
annonces viennent du flux public de [pokemmotools.org](https://pokemmotools.org).
Deux cases dans les réglages choisissent ce qui s'affiche.

### Les tablettes

L'écran de la tablette peut rester éteint pendant que tu joues, et le son
arrive sur le PC. L'état de la tablette (batterie, chauffe, lag) s'affiche
dans le titre de sa fenêtre. PkmHub garde le Wi-Fi rapide et empêche Android
de mettre le jeu en veille.

## À savoir

Le staff de PokeMMO tolère pour l'instant les applis de recopie d'écran, mais
a prévenu que ça ne durera pas indéfiniment : une annonce sera faite sur
[leur forum](https://forums.pokemmo.com/) quand ça changera. Il ne peut pas non
plus garantir qu'une appli tierce ne soit jamais détectée. **Si le jeu affiche
un jour un avertissement d'altération du client, arrête immédiatement
d'utiliser PkmHub.**

Les règles du jeu à connaître, sur le support de PokeMMO :

- [Macros et multiplication d'entrées](https://support.pokemmo.com/knowledgebase/article/macroing-faq)
- [Anti-triche](https://support.pokemmo.com/knowledgebase/article/faq-anticheat)
- [Sanctions](https://support.pokemmo.com/knowledgebase/article/penalty-policy)
- [Bannissement pour altération du client](https://support.pokemmo.com/knowledgebase/article/tampering-ban)

Tes réglages, tes tablettes et tes baies restent sur ton PC, dans
`%LOCALAPPDATA%\PkmHub`. Rien de tout ça n'est envoyé ailleurs.

## Un problème ?

Dans l'appli, ouvre les **Réglages** et clique sur **Signaler un problème** :
le signalement est préparé avec le journal de l'appli. Tu peux aussi ouvrir
une [issue](https://github.com/KnfxHub/PkmHub/issues) sur GitHub.

## Sources et remerciements

- **Baies** : durées, arrosages et récoltes d'après le
  [Berries Helper de PokeMMO Hub](https://pokemmohub.com/tools/berries).
- **Event** : essaims et alphas annoncés par
  [pokemmotools.org](https://pokemmotools.org).
- **Communauté** : merci à
  **[PokeMMO Duders](https://discord.com/servers/890279182867791932)**, le
  Discord de Patrouski.
- **Recopie d'écran** : [scrcpy](https://github.com/Genymobile/scrcpy) et
  [ADB](https://developer.android.com/tools/adb).
- Basé sur un projet de [Falcomfr](https://github.com/Falcomfr), sous licence
  MIT.

PkmHub n'est ni affilié à PokeMMO, ni à Nintendo, ni à The Pokémon Company.

## Licence

MIT. Voir [LICENSE](LICENSE) : la mention de copyright de Falcomfr doit être
conservée. Les composants tiers sont listés dans
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Pour modifier l'appli, voir [CONTRIBUTING.md](CONTRIBUTING.md).
