# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 158 is finished: the owner's ten notes on the kingdom's lists, the map and the siege. Its record is `docs/history/0113-0199/round-0158-the-kingdoms-lists-the-notices-and-the-siege.md`. Round 155, the answers of rounds 153 and 154, is finished with it.
- New for the player in round 158, not heard in the game yet:
  - The kingdom screen's five lists are one selector each. The election popup opens with its title and your influence, and has a ruler's own keys.
  - The party screen's other side goes by the name the screen gives it, "Garrison of Poros" or "Dismiss". The encyclopedia's parts have the page's own titles.
  - A barter names an item with its quality, and its gold can be typed after Enter. What lies about in a scene has its quality too.
  - On the map a row of the brackets says whose side a place is on, its kingdom, a village's product, and a party's troops. Period and Ctrl plus Period tell more about the place or party chosen last.
  - An enemy who comes into sight is said by itself, on the map and in every menu that waits; the other types of parties have rows on the options screen, off at first. A party you follow is said once when it is out of sight.
  - The map's notices are said as they come, and Slash opens their list. While a story notice is up, the keys behind it rest and say so.
  - In a menu that waits, Space on an option only chooses, 1, 2 and 3 are answered, and Shift plus Tab turns to the map's keys and back. A siege says when its camp and its engines are ready.
  - Enter on the settlement panel and the encounter panel no longer opens the event log.
  - The picture of influence in the game's texts is said: "This action costs 500 Denars and 100 Influence."
- New from round 155: Ctrl plus O is the mod's alone in a scene; Escape calls a barter off there too; a menu that changes says only the keys that changed; a warehouse row says why it cannot move; a skill, a perk or an attribute that Space cannot raise says why in short; a held arrow in a trade says all it moved.
- Still not heard, from rounds 150 to 157: the game's own keys on the Controls tab and the question before a Shift or a Ctrl; your own keys in keys.txt; the combat mode's off switch in settings.txt; a sign typed alone; the arrows, Home and End in a text box; the kingdom's proposals; F1 and F4 in character creation.
- Verified on the development machine, in check starts on the build of b7b490f: the three passed, with the main menu, no warning, and the game closed by itself each time. The options check read the Controls tab in the game: 50 keys of the mod's and 91 of the game's.
- In the game's folder that the owner tests with: the build of `main` made from b7b490f, with rounds 153 to 158. The settings file there has the attack timing log switched on, since round 103, until the timing work is done.
- The sound output opened slowly a thirteenth time, in round 158's log: 8524 ms, 5056 of them loading the library and 3065 deleting its old log. The cause is not known. Opening at the main menu is built and switched off, by the owner's word, until it is understood.
- Every Puluc pawn waits beside the track and enters after a roll, and Space may have no way to bring one on. B10 asks it at the board; a fix waits for the owner's word.
- The translation: six families are on `main`, in all 12 languages; `docs/TRANSLATION-FAMILIES.md` tells them. A native speaker reads their words before a release carries them.
- The sound plan, `docs/SOUND-ENGINE.md`: after pulses come what is in the way (step 4), once more walks have stopped, and warnings in a fight (step 5). Q17 is asked before step 5 is built.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- 7210 tests pass.
- Not verified in the game yet, by the last round that touched them:
  - Round 158: A28, A39, M18, M20 to M33, P43 to P48, T23 to T25, X18, X20, X45 to X54.
  - Rounds 153 to 157: A23, A25, A27, A30 to A38, F20, F27, F28, P41, P42, S37, S39 to S41, T9, T17 to T22, X44.
  - Rounds 144 to 152: A14, A17 to A21, A24, B2, F13, F17, F23 to F26, M14, M15, M19, P32, P33, P37 to P39, S28, S29, S31 to S36, S38, T11, T12, T14, T16, W3, X5, X19, X24, X33, X34, X36 to X40, X42, X43.
  - Earlier rounds: what the lists hold besides, such as the smithy's W1 to W8 and W10, the translation's X21 to X32, B10, S25, S26 and the campaign options (A12, P28).

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game. The map has its own file, `docs/FIELD-TESTS-MAP.md`, and so have a kingdom and a siege, `docs/FIELD-TESTS-KINGDOM.md`, and scenes and fights, `docs/FIELD-TESTS-SCENES.md`. What needs something special first is in `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. The map: F1 and the time keys (M20), the brackets, Period and Ctrl plus Period (M21 to M24), an enemy in sight (M25), a party you follow (M27), the notices (M28 to M31).
2. The election over a conquered town, as its kingdom's ruler (X52), the five tabs' selectors (X49 to X51), and influence said as a word (X54).
3. A menu that waits: the time keys and Space (M32), Shift plus Tab (M33), Enter and Tab on the panel beside it (T23, T25).
4. A siege: its menu and the time (X45), the camp and the engines (X46, X47), the encounter panel (X48), who comes into sight and Shift plus Tab (X53).
5. The party screen's other side (P43, P44), the encyclopedia's parts (P45), a barter's quality and typed gold (P46, P47).
6. Round 155: Ctrl plus O and Escape in a scene (S40, S41), a keep's menu (T22), a warehouse row (T21), a held arrow in a trade (T9), a skill and a perk (P41, P42).
7. The keys, at the main menu: the game's own on the Controls tab (A32 to A38), then your own of the mod's (A27, A28, A30, A31).
8. A battle you deploy for: Ready, and the orders heard whole (F27); the cursor after Auto-Deploy (F26).

## Next

1. A story notice with buttons, such as the question before a lord is executed: the mod can only close it, so nothing comes of it (the backlog). Then the troop deployment mode, and with it the siege engines: `docs/SIEGE-ENGINES.md`. Until then a player who commands a siege has none.
2. How Prism speaks a sign alone, when the move to Prism is taken up: the backlog.
3. The next log with a slow opening (Q75), and the notices it names after a load (note 7 of round 158).
4. Puluc's waiting pawns, on the owner's word. B10 first says what the mod does there now.
5. The tour's first full run, when the owner takes it up, with Q71 answered first.
6. The translation's next family, from the words still English that the backlog keeps.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
