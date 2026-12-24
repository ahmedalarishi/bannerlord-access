---
paths:
  - "src/BannerlordAccess/Hooks/**"
  - "src/BannerlordAccess/Abstractions/Adapters/**"
  - "src/BannerlordAccess/SubModule.cs"
---

# Rules for code that needs the running game

No offline test reaches this code. So it stays thin: every decision lives in a pure class under `Services`, `Narration` or `Audio`, with tests, and this code only reads the game and hands the answer on.

## Before writing

- Verify against the game's own code, decompiled, and say which version it was read on. The skill `game-research` has the steps.
- What lies in a folder is not what runs. Ask the running code: the log's first lines name the runtime the game runs the mod on.
- Mirror the game's own path for an action, call for call, and not a shortcut to its end. The game's click on the map clears a flag that its arrow keys leave up; a travel order that skips the flag is undone every frame.

## Traps that cost a round each

- A mission behavior is added before the mission's behaviors are initialized. One that is added later never gets its initialize call and stays dead.
- Never match one of the game's enum names by a part of it. The game's normal play mode has "Stop" in its name.
- A flag of the game means what the code that sets it means, not what its name says. Read who sets it. The focus flag never says "busy" for a person; a prisoner flag meant "is a prisoner", not "can be recruited now".
- A direction is checked against something outside the mod: the game's input code, or a physical outcome. Words and keys that share one mirrored sign agree with each other for weeks.
- In a campaign scene the game reads the map's panel keys too, and its hotkeys take no notice of Shift, Ctrl or Alt. `docs/KEYS.md` has the game's side.

## Patches

A Harmony patch is the last resort: narrow, and logged when it fails. The achievement patches are applied by hand, only when the player's settings say so. They must never carry a Harmony attribute.

## The wiring

- `src/BannerlordAccess/ModRoot.cs` builds the mod's parts from seams. The start makes only the game's side and hands it in; a guard lists what it may make.
- A patch reads its parts from `src/BannerlordAccess/Hooks/HarmonyPatches/PatchContext.cs`, which the start opens and closes. Nothing else reads it, nor the start's members.
- Static state that can be set stays where a guard lists its reason. What belongs to one scene is found through the game's scene, with `Mission.GetMissionBehavior`.
- The time comes from the one clock that is handed in.

## Logging

- No silent failure: every catch logs with enough to find the place. `EveryCatchLogsTests` holds it, with a list of the catches that hand their failure on.
- A diagnostic that can repeat is logged once for each distinct text, through the log's `DebugOnce`, `InfoOnce`, `WarnOnce` or `ErrorOnce`. One that was logged on every status read wrote 26,000 lines in a session and pushed the session before it out of the log.
- A log line is the field test's witness. When a change cannot be told by ear, say in its item of `docs/FIELD-TESTS.md` what the log must show.
- The log's place is asked of the game, in `src/BannerlordAccess/Abstractions/Adapters/PlayerFiles.cs`, and never built from a folder's name.
- A line may hold a path as it came. Every line passes `src/BannerlordAccess/Services/PrivateFolders.cs` on its way into the file, which writes a folder of the user's own by a short name.

## After a change here

Deploy and check with `tools/deploy-and-start.ps1`: it runs `tools/deploy.ps1`, then `tools/smoke-start.ps1` with both checks. The check start writes the mod's log into a folder of its own and reads it there, so the owner's two logs stay as they are. Never end the game by force: its next start then asks about safe mode and loads nothing until someone answers.

Check word of this file: anvil.
