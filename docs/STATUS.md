# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Rounds 166 to 179 are finished.
- The work in hand is the plan of round 179, `docs/PLAN-ROUND-179.md`, which the owner approved: the screens get Darkvision's way in full, in five builds. `docs/SCREEN-ENGINE.md` is for whoever builds it. Nothing of it is built yet. It goes on a branch of its own, `refactor/screens`, which begins at `refactor/key-table`.
- New work goes public at each round's end, after one more reading of every new line (`docs/BUILDING-PRIVACY.md`).
- Round 169's plan, `docs/PLAN-ROUND-169.md`: part one is built. Of part two the new plan takes up some steps, and the others wait for the owner's word.
- Not verified in the game yet: 301 items of the field tests, the oldest from round 61. `tools/dev/field-tests-by-round.py` lists them by round.
- In the game's folder: the build of the branch `refactor/key-table`, made from 3bdf3491: round 179's mends of the mod, and a faster table of the keys. Its check of every key (A44) comes with the plan's first build, or before. Verified on the development machine: its check start passed without a warning. The attack timing log is on there until the timing work is done.
- The sound output opened slowly a thirteenth time in round 158's log, in 8.5 seconds. The cause is not known. Opening at the main menu is built, and off by the owner's word until it is.
- The translation: six families are on `main`, in all 12 languages (`docs/TRANSLATION-FAMILIES.md`). A native speaker reads them before a release carries them.
- The sound plan, `docs/SOUND-ENGINE.md`: after pulses come what is in the way (step 4), once more walks have stopped, and warnings in a fight (step 5). Q17 is asked before step 5 is built.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against it and does not run on an older one.
- 9364 tests passed at the end of round 179.

## What can be tested now

None of the open tests on a screen has to be done before the plan's builds: each build rewrites those of its screens. What stays as it is can be tested now. The whole list is `docs/FIELD-TESTS.md`, and its first lines name its six other files. First in line:

1. Anywhere: every key in order (A44).
2. The map: W, A, S and D (M44), an army's row (M22), M where you stand (M43), a party you follow (M27).
3. A scene: Slash (A17), the campfire of a hideout where your troops are called (X85), the combat mode by hand (F17), the trainers of the training field (S25).
4. An assault that you lead (X65).
5. Puluc after a roll (B10): Space may have no way to bring a waiting pawn on. A fix waits for the owner's word.
6. Another keyboard layout (A42, A43).

## Next

1. Build 1 of the plan, in a session of its own. Round 168's four answers go in with it. Then builds 2 to 5.
2. The troop deployment mode, `docs/DEPLOYMENT.md`, after the plan. The owner named its model.
3. The first version for players, after that: `docs/BUILDING-RELEASE.md` lists what it needs.
4. The next log with a slow opening (Q75), or with the short music of round 158's note 7.
5. The tour's first full run, when the owner takes it up, with Q71 answered first.
6. The translation's next family, from the words still English in `docs/BACKLOG-LANGUAGES.md`; and how Prism speaks a sign alone, when the move to Prism is taken up.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. The newest is Q137. None of it blocks the present work.
