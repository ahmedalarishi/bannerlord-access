# Tolk binaries

Screen-reader abstraction library used by the mod's speech layer, with the one client
library it needs a file for.

## The files

- `x64/Tolk.dll`: Tolk itself, a stock 64-bit build. 122,368 bytes. SHA-256
  `c4fb11d3ed236f27532c7ab8370ebde75133f322a069450f17e38d7548197225`.
  License: GNU Lesser General Public License, version 3 (`LICENSE.txt`), which builds on
  the GNU General Public License, version 3 (`COPYING-GPL-3.0.txt`).
- `x64/nvdaControllerClient64.dll`: the NVDA controller client, loaded by Tolk when NVDA
  is running. License: GNU Lesser General Public License, version 2.1
  (`LICENSE-NVDA.txt`). Its source is in the NVDA project, under
  `extras/controllerClient`.
- Not here any more: `x64/SAAPI64.dll`, the System Access client (85,984 bytes, SHA-256
  `5e7256de486fa91f5fd7d3d3650e7f6e60b75b6a60b09525ad8cac0d4bce29ab`). It was carried
  until round 104. It was an older build by Serotek without any license text; Tolk's
  documentation says only that client libraries are "distributed under their own
  license". The owner's decision: drop it, and add the makers' newer build if a System
  Access user ever asks.
  - Tolk looks for the file by name when it starts (`LoadLibrary` in its
    `ScreenReaderDriverSA.cpp`) and does without it when it is missing.
  - The newer build: since February 2025 its makers publish the library themselves,
    source and a build, as version 1.0.0 under the MIT license, at
    <https://github.com/PneumaSolutions/sa-api>. Their `api.txt` says an application has
    to ship the library with it, and that the build may be renamed to `SAAPI64.dll`.
  - The mod still preloads a `SAAPI64.dll` when one lies beside `Tolk.dll`, so a user
    can add that build themselves, and bundling it later needs the file and its notice
    and nothing else.

## Where they came from

- Upstream source: <https://github.com/dkager/tolk>. The project publishes no builds of its
  own (no releases, no tags), and its code has not changed since 2019.
- The NVDA client library is the very file in the `x64` folder of Tolk's own `libs`: its git
  object id is the same (checked 2026-11-28).
- `Tolk.dll` is the stock build that Tolk-based games and accessibility mods redistribute
  (the same file that Paladin Oath and Terraria Access ship). Which exact commit it was
  built from is not recorded anywhere; the repository is its source.
- Verified locally: 64-bit, and the full `Tolk_*` interface is exported.

## How they are used

- JAWS and SAPI 5 need no client library here: Tolk reaches them through COM.
- The deploy script copies the two files next to the mod's assembly in the game's module
  folder; `TolkSpeechProvider` loads them from there by full path. Their license texts go
  to the module's `Licenses\Tolk` folder. It also removes the old System Access file an
  earlier deploy left there (by its checksum, so a newer build someone added stays).
- The setup program carries the same two files inside itself.

Everything a release ships that was made by others is listed in
`THIRD-PARTY-NOTICES.md` at the repository's root.
