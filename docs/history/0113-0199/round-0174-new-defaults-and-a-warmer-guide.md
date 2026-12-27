# Round 174: new defaults, and a warmer player guide

Started 2026-12-27, finished 2026-12-27. State: finished.

## The owner's notes

1. What round 173 left to the owner at GitHub is done: the trial's repository is deleted.
2. The public page works. Its text should be there to read as soon as somebody opens it.
3. The settings the owner has now become the mod's defaults: the path beacon and pulses on, a held arrow turning at 180 degrees a second, and the like.
4. A small job: the player guide should sound a little more like a person.

## What was decided

By the owner:

- The page stays as it is. GitHub shows its list of files before the text and has no setting for that. A small website was offered instead, and was not wanted: whoever opens the page can jump to the text by its heading.
- Steam achievements stay a question of the setup program, off at first, with its warning.
- The sounds that a new player hears in the first scene are explained in the guide alone. The mod says nothing about them by itself.

By the session:

- Six settings differed from the defaults. Four became defaults: the path beacon, pulses, the start in first person, and the speed of a held arrow. Achievements are the owner's answer above. The attack timing log stays off for players: it is an instrument for the work on warning sounds, and nobody hears it.
- A settings file that names a value keeps it. So nothing changes for a file that has these lines.
- A sound output that does not open switches the path beacon and pulses off and writes that into the settings file. With the cues on from the start, one bad start takes them from a new player until they find the switch. It stays so for now, and the question is Q138.

## What was done

- The four defaults, with every document that names them (fc539714). The settings file explains a switch by the value that changes something, so three of its lines turned round. The guide's first hour has a step on the first sounds: the coo, the chime, the growl and the tick.
- The comments of the files that this opened, by the rule of round 169 (501a5376). Eight files left the list of those that tell history.
- The guide (bb2fbbd6): a greeting, a sentence or two on what a section is good for, plainer words, and nothing of older builds any more.
- The branch `refactor/key-table` took in `main` by a merge (8b0f6ca9), so that the game has both.

## What was read from the game's code

Version 1.5.7, for what the guide now says about the training field:

- The Melee trainer is an enemy to the game all the time, and acts only while a training runs. The two of advanced melee change sides as their training goes. So a growl there is a trainer.
- Everybody on the field is made immortal as the scene begins, the player too, and the player's health is put back at its end. After a lost fight the game says that the training can be started again at the weapon rack.

## What was verified, and how

All of it on the development machine.

- Tests first: with the new tests and the old code 28 tests failed, all of them on the old defaults.
- Each of the four defaults was turned back on purpose in a scratch copy, and so were two of the file's lines. The path beacon's was held against two sets of tests, which makes seven breaks, all caught. The test that holds the file's lines to the defaults was seen failing there alone, since the old code kept the rule too.
- Each commit was built and tested by itself.
- The guide: its keys, numbers and quoted lines were compared before and after. Those that differ stand in the sentences that went or were written anew.
- The build of 8b0f6ca9 went into the game. Its check start passed: the main menu, the options, the console, and no warning in the log.

Not verified: a first start in the game without any settings file. Tests alone hold that.

## Measurements

- The last whole run of the tests: 9,321 passed in 32 seconds.

## Where lasting facts stand

- The defaults, and what was not chosen: `docs/DECISIONS.md`. What the sounds are: `docs/SOUND-ENGINE.md`.
- What a player reads: `PLAYING.md`. How it is written: `.claude/rules/docs.md`, under "The manual".
- What to try before a first version: `docs/BUILDING-RELEASE.md`.
