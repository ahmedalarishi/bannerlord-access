# Round 135: the mission behavior

Started 2026-12-11. State: in progress.

## The owner's notes

Given in the assistant's words, as always.

1. They asked what the next steps of the plans are.
2. Of four choices put in the question dialog, they chose step 6 of the plan of December, the mission behavior, as proposed.

## Progress

- The round runs on its own branch, `refactor/mission-behavior`, as a refactor does; `main` stays at f4f6ed8 until the owner's check in the game.
- Step 6's condition is met: the order panel has had its battles, in the owner's session of round 134.
- Step 6 has three parts, each in commits of its own: a key table for the keys of a scene over the tested input seam; the class cut by job, each part moved whole first; its spoken sentences moved into tested code. The owner's check is every key of a scene once, and one fight.
- The research is done. The class is 2,216 lines with about a dozen jobs. It makes 54 reads of the game's keyboard past the seam; the combat patch makes 10 more, and four other files 5 between them.
- No question went to the owner: a refactor changes no key, no word and no default.

### The design

1. The key table. `src/BannerlordAccess/Input/SceneHotkeys.cs` reads the keys of a scene through the seam, in the order the class read them, and hands each to `src/BannerlordAccess/Input/ISceneKeyActions.cs`, which the scene carries out. The arrows' turn and hold move with it. A second table reads the fight's keys for the combat patch, which reads the keyboard through the patches' way in. Then a guard: only the seam's adapter reads the game's keyboard, with the few kept places listed and their reasons.
2. The cut. Each job moves whole into a class of its own under `src/BannerlordAccess/Hooks`, one commit each: the attack timing log; the beacon and the sweep; the camera; the player's own body; what the player can interact with; the order bar's selection; the navigation. A script compares every moved method with the old one.
3. The sentences. Each family goes into a builder under `src/BannerlordAccess/Services`, tests first, word for word as they are. The sentence guard is lowered with each.

### Where it stands

- Part 1 is done, in three commits: the scene's key table, the fight's key table, and the guard over the game's keyboard. The suite has 4,297 tests.
- Part 2 is done, in ten commits. Two scripts move a class's members whole and compare every member with the commit before, and a third finds a block lifted out of a method among the old lines; each was seen catching a planted change. Then one commit for each of the seven parts, and one for the behavior's own summary. The navigation was cut before the beacon and the sweep and before what the player can interact with, because both read its navigator.
- The behavior went from 2,089 lines before the cut to 401; it had 2,216 at the round's start. No member was lost in any cut, and every difference is named in its commit.
- Next: part 3, the sentences.
