# Round 153: keys you can change, and the election

Started 2026-12-18, finished 2026-12-20. State: finished.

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

## What was done

- The election popup's left panel, by an agent on its own branch, in six commits, taken into `main` in 1eb87f0. The popup reads the panel on its left, one of ten by the decision's kind, before the options.
- Step 1a, the groundwork, from 01b28ad to 8f6a1b2: one check of every key a player chooses, keys asked only where their action works, the bindings and the filter's claims made anew, the new keys F10 and the numpad's signs, and the game's own keys read from the game. A player hears one thing of it: the mod follows a key of the game's moved in the game's options (X44).
- Step 1b, the Controls tab, from 233fc7e to 1d41039:
  - the fifth tab of the mod's options, a row for each key a player can change, under its place or mode (233fc7e);
  - Enter or Space waits for the new key, and the rules judge it, with a question where the key is taken (33b284a, dd14002);
  - Backspace and the row that puts every key back (b80051b);
  - keys.txt, beside settings.txt, with only what differs (5c5626e);
  - the combat mode's row left the options screen; its filter's switch is the line CombatMode=false (7bdcfeb);
  - every hint that names a key a player can change names the player's (3842e68);
  - the game's actions named in the game's own words, read from its texts (2316e25);
  - the options check start reads the tab (1d41039).
- The documents: the manual's "Choosing your own keys", field tests A27 to A31, the input plan and the code map (7fac700); KEYS, the decisions, the questions and the backlog for step 1a (9d0f180, 8f6a1b2, caa1cfd).
- Round 154 ran beside it, by agents, and was finished first.

## What was decided

- The owner's answers and the approved plan are above, and in `docs/DECISIONS.md` under "Keys".
- Built the way that is easiest to undo, and put to the owner: the election popup's seven choices of words (Q83), and three of step 1b (Q94 to Q96): how a hint names a key a player changed, seven small choices on the Controls tab, and the sweep sounds' key sentence.

## What was verified, and how

Verified on the development machine:

- Each new rule was seen failing first, and the whole suite ran before each commit: 6297 tests at the end.
- Breaks on purpose in scratch clones, each rule broken alone. The election panel: 26, of which 24 were caught at once, and 2 once their tests were written. Step 1a: 73, of which 68 at once, and 5 with tests (df3a7e3, b411560). Step 1b, by an agent: 90, of which 81 at once. The other 9 passed the whole suite, and each was caught once its test was written (8c98d8a).
- Before each push, every commit not yet pushed was built and tested by itself, the commits were compared, and the privacy scan ran. Its only findings are the hooks path in the repository's local git settings, which a push never sends.
- The build went into the game. Three check starts on the build of 8c98d8a passed: the main menu, no warning, and the game closed by itself each time. The console's check passed. The options check read the Controls tab in the game, 47 keys, the first "Objectives and hints: Ctrl plus O", and the screen said "Sound tab, 1 of 5". Each start read the game's own name for its key, "Drop Weapon", from the game's texts. The plain start before it, on 2316e25's build, had passed as well.

Not verified in the game yet: everything of step 1b (A27 to A31, F20), X44, X20, and round 154's items. Nothing of it is heard yet.

## Measurements

- The filter in front of the game's keys, in the check starts on the development machine: one question took 0.011 to 0.019 microseconds without it, and 0.015 to 0.027 with it.
- Outside a scene the game asked 25 or 26 questions of its keys a frame, 77 at most; with the console up, 97, and 255 at most.

## Left open

- Q82 to Q96 await the owner's word, put to them as the round ends.
- The game's own keys on the Controls tab wait for a later round: `docs/INPUT-SYSTEM.md`, stage three.
- Alt stays out of the keys a player can choose. The backlog keeps it.
- The compare of the commits found a few lines of test setup written twice, in the election panel's tests and on the Controls tab's. They are short, and left as they are.
