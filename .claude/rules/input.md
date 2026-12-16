---
paths:
  - "src/BannerlordAccess/Input/**"
  - "tests/BannerlordAccess.Tests/Input/**"
---

# Rules for keys

Read `docs/INPUT-SYSTEM.md` before changing how keys are read or bound: the plan, its stages and where each stands.

## Before a new key, or a key that moves

- Read `docs/KEYS.md`: what the game itself does with the key, where the player is. Read `docs/DECISIONS.md`, under "Keys": what the owner has ruled.
- A new key and a moved key are the owner's to decide. Ask with the question dialog, with one proposal first.
- Every key change goes into the manual, `PLAYING.md`, with the feature. Its key reference, "Every key, by where you are", is held to the key tables both ways by `tests/BannerlordAccess.Tests/Repository/KeyReferenceTests.cs`, which lists the few keys it treats apart, each with its reason.

## How keys behave here

- The mod reads keys raw, whoever has the keyboard, and consumes none. A key the game also reads acts twice.
- One exception, by the owner's word: in the smithy a patch keeps the game's Enter from forging (`Hooks/HarmonyPatches/SmithyEnterPatch.cs`). Such a patch answers the game's own method; it never touches the key. Each further case is put to the owner.
- The game's hotkeys take no notice of Shift, Ctrl or Alt. "Shift plus a key of the game" is not a free key.
- The game reads some keys when they come up. A key of the mod that gives the keyboard back to the game acts at key-up, on what it went down on, or its release lands in the game.
- A key that is also a typed letter does nothing at all where it has no meaning, speech included. H is the heading key and the letter h of every name field.
- Typing survives through real focus on the game's own text field, taken one tick after the key that opens it, so that key does not type itself. A dialog of the game takes the keyboard while it loads; there the key's letter is taken out a frame later (`NarrationCoordinator.FinishTextEcho`).
- Silence after a key means the game refused it.

## Tests first

A key table takes the input seam and the location seam, so it runs under the tests. Write the failing gesture first, with `FakeInputSource`, in the table's own test class under `tests/BannerlordAccess.Tests/Input`.

Each table's tests press every key the mod can read, alone and with Shift, Ctrl and both, and hold what each press does to a list: `tests/BannerlordAccess.Tests/Input/KeySweep.cs`. A new key, a moved one or a new modifier is a line in that list, written first. So is the order in which a table looks at its keys. The tests make every table in `tests/BannerlordAccess.Tests/Input/KeyTables.cs`.

The keys of a scene are read in `Input/SceneHotkeys.cs`, and the scene carries each out through `Input/ISceneKeyActions.cs`. The fight's keys, which the combat patch hands to the game, are read in `Input/CombatHotkeys.cs`.

Only the input seam's adapter reads the game's keyboard. `tests/BannerlordAccess.Tests/Repository/KeyboardReadsTests.cs` holds every file to that, and lists the few files that still read it themselves, each with its reason.

Check word of this file: thimble.
