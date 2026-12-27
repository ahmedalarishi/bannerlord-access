# Round 175: small things on the public page

Started 2026-12-27, finished 2026-12-27. State: finished.

## The owner's notes

1. The question of round 174: a sound output that does not open counts for that session alone. Is it only a precaution? What is still looked for is the slow opening.
2. Before a first version for players come the pieces for the tests that were prepared and not worked through, and what else the helpers brought. Not now: the owner says when to begin. And how long do the tests take by now?
3. The public page has a heading for its topics. If the mods for Pathfinder and for Civilization V have none, it goes.
4. The page should link the very Harmony that is used, the one from the Steam Workshop.

## What was decided

- Q138, by the owner: the path beacon and pulses go off for that session alone, and the settings file stays as it is. It is not built. It waits with the rest of note 2.
- The order, by the owner: what was prepared comes before a first version. `docs/STATUS.md` has it under "Next".

## What was done

- The topics are taken off the public page. Neither of the two mods has any, and those for Terraria, Grim Dawn and Civilization VI have none either.
- The front page and the guide link "Harmony Updated" (731ea3ba): in the step where the setup program may send a player to the Workshop, in the guide's requirements, and in the credits. The credits name all three: Harmony's author, the module by BUTR, and the rebuild for newer versions of the game.

## What was found on the way

- It is only a precaution so far. Logs of eight sessions are kept. Six of those opened the sound output, in 1.1 to 8.5 seconds, and none failed. A slow opening has no time limit in the code and never counts as a failure.
- The setup program sends a player without Harmony to the Workshop and does not say which item. It stands in the backlog.
- The scan of the whole history took 113 seconds in round 171 and takes 182 to 204 now. The reason was not looked for.

## What was verified, and how

All of it on the development machine.

- The Harmony in the game's folder is that Workshop item, file for file. Steam's own list says that the item is for Bannerlord, that everybody can see it, and that it is an unofficial rebuild of the one by BUTR.
- The public page was loaded from outside after the topics went. It has no such heading, and a page that has topics shows one.
- Each commit was built and tested by itself.

## Measurements

- The last whole run of the tests: 9,321 passed in 29 seconds.
- Six whole runs in round 174 took 26 to 33 seconds each. One commit, built and tested by itself, took 52 to 61.

## Where lasting facts stand

- What was decided: `docs/DECISIONS.md`. What waits: `docs/STATUS.md` and `docs/BACKLOG.md`.
