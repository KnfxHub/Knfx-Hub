# Third-party components

PkmHub is published under the MIT licence. It relies on third-party
components that keep their own licence. This file lists those components,
how they reach the user, and the obligations that follow from that.

No copyright notice or third-party licence text may be removed.

## Overview

| Component | Licence | Distribution mode |
|---|---|---|
| scrcpy | Apache License 2.0 | Downloaded from GitHub on first launch |
| SDL (patched) | zlib | File embedded in the executable, written over scrcpy's |
| Android SDK Platform Tools (adb) | Android SDK License Agreement | Downloaded from Google on first launch |
| .NET runtime | MIT | Included by the self-contained publish |
| CommunityToolkit.Mvvm | MIT | NuGet package |
| Serilog and its sinks | Apache License 2.0 | NuGet packages |
| Microsoft.Extensions.* | MIT | NuGet packages |
| Microsoft.Web.WebView2 | Proprietary Microsoft licence | NuGet package, engine provided by Windows |
| Avalonia (Mac version) | MIT | NuGet packages, included in PkmHub.app |
| SkiaSharp, HarfBuzzSharp (Mac version) | MIT | NuGet packages, native libraries included in PkmHub.app |
| Discord logo | Discord's brand guidelines, see below | Vector outline in the configurator's XAML |
| PokéAPI data (catch rates, names) | BSD 3-Clause | Table embedded in PkmHub.Core (Capture/species.json) |
| xUnit, coverlet | Apache License 2.0, MIT | Test dependencies, not distributed |

## scrcpy

- Project: https://github.com/Genymobile/scrcpy
- Copyright: Copyright (C) 2018 Genymobile, Copyright (C) 2018-2026 Romain Vimont
- Licence: Apache License 2.0

The Apache 2.0 licence allows redistribution. PkmHub still downloads
scrcpy on the user's machine, from the official archive published by the
project on GitHub, through the same verified mechanism as for ADB. Two
reasons: the installer stays light, and there is only one setup path to
maintain and to test.

The corresponding obligations are met as follows:

- the upstream archive contains its own `LICENSE.txt`, extracted as is
  and kept next to the executable;
- PkmHub does not modify any scrcpy file. The approach used to launch an
  application on a secondary Android user requires no modification, as
  explained in `docs/DECISIONS.md` and
  `third_party/scrcpy/MODIFICATIONS.md`;
- should a modification ever become necessary, it would be recorded in
  that same file, together with a reproducible patch.

The archive's `SDL3.dll` is the exception: PkmHub replaces it with a
patched build of SDL, see the SDL section below.

scrcpy's Windows archive itself contains a copy of `adb.exe`. PkmHub does
not use it: it uses its own, obtained directly from Google, whose version
it controls. The path to it is given by the `ADB` environment variable,
which scrcpy honours.

On macOS, PkmHub downloads the project's Apple Silicon archive of the same
version, through the same verified mechanism:
https://github.com/Genymobile/scrcpy/releases/download/v5.0.1/scrcpy-macos-aarch64-v5.0.1.tar.gz .
Its `LICENSE` is extracted as is and kept next to the executable. That
archive also contains a copy of `adb`, which PkmHub does not use either:
scrcpy is given the platform tools' `adb` through the same `ADB`
variable. Only the Windows archive receives the patched SDL; the macOS
archive is left untouched. Should the download fail, a copy of scrcpy the
player installed (with Homebrew, for instance) is used instead; PkmHub
does not distribute that copy.

On Linux x86_64 the same applies to the project's Linux archive,
https://github.com/Genymobile/scrcpy/releases/download/v5.0.1/scrcpy-linux-x86_64-v5.0.1.tar.gz ,
whose bundled `adb` is not used either. On Linux ARM, with no official
archive, only a copy the player installed is used.

PkmHub is not affiliated with Genymobile or the scrcpy authors, and does
not use their name or logos as part of its own identity.

## SDL

- Project: https://github.com/libsdl-org/SDL
- Copyright: Copyright (C) 1997-2026 Sam Lantinga
- Licence: zlib

PkmHub embeds a build of SDL release-3.4.18 with one patch, so that a game
window docked in a tab receives text input, and writes it over the
`SDL3.dll` of scrcpy 5.0.1. This is an altered version, not the original
software. The patch, the reason for it, the rebuild procedure and SDL's
licence are in `third_party/sdl/`.

## Android SDK Platform Tools (adb)

- Publisher: Google LLC
- Licence: Android Software Development Kit License Agreement
- Official, versioned source, and therefore of immutable content:
  https://dl.google.com/android/repository/platform-tools_r37.0.1-win.zip
  on Windows, and
  https://dl.google.com/android/repository/platform-tools_r37.0.1-darwin.zip
  on macOS

  The "latest" address is not used: its content changes without notice,
  and the checksum recorded in `build/dependencies.json` would no longer
  mean anything.

