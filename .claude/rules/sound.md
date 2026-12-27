---
paths:
  - "src/BannerlordAccess/Audio/**"
  - "tests/BannerlordAccess.Tests/Audio/**"
  - "src/BannerlordAccess/Abstractions/IAudioDevice.cs"
  - "src/BannerlordAccess/Abstractions/Adapters/OpenAl*.cs"
  - "libs/openal/**"
---

# Rules for the sound engine

Read `docs/SOUND-ENGINE.md` before changing anything here: the decision, the one code for each thing a sound says, the steps and where each stands.

## Every sound system

- A sound is placed from a read of the game made at the moment it plays. Nothing remembered goes into a sound. What a system keeps between two sounds is an identity or an order, never a place.
- A system asks the director before it sounds, with its rank: a warning, before what the player asked for, before standing guidance. A hold on the stage ends by itself. The rules are written at the top of `Audio/SoundDirector.cs`.
- A number the player's ear may change is a named constant at the top of its class, and a candidate for the options screen (`Narration/ModOptions.cs`).
- Volume alone never means anything. One code for each thing a sound says; the numbers are in `Audio/CueCoding.cs`.
- Every cue has its switch, and speech stays complete with all of them off. Nothing is loaded before a scene needs a cue that is on, or a key asks for a sound.

## The device and the library

- The device is reached only through `Abstractions/IAudioDevice.cs`. It opens away from the game's thread (`Audio/DeviceOpening.cs`), and a game that stops ticking has it paused (`Audio/SoundWatchdog.cs`).
- Making a cue's versions takes 0.05 to 0.3 seconds, by the cue. Do it off the game's thread, and stay silent until the sounds are there.
- Cue sounds are made by code and matched in loudness by measurement. A cue that cannot reach the common loudness without clipping is refused, never clipped. No sound files.
- Only a function that the library file offers by name may be bound by name; `NativeLibraryTests` checks it. The library's settings are named to it through the C runtime it reads them with, and read back from its own log.
- No line of the mod's log names a sound device, and nothing the mod reads from a device is its name: a headset's name can hold a person's. What the mod keeps of the library's words passes `Audio/LibraryLog.cs`, which takes the names out. `libs/openal/README.md` has the library's lines that name one.

## Tests

- Tests measure sound: rendered through the real library into memory and compared ear against ear. A direction is pinned against a convention that is not the mod's own, because a mirrored sign agrees with itself.
- A rule is broken on purpose once, in a scratch clone, and its tests have to fail.
- What has to be measured as it leaves the library is measured on a few short sounds, in every rendering (`RenderedCodesTests`), and never on a whole audition scene: those are rendered only where their files are written. Never start rendering from a static constructor: it hangs the test run.
- A round that changes a cue's loudness, a gain, or how many may sound at once writes the audition files before its last push (`tools/render-auditions.ps1`). Only there is a whole scene rendered, and one that is all but silent or reaches full scale is refused.
- Windows' speech synthesizer works on a thread of its own, or the test run never ends.

## Listening tests for the owner

One question for each file, with the values spoken inside the file. A spoken label has to fit its quiet slot: several short labels, not one long one. The skill `listening-test` has the steps.

Check word of this file: heron.
