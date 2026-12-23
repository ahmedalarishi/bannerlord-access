# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 163 is finished. Its record is `docs/history/0113-0199/round-0163-siege-engines-on-the-map.md`. Round 164 is being built: other keyboards, and what menus, the party screen, the trade and some pages do not say yet.
- New, not heard yet:
  - The menu of a siege that you command ends with "Siege engines". Space opens the list: the places for engines, the walls, the enemy's engines. Space on a place of yours chooses what is built there, and "Cancel" asks first. A camp ready without an engine says so once.
  - Enter presses the row on the kingdom's, the clan's, the quests and the town management screen. In an army each party's popup says its first action. In a menu that turns into another the arrows begin at the top.
- New from round 162, not heard:
  - Ctrl plus M turns from a menu to the map and back. Shift plus Tab is the game's again and leaves the menu. In a scene Ctrl plus M is the path beacon's.
  - With W, A, S and D the ground is said as you let go. A notice on a place names and chooses it, and one on a trait opens the character sheet at Traits.
  - What the game says of a press comes first and whole. A row with nothing to press says so.
- New from rounds 160 and 161, not heard: an offer of marriage, a child's education, the choice of an heir and the end of a campaign; in an army Slash, for the notices and the army's panel; a troop's upgrade path, forgotten off its row; F1 in character creation, "increased"; after a story notice the name of what is behind it.
- New from rounds 158 and 159, not heard: a story notice that asks, answered with the arrows and Enter; on the party screen Left, Right and U on a hero, and the name of the other side; a kingdom's armies as one selector, and the election over a conquered town; a barter's quality and typed gold; in a menu that waits 1, 2 and 3, and Space, which only chooses; influence as a word.
- Still not heard, from rounds 150 to 157: Ctrl plus O and Escape in a scene; the game's own keys on the Controls tab, and yours in keys.txt; the combat mode's off switch in settings.txt; a sign typed alone; the arrows, Home and End in a text box; the kingdom's proposals; F1 and F4 in character creation.
- In the game's folder that the owner tests with: the build of `main` made from 997fa6df, with rounds 153 to 163. Verified on the development machine: its three check starts passed, with no warning. Its settings file has the attack timing log switched on until the timing work is done.
- The sound output opened slowly a thirteenth time in round 158's log, in 8.5 seconds. The cause is not known. Opening at the main menu is built and switched off, by the owner's word, until it is understood.
- Every Puluc pawn waits beside the track and enters after a roll, and Space may have no way to bring one on. B10 asks it at the board; a fix waits for the owner's word.
- The translation: six families are on `main`, in all 12 languages; `docs/TRANSLATION-FAMILIES.md` tells them. A native speaker reads their words before a release carries them.
- The sound plan, `docs/SOUND-ENGINE.md`: after pulses come what is in the way (step 4), once more walks have stopped, and warnings in a fight (step 5). Q17 is asked before step 5 is built.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- 7891 tests pass.
- Not verified in the game yet, by the last round that touched them:
  - Round 163: M49 to M51, X47, X59 to X65. Round 162: B11, M33 to M35, M44 to M48, X53, X57, X58. Round 161: M43, T24, X42.
  - Round 160: M36 to M42, P51, X55, X56. Round 159: M30, P49, P50, T26 to T29.
  - Round 158: A28, A39, M18, M20 to M28, M31, M32, P43 to P48, T23, T25, X18, X20, X45, X46, X48, X50 to X52, X54.
  - Rounds 153 to 157: A23, A25, A27, A30 to A38, F20, F27, F28, P41, P42, S37, S39 to S41, T9, T17 to T22, X44.
  - Rounds 144 to 152: A14, A17 to A21, A24, B2, F13, F17, F23 to F26, M14, M19, P32, P33, P37 to P39, S28, S29, S31 to S36, S38, T11, T12, T14, T16, W3, X5, X19, X24, X33, X34, X36 to X40, X43.
  - Earlier rounds: what the lists hold besides, such as the smithy's W1 to W8 and W10, the translation's X21 to X32, B10, S25, S26 and the campaign options (A12, P28).

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game. The map has its own file, `docs/FIELD-TESTS-MAP.md`, and so have a kingdom and a siege, `docs/FIELD-TESTS-KINGDOM.md`, and scenes and fights, `docs/FIELD-TESTS-SCENES.md`. What needs something special first is in `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. A siege that you command: the list of engines and what you choose there (X59 to X63), the camp (X46, X47, X61), the menu and the time (X45), the encounter panel (X48), who comes into sight (X53), the assault (X65). In another lord's siege the same list (X64).
2. A town's first menu: the keep and back (M51), Ctrl plus M to the map and back (M34). The same while you wait (M33), with the time keys and Space (M32).
3. The map: W, A, S and D (M44), G at a town's gate (M47), F1 (M20), an army's row (M22), M where you stand (M43), a party you follow (M27), and the notices (M28, M30, M31): on a place (M45), a trait (M46) and a new army (M48).
4. Enter: on the quests screen and in "Manage town" (M49), on the kingdom's and the clan's screen (X58). On the kingdom's also Support, and what the game answers (X57); the list of armies (X18), a war's strategy (X51), and the election over a conquered town (X52).
5. The party screen with P on the map: Talk on a companion (P49), a captured lord's two buttons (P50), the question behind the second (T26), a troop's upgrade path (P51), and the other side (P43, P44).
6. When their notice comes: a child's education (M36, M37) and an offer of marriage (M38, M39). In an army, Slash and the army's panel (M40 to M42, M50).
7. The encyclopedia's parts (P45), a barter's quality and typed gold (P46, P47). In a new campaign, F1 at each step of character creation (X42).
8. The keys, at the main menu: the game's own on the Controls tab (A32 to A38), then your own of the mod's (A27, A28, A30, A31).

## Next

1. Round 164, and the questions that its helpers bring.
2. The troop deployment mode, `docs/DEPLOYMENT.md`: the engines' places as an assault begins, then hearing where each formation stands, and moving one once Q113 to Q115 are answered.
3. Puluc's waiting pawns (B10). And the next log with a slow opening (Q75), or with the short music of round 158's note 7.
4. The tour's first full run, when the owner takes it up, with Q71 answered first.
5. The translation's next family, from the words still English in `docs/BACKLOG-LANGUAGES.md`; and how Prism speaks a sign alone, when the move to Prism is taken up.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
