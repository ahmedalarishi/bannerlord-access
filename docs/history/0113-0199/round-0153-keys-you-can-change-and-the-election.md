# Round 153: keys you can change, and the election

Started 2026-12-18. State: open.

## The owner's notes

The owner's answers to the four questions that ended round 152, given in the assistant's words.

1. Signs: the way on is decided after A23 is heard. Q80 stays open until then.
2. The town management screen keeps its three words: a project's level, its progress as a percentage where the game's words give none, and the reserve's gold as a row.
3. This round: the input system's stage two, keys you can change, by the assistant; and the election popup's left panel by a subagent, Opus 5.5 at its highest effort, where it can be done apart.
4. The hooks path in the repository's local git settings: the owner asked whether it is ever pushed, and wants it dealt with if it is. It is not: a push sends commits and branches, never that file.

## The owner's answers

The plan for stage two was put to the owner in two rounds of questions, then the plan dialog.

- Fixed are every key of a menu or a screen, the arrows, Ctrl plus F11, and the keys of the console, the text box and the quiz. The rest can change.
- One key for each row. A key that differs by mode has a row of its own.
- A key that another action of the mod has: a warning explains it and asks. Enter gives the key, and the other action is left with none; Escape cancels. A choice puts every key back.
- A key the game reads there holds after the same kind of warning, and acts once.
- The game's own keys are to be changeable from the mod's options too, so that an action such as dropping a weapon keeps a key when its own is taken.
- At the owner's request the plan went to a critical review, on Fable 5.2 at its highest effort, with an eye to what a game update could break. The plan took in each finding that held.
- The new keys are F10 and the numpad's signs; NVDA leaves the numpad to the game while Num Lock is on. The owner caught that Backslash is the game's own key in a scene, and asked that a key be researched deeper before it is offered.
- Modes instead of a switch: regular play, combat, and later troop deployment, each with keys of its own. The combat mode loses its on and off row.
- The plan of rounds 153 and 154 was approved. The game's keys on the Controls tab wait for the next round.

## Progress

- The record is opened.
- The answers are taken in, and the plan is approved.
- The election popup's left panel is done, by an agent on its own branch, in six commits, with 26 breaks on purpose, each caught once two tests were added. `main` took it in 1eb87f0. Its seven choices of words wait for the owner as Q83.
- Step 1a, the groundwork, is done, from 01b28ad to 8f6a1b2. A player hears none of it but one thing: the mod follows a key of the game's moved in the game's options (X44). Each new rule was seen failing first.
- 73 breaks on purpose in two scratch clones: 68 were caught at once. Each of the other five showed a rule no test held, and was caught once its test was written: df3a7e3 and b411560.
- The documents: KEYS, the input plan, the code map and the build guide (9d0f180, 8f6a1b2); the decisions, the questions, the backlog, the manual and X44 (caa1cfd).
- Round 154 ran beside it, by agents, and is finished. The push of this checkpoint follows the three checks.
- Step 1b's code is done, from 233fc7e to 1d41039: the Controls tab; choosing a key, with its rules and questions; Backspace, and the row that puts every key back; keys.txt; the combat mode's row gone, its filter's switch a line of settings.txt; every hint that names a key a player can change names the player's; the game's own names for its keys; and the options check's line. Each new rule was seen failing first.
- Round 154's work and step 1b's were deployed from 2316e25. The plain check start passed, verified on the development machine: the main menu, no warning, the game closed by itself, and the game's own name for its key read in the game, "Drop Weapon".
- Next: the breaks on purpose for step 1b; its documents (the manual, the field tests, the decisions, the input plan, the code map, KEYS); a deploy with the options check's line, then the check starts with the console and with the options.
