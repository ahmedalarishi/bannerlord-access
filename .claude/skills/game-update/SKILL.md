---
name: game-update
description: Find out what a new version of Bannerlord changes for Bannerlord Access, and mend it. Use when the game has updated itself, when the log names a member the game no longer has, or when the owner says the game's version changed.
---

# After a game update

The method is in `docs/BUILDING.md`, under "After a game update". That is its one home; follow it step by step. This page says how to go about it and what to tell the owner.

## First

1. Find out what is installed: the game's `Version.xml`, through the folder that `tools/Find-Bannerlord.ps1` returns. Find out whether the matching reference assemblies are published. Until they are, the old build may still run: read the owner's log for warnings before changing anything.
2. Tell the owner in one or two lines what changed and what you are about to check. An update is not a round of its own unless they say so.

## While going through the method

- The compiler and the contract test name what they can see. The rest is yours: member names inside lists built by hand, what the game's code does now, new screens, new key bindings.
- Prove each checker on a planted hit before believing its clean result. A scanner with a fault in its own pattern once hid two breaks for a whole pass.
- A changed screen is researched again from its prefab and its view model: the skill `game-research`. What a sighted player now sees decides what is spoken.
- A removed or a new key binding goes into `docs/KEYS.md`, with the new version beside it.

## Afterwards

- The game's version is pinned as `GameVersion` in `Directory.Build.props`. The status, the build guide, the front page and the manual each name it; a test names every one that did not follow the pin.
- What the update added and the mod does not cover yet goes into `docs/BACKLOG.md`.
- Every screen that was mended goes into `docs/FIELD-TESTS.md`: an offline test cannot show that the game still behaves as its code reads.
- Deploy, run the smoke start, and read the first lines of the log.
