# Changelog

Based on version 0.15.5 of an MIT project by Falcomfr. Its history is in the original repository.

## [Unreleased]

## [1.1.8] - 2026-11-29

### Changed

- One PokeMMO per tablet. PokeMMO allows one game per device and can ban for client tampering: the "+" no longer offers to clone the game onto a new account, a PokeMMO found in a second profile is no longer shown (with a message), and a second PokeMMO is never launched on a tablet already playing.

### Added

- "Capture" tab: pick a Pokémon, its HP, status, level, the battle turn and place, and every PokeMMO ball is ranked by its chance to catch it, with the number of throws for 90%.

## [1.1.7] - 2026-11-29

### Changed

- The application is now called PkmHub: name, icon, executable (PkmHub.exe), data folder (%LOCALAPPDATA%\PkmHub), projects and namespaces (`PkmHub.slnx`, `src/PkmHub.*`).
- The %LOCALAPPDATA%\KnfxHub folder is moved once under the new name on first start: settings, devices, profiles and pictures follow.
- Versions already installed update as before: each release is also published under the old name KnfxHub.exe.
- The repository is now github.com/KnfxHub/PkmHub. The old address still redirects.
- The "Knfx-Hub" desktop and Start menu shortcuts are replaced by "PkmHub" ones, with the new icon.

## [1.1.3] - 2026-11-29

### Fixed

- Event: one alpha at a time, as in the game. A new alpha callout replaces the previous one, a mistake the site corrected. A callout the site takes back also leaves the tab.

## [1.1.2] - 2026-11-28

### Fixed

- Every tab, the Settings included, opens at the top of its page instead of keeping the previous tab's position.

## [1.1.1] - 2026-11-28

### Changed

- Berries: a click on the "Watering" or "Ready" title switches the column between the time left and the clock time. The choice is kept.
- Berries: "Ready in:" on two lines, like "Watering in:".

## [1.1.0] - 2026-11-28

### Added

- Berries: a link to PokeMMO Hub, where the times and yields come from. The sources are also credited in the README.
- Automatic updates from GitHub, with a box in the settings to turn them on or off. Unticked, the app only says a version exists.
- Berries: a Watering column with a timer. Blue, the time before watering opens; orange, the time left to water; red, late.
- Notices: a right click closes them as read, without opening the tab. For the Event, the red badge drops by one callout.
- Settings, Event: three boxes, Swarms, Alphas and Phenos. An unticked box takes its callouts off the Event tab and stops their notices and sound.
- Settings: a volume slider next to "Sound on", from 0 to 100%, for the Event's and the berries' sounds. The berries also ring with the sound chosen for the Event, no longer always with Asterisk.
- Event: a notice at the bottom right of the screen for each new swarm, alpha or pheno, as for the berries; a click opens the Event tab. The log also notes each place not yet translated (“Place to translate”).
- Devices tab: a session timer beside “Launch all”, since the first tablet opened. It starts at 0 min, runs while a window is open and resets two minutes after the last one closed. After 1 minute of session, the tablets' screens go dark one after the other, as with the “All” bulb, once per session.

### Changed

- Event: swarms and alphas now come from pokemmotools.org. No Discord bot or key to set any more: the tab works on its own, for every player. Phenos are removed, and the old bot key is erased from the settings.
- The repository is now github.com/KnfxHub/Knfx-Hub: automatic updates and the "Report a problem" button are on.
- Berries: the Watering and Ready columns show the clock time (water from, ready at). The running countdown moves to the tooltip.
- The tablets' windows no longer show the play time in their title. Each device's time stays on its row in the Devices tab.
- Event: phenos are in French (Tourbillons, Herbe mouvante, Poussières, Ombre · place · region), with only the possible Pokémon, its position, the HMs and the “Suicidal” warning. Giant Chasm corrected and fifteen Unova places added. A pheno goes 15 min after its ping, with the time left shown.
- The projects, namespaces and files are named KnfxHub (`KnfxHub.slnx`, `src/KnfxHub.*`).

### Fixed

- Session: the timer runs and the screens turn off after 1 min even with the app on another tab or hidden.
- Berries: the drops empty at the game's pace. A watering's 5 drops last until the next watering (12 or 15 h), instead of more than 17 h. As in the game, 2 drops when planted and 5 right after a watering.
- Problem window: the “Report a problem” button is hidden until the GitHub repository address is set; it opened a page that does not exist. Copying the report and opening the logs still work.
- Event: a callout posted twice (a short line, then a card) no longer counts twice on the badge, and sounds only once, even when the card comes at the next read.
- Event: when Discord asks to slow down, Knfx-Hub waits as long as it says before reading the channels again.
- Event: saving the settings during a read can no longer crash the app or bring back the old channels' callouts.

### Removed

- iPhone and iPad support: their windows, the HD picture and its USB driver, the `IosApp` setting, and the Python, uv and libusb downloads it needed. Knfx-Hub now works with Android only.
- The update service is no longer loaded at startup on the PC, nor its release-notes window.
- The last remains of the original project's game: texts, the battery alert for its companion apps, the icon script, the tests' examples.

