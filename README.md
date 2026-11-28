<div align="center">

<img src="assets/app.png" alt="Knfx-Hub" width="112" height="112">

# Knfx-Hub

**Tes tablettes PokeMMO côte à côte sur le PC, avec les guides, les baies et les events sous la main.**

Basé sur un projet de [Falcomfr](https://github.com/Falcomfr) (licence MIT).
Fonctionne avec [ADB](https://developer.android.com/tools/adb) et
[scrcpy](https://github.com/Genymobile/scrcpy). Ce n'est pas un émulateur :
le jeu tourne sur la tablette, Knfx-Hub recopie son écran et range les fenêtres.

</div>

---

## Les onglets

La barre du haut garde quatre onglets toujours visibles.

- **Appareils** : tes tablettes et téléphones, et les applis ouvertes sur
  chacun. Le bouton **+** d'un appareil liste les applis de tous ses profils
  (principal, Second Space, Dual Apps, profil de travail…). Celles que tu
  coches s'ouvrent chacune dans sa fenêtre. **Tout lancer** ouvre d'un coup les
  tablettes cochées et PokeMMO PC, puis remet chaque fenêtre à sa place.
- **Guides** : les guides en tuiles, avec le lieu et le temps avant le rematch.
  Les raids 6☆ (Heatran, Cresselia, Meloetta, Cobaltium, Terrakium, Viridium)
  sont traduits tour par tour, avec les équipes P1 à P4 et la cible de chaque
  attaque. Le Gym Rerun 6 Pillars passe tout seul à l'arène suivante.
- **Baies** : le tableau des baies, avec l'arrosage au survol des gouttes.
- **Event** : les essaims, alphas et phénos postés par Alphapedia sur ton
  serveur Discord, traduits en français, avec un son et une pastille pour
  chaque nouvelle annonce (voir plus bas).

## Les fenêtres

- Côte à côte, grille, cadre à onglets, plein écran, quatre tailles
  prédéfinies, placement mémorisé.
- Cadenas de taille et cadenas de place : une fenêtre verrouillée ne bouge plus
  à la souris.
- PokeMMO PC est mis à sa place dès que sa fenêtre apparaît.

## Les tablettes

Écran de la tablette éteint pendant le jeu, son sur le PC, qualité d'image,
codec, clavier et souris simulés, reconnexion Wi-Fi, état de la tablette
(batterie, chauffe, lag) dans le titre des fenêtres. Knfx-Hub garde le Wi-Fi
en faible latence et met chaque appli ouverte à l'abri de l'économie
d'énergie d'Android.

Dans les réglages, `PackageName` (vide par défaut) désigne une appli à
retrouver toute seule sur tous les profils de toutes les tablettes.
Knfx-Hub ne fonctionne qu'avec des appareils Android.

## L'onglet Event

L'onglet Event affiche les essaims et les alphas annoncés par
[pokemmotools.org](https://pokemmotools.org), avec une notification et un son
pour chaque nouvelle annonce, traduite en français. Il n'y a rien à régler :
Knfx-Hub s'abonne lui-même aux deux flux publics que le site propose à tous
les joueurs (`ntfy.pokemmotools.org/swarmpings` et `/alphapings`).

Dans les réglages, deux cases choisissent ce qui s'affiche : Essaims et
Alphas. Les annonces sont relues toutes les 30 s. La dernière réponse de
chaque flux est gardée dans `%LOCALAPPDATA%\KnfxHub\event-*.json` : c'est le
fichier à regarder, ou à joindre à un signalement, quand une annonce est mal
lue.

## Installer et lancer

- **Pour jouer** : télécharge `KnfxHub.exe` sur la
  [page de la dernière version](https://github.com/KnfxHub/Knfx-Hub/releases/latest)
  et lance-le. Il n'y a rien à installer, pas même .NET. Au premier
  lancement, Windows peut afficher « Windows a protégé votre ordinateur » :
  clique sur **Informations complémentaires**, puis **Exécuter quand même**.
- **Les mises à jour** arrivent toutes seules : la nouvelle version se
  télécharge en arrière-plan et s'installe quand tu quittes l'appli. Une case
  dans les réglages permet de les couper.
- **Pour modifier l'appli** : double-clique sur `Lancer-KnfxHub.bat`. Il
  vérifie le SDK .NET 10, construit l'appli dans `programme\` et met à jour
  le raccourci « Knfx-Hub » du bureau.

En ligne de commande :

```bash
dotnet build KnfxHub.slnx
dotnet test KnfxHub.slnx
dotnet publish src/KnfxHub.App -c Release        # Windows : KnfxHub.exe
```

Les projets et espaces de noms s'appellent `KnfxHub.*`, l'exécutable
`KnfxHub.exe`, et les réglages vivent dans `%LOCALAPPDATA%\KnfxHub`.

## Sources

- **Baies** : durées, arrosages et récoltes d'après le
  [Berries Helper de PokeMMO Hub](https://pokemmohub.com/tools/berries).
- **Event** : essaims et alphas annoncés par
  [pokemmotools.org](https://pokemmotools.org).

## Réglages du dépôt

- **L'adresse du dépôt** est `github.com/KnfxHub/Knfx-Hub`. Elle est écrite à
  trois endroits qui doivent rester identiques (le test
  `RepositoryAddressTests` vérifie qu'ils le sont) : `Owner` et `Repository`
  dans `src/KnfxHub.Core/Updates/ReleaseChannel.cs`, `RepositoryUrl` dans
  `Directory.Build.props`, et le lien de sécurité dans
  `.github/ISSUE_TEMPLATE/config.yml`.
- `DiscordUrl` dans `src/KnfxHub.Core/ProductInfo.cs`, si tu as un serveur
  communautaire. Vide par défaut : les boutons Discord sont alors retirés.
- L'icône, dans `assets/app.png` et `assets/app.ico`.

## Licence

MIT. Voir [LICENSE](LICENSE) : la mention de copyright de Falcomfr doit être
conservée. Les composants tiers sont listés dans
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
