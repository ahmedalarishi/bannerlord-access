# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Rounds 166 to 175 are finished.
- New work goes public at each round's end, after one more reading of every new line (`docs/BUILDING-PRIVACY.md`).
- By the owner's word the development machine stays the main checker, with GitHub beside it from five commits on. Not built.
- Round 169's plan, `docs/PLAN-ROUND-169.md`: part one is built. Part two is seven cuts through the largest classes, each on the owner's word.
- Not verified in the game yet: 298 items of the field tests, the oldest from round 61. `tools/dev/field-tests-by-round.py` lists them by round.
- In the game's folder: the build of the branch `refactor/key-table`, made from 8b0f6ca9. It has rounds 153 to 174 and a faster table of the keys, and goes into `main` once a session has shown every key in order (A44). Verified on the development machine: its check start passed without a warning. The attack timing log is on there until the timing work is done.
- The sound output opened slowly a thirteenth time in round 158's log, in 8.5 seconds. The cause is not known. Opening at the main menu is built, and off by the owner's word until it is.
- Puluc's pawns wait beside the track and enter after a roll, and Space may have no way to bring one on. B10 asks it at the board; a fix waits for the owner's word.
- The translation: six families are on `main`, in all 12 languages (`docs/TRANSLATION-FAMILIES.md`). A native speaker reads them before a release carries them.
- The sound plan, `docs/SOUND-ENGINE.md`: after pulses come what is in the way (step 4), once more walks have stopped, and warnings in a fight (step 5). Q17 is asked before step 5 is built.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against it and does not run on an older one.
- 9321 tests passed at the end of round 175.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game. Its first lines name its six other files. First in line:

1. The clan screen with a town or castle of yours: its names (P23, P84), a number (P85), a new governor (P86). Without one: Period (P80, P81), your party (P82, P83), no money (P94).
2. The inventory or a trade: Period on an item (P77, P78), U on an animal (P72). A barter: whether they would accept (P57), a whole group (P67), "Auto Offer" (P58), quality and typed gold (P46, P47).
3. Beside a menu: somebody at war with you (T38), a lord's party (T5), Period on an option (M52), the keep and back (M51), Ctrl plus M to the map and back (M34). The same while you wait (M32, M33).
4. The party screen with P on the map: the two rows in front of your troops and their lists (P73 to P76), Talk on a companion (P49), F1 (P53), Period on a companion (P54), a captured lord's buttons (P50, T26), the other side (P43, P44).
5. The kingdom screen: a row for each name (X81, X82), Period (X66, X68), Enter (X58), Support (X57), a war's strategy (X51, X69), the election over a conquered town (X52, X70).
6. A siege that you command: the list of engines (X59 to X63), the camp (X46, X47, X61), the menu and the time (X45), the encounter panel (X48, X72), who comes into sight (X53), the assault (X65). In another lord's siege the same list (X64).
7. The map: W, A, S and D (M44), F1 (M20), an army's row (M22), M where you stand (M43), a party you follow (M27), and the notices (M28, M30, M31, M45, M46, M48). When their notice comes: a child's education (M36, M37) and an offer of marriage (M38, M39). In an army, Slash and the army's panel (M40 to M42, M50, X71).
8. The encyclopedia (P45, P63 to P65). Recruiting (T34, T35). In a scene, Slash (A17). In a new campaign, the training field's trainers (S25) and character creation (X42, X76 to X79). At the main menu, the keys (A28, A30 to A38, A40, A41); anywhere, A44.

## Next

1. When the owner says begin, and before a first version: a sound output that fails counts for that session alone; six pieces for the tests' time (both in `docs/BACKLOG.md`); what section 7 of `docs/CODE-REVIEW-ROUND-169.md` still names.
2. On their word as well: round 168's four answers, round 169's cuts, and shared checks.
3. The first version for players, after that: `docs/BUILDING-RELEASE.md` lists what it needs.
4. The troop deployment mode, `docs/DEPLOYMENT.md`, once the owner's design is there. The engines' places as an assault begins need no answer.
5. Puluc's waiting pawns (B10). And the next log with a slow opening (Q75), or with the short music of round 158's note 7.
6. The tour's first full run, when the owner takes it up, with Q71 answered first.
7. The translation's next family, from the words still English in `docs/BACKLOG-LANGUAGES.md`; and how Prism speaks a sign alone, when the move to Prism is taken up.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. The newest is Q137. None of it blocks the present work.
