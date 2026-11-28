# Tolk binaries

Screen-reader abstraction library used by the mod's speech layer, with the two client
libraries it loads.

## The files

- `x64/Tolk.dll`: Tolk itself, a stock 64-bit build. 122,368 bytes. SHA-256
  `c4fb11d3ed236f27532c7ab8370ebde75133f322a069450f17e38d7548197225`.
  License: GNU Lesser General Public License, version 3 (`LICENSE.txt`), which builds on
  the GNU General Public License, version 3 (`COPYING-GPL-3.0.txt`).
- `x64/nvdaControllerClient64.dll`: the NVDA controller client, loaded by Tolk when NVDA
  is running. License: GNU Lesser General Public License, version 2.1
  (`LICENSE-NVDA.txt`). Its source is in the NVDA project, under
  `extras/controllerClient`.
- `x64/SAAPI64.dll`: the System Access client. Tolk looks for it by name when it starts
  (`LoadLibrary` in its `ScreenReaderDriverSA.cpp`) and does without it when it is
  missing; nothing else needs it. 85,984 bytes. SHA-256
  `5e7256de486fa91f5fd7d3d3650e7f6e60b75b6a60b09525ad8cac0d4bce29ab`.
  License: none is stated for this file. It is an older build by Serotek that came
  without a license text; Tolk's documentation says only that client libraries are
  "distributed under their own license". Since February 2025 its makers publish the
  library themselves, source and a build, as version 1.0.0 under the MIT license:
  <https://github.com/PneumaSolutions/sa-api>. Their `api.txt` says an application has
  to ship the library with it, and that the new build may be renamed to `SAAPI64.dll`.
  Replacing this file with that build is planned (round 103).

## Where they came from

- Upstream source: <https://github.com/dkager/tolk>. The project publishes no builds of its
  own (no releases, no tags), and its code has not changed since 2019.
- The two client libraries are the very files in Tolk's repository (`libs/x64`): their
  git object ids are the same (checked 2026-11-28).
- `Tolk.dll` is the stock build that Tolk-based games and accessibility mods redistribute
  (the same file that Paladin Oath and Terraria Access ship). Which exact commit it was
  built from is not recorded anywhere; the repository is its source.
- Verified locally: 64-bit, and the full `Tolk_*` interface is exported.

## How they are used

- JAWS and SAPI 5 need no client library here: Tolk reaches them through COM.
- The deploy script copies the three files next to the mod's assembly in the game's module
  folder; `TolkSpeechProvider` loads them from there by full path. Their license texts go
  to the module's `Licenses\Tolk` folder.
- The setup program carries the same three files inside itself.

Everything a release ships that was made by others is listed in
`THIRD-PARTY-NOTICES.md` at the repository's root.