## [1.0.0] - 2026-11-25

First official release of Knfx-Hub.

### Added

- Top bar: Devices, Guides, Berries and Event always visible, one click to switch between them. In a guide, a fixed "All guides" button replaces them.
- Guides: the list as tiles, 3 per row, with the place and the time left before the rematch.
- Guides: six 6☆ raids translated into French, turn by turn, with the teams P1 to P4, the target of each attack, the boss's HP and what to watch for: Heatran, Cresselia, Meloetta, Cobalion, Terrakion and Virizion.
- Raids: the boss in the middle, an ally on each side, their sheets on hover; a menu to pick the add when it changes from one fight to the next (Heatran, Terrakion, Virizion). The chosen add and P are forgotten after Defeated, on going back, or on closing.
- Raids: a "Defeated" box and the time left before the rematch at the top right; the window only grows for a raid.
- Gym Rerun 6 Pillars: additions from the official guide, and an automatic move to the next gym, centred, when a gym is ticked.
- Event: the swarms, alphas and phenos Alphapedia posts on your Discord server, read by your bot every 30 s or on demand, translated into French: Pokémon, place, region, since when, time left, male/female ratio and egg group. A callout goes away on its own once over.
- Event: a sound for each new callout, chosen among Windows' sounds or a file of your own, and a badge with the count on Knfx-Hub's taskbar icon.
- Event: the bot's key encrypted for your Windows account and never shown again.
- Launch all: a menu to tick the tablets and PokeMMO PC to open, launched one by one, then put back in their places.
- A button to bring the window back to its original size, on the Devices page.
- PokeMMO PC: put in its place as soon as its window appears, even with no tablet open.
- Position padlock: a locked tablet window, and PokeMMO PC under its padlock, can no longer be moved with the mouse.
- Settings: the bot's key, the channels and the sound of the Event tab are set with the rest of the app's settings.

### Changed

- Each tab goes down to the bottom of the window, with the same margin as on the sides; the bottom bar stays only on Devices.
- Berries: centred table, watering tooltip on the drops.
- The mouse wheel scrolls the page everywhere; a guide always opens at the top.
- Explanatory texts removed or turned into tooltips.
- Logs and settings backup named "knfxhub".

### Removed

- Automatic updates and the what's-new screen: a new version comes as a zip.

## [0.1.0] - 2026-11-23

### Added

- Windows tab: the size slider gives way to a size padlock beside the window list: lit, the window keeps its size and can only be moved.
- A "Column / Window" choice above the arrows: move all the open windows, or only the one chosen in the list.
- A "Step" list (2 to 16 pixels) sets how far each click of the move arrows goes.
- Windows tab: the column buttons sit at the grid's right, with arrows under them that move all the open windows together by small steps.
- Windows tab: "Column on the left / on the right" lines the open windows up against an edge, a slight space apart, each keeping its size.
- Windows tab: "Resize the windows freely" lets width and height change apart; black bands may show until the window is restarted.
- Windows tab: pick an open window above the placement grid, then click a cell to put that window alone there.
- While an app is open on a device, KnfxHub keeps its Wi-Fi in low-latency mode, so the game no longer lags with the screen off.
- A screen button on each device's line shows the device's real screen in a window.
- KnfxHub puts each open app on Android's battery-saving exemption list by itself, so the battery warning no longer needs a manual setting on most tablets.
- A power button on each device's line turns the device itself off, after a confirmation.
- The window can be resized from any edge or corner, and the logo in its header is larger.
- The screen bulb sits with the device's buttons.
- Each app's own icon shows on its line for many more apps: other icon names, the drawable folders and WebP images are now read.
- A light bulb (lit or not) for the screen is always on a device's line, even with no window open: the tablet then sleeps or wakes.
- Up and down arrows on each device's line move it, with all its accounts, in the list.
- Any Android app can be shown: tick it in a phone's "+" list, on any profile.
- Optional main app (`PackageName` setting), found by itself on every profile.

### Changed

- The bulb reads the tablet's real screen: locked by its power button or a double tap, it shows dark and lights it again; lit by hand, it offers to turn it off.
- The bulb keeps a lit screen on with Android's "stay awake" switch, so it no longer goes dark again on the lock screen after ten seconds; the switch goes back off with the bulb and on quitting.
- After the bulb lights a screen, KnfxHub no longer keeps it lit a minute with wake keys, which undid a press on the tablet's power button. The automatic screen-off option says it can be unticked to use the bulb alone.
- On quitting, every tablet whose screen KnfxHub had turned off is lit again for real: one could stay dark.
- Renamed KnfxHub: name, data folder (%LOCALAPPDATA%\KnfxHub) and executable (KnfxHub.exe).

### Removed

- Everything specific to the original project's game: its guides, its web tools and its companion apps.
- Links to the original Discord, website and update channel.