The Android SDK's licence agreement does not allow redistribution of the
binaries. The platform tools are therefore **not** included in the
repository or in the installer, nor in the macOS application. PkmHub
downloads them from the official URL above for its system, on first
launch, into the user's data folder, and verifies the archive before
extracting it. On macOS and Linux, should that download fail, an `adb`
the player installed (with Homebrew or scrcpy's archive, for instance) is
used instead; PkmHub does not distribute that copy either.

The user is informed of this: on first launch, a window names each
component, its version and the address it comes from, and shows the
progress of the download and then of the verification. No other source
is used.

## .NET

- Publisher: Microsoft Corporation
- Licence: MIT
- https://github.com/dotnet/runtime

PkmHub is published self-contained: the .NET runtime is included in the
application, which the MIT licence allows.

## CommunityToolkit.Mvvm

- Project: https://github.com/CommunityToolkit/dotnet
- Licence: MIT

## Serilog

- Project: https://github.com/serilog/serilog
- Licence: Apache License 2.0
- Packages used: `Serilog.Extensions.Hosting`, `Serilog.Sinks.File`,
  `Serilog.Sinks.Debug`

Application logging. Distributed with the executable.

## Microsoft.Extensions.Hosting and Microsoft.Extensions.Logging.Abstractions

- Project: https://github.com/dotnet/runtime
- Licence: MIT

Generic host and logging abstractions, from the same repository as the
.NET runtime. Distributed with the executable.

## Microsoft.Web.WebView2

- Publisher: Microsoft Corporation
- Project: https://developer.microsoft.com/microsoft-edge/webview2/
- Licence: Microsoft distribution terms, **which are not a free**
  **licence**. See the licence file shipped with the NuGet package.

This is the only dependency of this kind. Two distinct things follow
from that: the NuGet package, which only brings the bootstrapper and the
managed bindings, is distributed with the executable; the rendering
engine itself is **not** distributed by PkmHub, it is provided with
Windows 11 and reaches Windows 10 through Microsoft Edge. Its absence is
detected and reported to the user; it only prevents the guide windows.

## PokéAPI data

- Project: https://github.com/PokeAPI/pokeapi
- Used: the species' catch rate, type and English, French and Spanish
  names for the 649 Pokémon of the first five generations, taken from
  `data/v2/csv` on 2026-11-29 and reduced to `src/PkmHub.Core/Capture/species.json`
  for the Capture tab's calculator.
- Licence: BSD 3-Clause, reproduced below.

```
Copyright (c) © 2013–2023 Paul Hallett and PokéAPI contributors (https://github.com/PokeAPI/pokeapi#contributing). Pokémon and Pokémon character names are trademarks of Nintendo.

All rights reserved.

Redistribution and use in source and binary forms, with or without modification, are permitted provided that the following conditions are met:

* Redistributions of source code must retain the above copyright notice, this list of conditions and the following disclaimer.

* Redistributions in binary form must reproduce the above copyright notice, this list of conditions and the following disclaimer in the documentation and/or other materials provided with the distribution.

* Neither the name of PokéAPI nor the names of its contributors may be used to endorse or promote products derived from this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```

## Discord logo

- Source: Discord's brand kit, https://discord.com/branding
- Where: the key that opens the PkmHub server, at the foot of the
  configurator, drawn as a vector outline in `ConfiguratorWindow.xaml`

Discord's brand guidelines let a community use the mark to link to its
own server, which is all this key does. It is shown whole and
unaltered, in a single colour, as those guidelines allow; the colour is
the interface's text colour so the key stays as quiet as its
neighbours.

**The mark is not covered by PkmHub's MIT licence.** It remains
Discord's trademark. PkmHub is not affiliated with Discord.










## xUnit

- Project: https://github.com/xunit/xunit
- Licence: Apache License 2.0

Test dependency only, absent from the distributed application.

## Trademarks and content of mirrored applications

The icons and names of the applications installed on the phone are read
from the device and displayed locally in the picker, solely so the user
can recognise their own applications. They are neither redistributed
nor stored outside the user's machine, nor used as communication
material for PkmHub.

The only two images in the repository, `assets/app.png` and
`assets/app.ico`, are the owner's own in-game avatar, for personal use.



## Adding a dependency

Before adding a third-party component:

1. check that its licence allows the intended use, including
   redistribution;
2. if redistribution is not allowed, prefer downloading from the
   official source, with verification;
3. add an entry in this file, with the link, the licence and the
   distribution mode;
4. keep the licence and notice files provided upstream.
