# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 162 is finished. Its record is `docs/history/0113-0199/round-0162-the-notices-the-camera-and-the-key-to-the-map.md`.
- New from it, not heard yet:
  - Ctrl plus M turns from a menu to the map and back. Shift plus Tab is the game's again and leaves the menu. In a scene Ctrl plus M is the path beacon's.
  - With W, A, S and D the ground is said as you let go. A notice on a place names and chooses it, and one on a trait opens the character sheet at Traits.
  - What the game says of a press comes first and whole. Enter presses the row on the kingdom screen and the clan screen. On every screen a row with nothing to press says so.
- New from rounds 160 and 161, not heard:
  - An offer of marriage, with "Accept" and "Decline" as rows; Escape opens the pause menu and declines nothing. A child's education, page by page. The choice of an heir. The end of a campaign, with its numbers in five categories.
  - In an army Slash on the map offers the notices and the army's panel. A troop's upgrade path is forgotten as the cursor leaves its row. F1 in character creation says "increased". After a story notice you hear the name of the menu or the screen behind it.
- New from rounds 158 and 159, not heard:
  - A story notice that asks, such as before a lord is executed, is answered with the arrows and Enter. On the party screen Left, Right and U are a hero's buttons.
  - The kingdom screen's list of armies is one selector. An election over a conquered town has a ruler's own keys. The party screen's other side goes by the screen's name for it, and a barter says an item's quality and takes typed gold.
  - In a menu that waits, Space only chooses, and 1, 2 and 3 are answered. A siege says when its camp and its engines are ready. Influence is said as a word.
- Heard since, by the owner's word or round 162's logs: the brackets' new words, Period and Ctrl plus Period on a place and on a party, an enemy in sight, the list of notices, the kingdom's other lists, and the turn to the map in a town.
- Still not heard, from rounds 150 to 157: Ctrl plus O and Escape in a scene; the game's own keys on the Controls tab, and yours in keys.txt; the combat mode's off switch in settings.txt; a sign typed alone; the arrows, Home and End in a text box; the kingdom's proposals; F1 and F4 in character creation.
- In the game's folder that the owner tests with: the build of `main` made from dc5eaeb1, with rounds 153 to 162. Verified on the development machine: its three check starts passed, with no warning. The settings file there has the attack timing log switched on, since round 103, until the timing work is done.
- The sound output opened slowly a thirteenth time, in round 158's log: 8524 ms, 5056 of them loading the library and 3065 deleting its old log. The cause is not known. Opening at the main menu is built and switched off, by the owner's word, until it is understood.
- Every Puluc pawn waits beside the track and enters after a roll, and Space may have no way to bring one on. B10 asks it at the board; a fix waits for the owner's word.
- The translation: six families are on `main`, in all 12 languages; `docs/TRANSLATION-FAMILIES.md` tells them. A native speaker reads their words before a release carries them.
- The sound plan, `docs/SOUND-ENGINE.md`: after pulses come what is in the way (step 4), once more walks have stopped, and warnings in a fight (step 5). Q17 is asked before step 5 is built.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- 7736 tests pass.
- Not verified in the game yet, by the last round that touched them:
  - Round 162: B11, M33 to M35, M44 to M48, X53, X57, X58. Round 161: M43, T24, X42. Round 160: M36 to M42, P51, X55, X56.
  - Round 159: M30, P49, P50, T26 to T29.
  - Round 158: A28, A39, M18, M20 to M28, M31, M32, P43 to P48, T23, T25, X18, X20, X45 to X48, X50 to X52, X54.
  - Rounds 153 to 157: A23, A25, A27, A30 to A38, F20, F27, F28, P41, P42, S37, S39 to S41, T9, T17 to T22, X44.
  - Rounds 144 to 152: A14, A17 to A21, A24, B2, F13, F17, F23 to F26, M14, M19, P32, P33, P37 to P39, S28, S29, S31 to S36, S38, T11, T12, T14, T16, W3, X5, X19, X24, X33, X34, X36 to X40, X43.
  - Earlier rounds: what the lists hold besides, such as the smithy's W1 to W8 and W10, the translation's X21 to X32, B10, S25, S26 and the campaign options (A12, P28).

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game. The map has its own file, `docs/FIELD-TESTS-MAP.md`, and so have a kingdom and a siege, `docs/FIELD-TESTS-KINGDOM.md`, and scenes and fights, `docs/FIELD-TESTS-SCENES.md`. What needs something special first is in `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. A town's first menu: Ctrl plus M to the map and back (M34). The same while you wait (M33), with the time keys and Space (M32).
2. The map: W, A, S and D (M44), G at a town's gate (M47), F1 (M20), an army's row (M22), M where you stand (M43), a party you follow (M27), and the notices (M28, M30, M31): on a place (M45), a trait (M46) and a new army (M48).
3. The kingdom screen: Support, and what the game answers (X57); Enter there and on the clan screen (X58); the list of armies (X18), a war's strategy (X51), and the election over a conquered town (X52).
4. The party screen with P on the map: Talk on a companion (P49), a captured lord's two buttons (P50), the question behind the second (T26), a troop's upgrade path (P51), and the other side (P43, P44).
5. When their notice comes: a child's education (M36, M37) and an offer of marriage (M38, M39). In an army, Slash and the army's panel (M40 to M42).
6. A siege: its menu and the time (X45), the camp and the engines (X46, X47), the encounter panel (X48), who comes into sight and Ctrl plus M (X53).
7. The encyclopedia's parts (P45), a barter's quality and typed gold (P46, P47). In a new campaign, F1 at each step of character creation (X42).
8. The keys, at the main menu: the game's own on the Controls tab (A32 to A38), then your own of the mod's (A27, A28, A30, A31).

## Next

1. The troop deployment mode, and with it the siege engines, once Q109 to Q112 are answered: `docs/DEPLOYMENT.md` and `docs/SIEGE-ENGINES.md`. Until then an assault that the player leads has ladders alone.
2. Puluc's waiting pawns, on the owner's word: B10 first says what the mod does there now. And the next log with a slow opening (Q75), or with the short music of round 158's note 7.
3. The tour's first full run, when the owner takes it up, with Q71 answered first.
4. The translation's next family, from the words still English in `docs/BACKLOG-LANGUAGES.md`; and how Prism speaks a sign alone, when the move to Prism is taken up.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
