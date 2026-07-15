# Tolk binaries

Screen-reader abstraction library used by the mod's speech layer.

| File | What it is | License |
|---|---|---|
| `x64/Tolk.dll` | Tolk core, stock x64 build | LGPL-3.0 (`LICENSE.txt`) |
| `x64/nvdaControllerClient64.dll` | NVDA controller client, loaded by Tolk when NVDA is running | LGPL-2.1 (`LICENSE-NVDA.txt`) |
| `x64/SAAPI64.dll` | System Access client, loaded by Tolk when System Access is running | Freely redistributable (see Tolk upstream `libs/`) |

- Upstream source: <https://github.com/dkager/tolk> (no binary releases are published upstream).
- These are the stock builds redistributed by Tolk-based games and accessibility mods
  (byte-identical set shipped by e.g. Paladin Oath; same builds Terraria Access ships).
  Verified locally: PE machine type x64 and the full `Tolk_*` C API export table present.
- JAWS and SAPI 5 need no client DLL here — Tolk reaches them over COM.
- The deploy script copies these next to the mod assembly in the game's module folder;
  `TolkSpeechProvider` preloads them from that directory by absolute path.
