# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 166 is open, and nothing is built until the owner has tested: `docs/history/0113-0199/round-0166-what-a-slaughter-tells.md`. Round 165 is finished.
- New from round 165, not heard yet:
  - Space on a person beside a menu opens their popup, on "Visit": Space twice is the way to them. Who is at war with you is "hostile".
  - The party screen begins your side with "Upgrade Troops" and "Recruit Prisoners", each with a list of those who are ready.
  - U twice slaughters an animal in the inventory. In a barter Ctrl plus Space offers a whole group.
  - On the kingdom screen and in an election each name has a row under its title.
- New from round 164, not heard: Period, which reads what the mouse shows on a menu's option, a portrait, a shop, a village, a volunteer and the kingdom screen; when they would accept a barter, and "Auto Offer"; what F1 says on the party screen; a troop's tier, a clan's feuds and a person's rank in the encyclopedia; the keys of a keyboard that is not a US one.
- New from round 163, not heard: "Siege engines" at the end of the menu of a siege that you command, and its list; Enter, which presses the row on the kingdom's, the clan's, the quests and the town management screen.
- New from round 162, not heard: Ctrl plus M between a menu and the map; Shift plus Tab, which leaves the menu; the ground, said as W, A, S and D are let go; a notice on a place or a trait; the game's answer to a press, said first and whole.
- From rounds 158 to 161, not heard: an offer of marriage, a child's education, an heir, the end of a campaign; Slash in an army; a story notice that asks; a hero's buttons and a troop's upgrade path; the election over a conquered town; a barter's quality and typed gold; Space, 1, 2 and 3 in a menu that waits.
- From rounds 150 to 157, not heard: Ctrl plus O and Escape in a scene; the game's own keys on the Controls tab, and yours in keys.txt; the combat mode's off switch in settings.txt; a sign typed alone; the arrows, Home and End in a text box; the kingdom's proposals; F1 and F4 in character creation.
- In the game's folder that the owner tests with: the build of `main` made from b7f1e1ee, with rounds 153 to 165. Verified on the development machine: its three check starts passed, with no warning. Its settings file has the attack timing log switched on until the timing work is done.
- The sound output opened slowly a thirteenth time in round 158's log, in 8.5 seconds. The cause is not known. Opening at the main menu is built and switched off, by the owner's word, until it is understood.
- Every Puluc pawn waits beside the track and enters after a roll, and Space may have no way to bring one on. B10 asks it at the board; a fix waits for the owner's word.
- The translation: six families are on `main`, in all 12 languages; `docs/TRANSLATION-FAMILIES.md` tells them. A native speaker reads their words before a release carries them.
- The sound plan, `docs/SOUND-ENGINE.md`: after pulses come what is in the way (step 4), once more walks have stopped, and warnings in a fight (step 5). Q17 is asked before step 5 is built.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- 8331 tests pass.
- Not verified in the game yet, by the last round that touched them:
  - Round 165: P57, P67 to P76, T37, T38, X18, X20, X52, X67, X70, X74, X80 to X84.
  - Round 164: A40 to A43, F29, M52 to M54, P49, P52 to P56, P58 to P66, T30 to T36, X5, X66, X68, X69, X71 to X73, X75 to X79.
  - Round 163: M49 to M51, X47, X59 to X65. Round 162: B11, M33 to M35, M44 to M48, X53, X57, X58. Round 161: M43, T24, X42.
  - Round 160: M36 to M42, P51, X55, X56. Round 159: M30, P50, T26 to T29. Round 158: A28, A39, M18, M20 to M28, M31, M32, P43 to P48, T23, T25, X45, X46, X48, X50, X51, X54.
  - Rounds 153 to 157: A23, A25, A27, A30 to A38, F20, F27, F28, P41, P42, S37, S39 to S41, T9, T17 to T22, X44.
  - Rounds 144 to 152: A14, A17 to A21, A24, B2, F13, F17, F23 to F26, M14, M19, P32, P33, P37 to P39, S28, S29, S31 to S36, S38, T11, T12, T14, T16, W3, X19, X24, X33, X34, X36 to X40, X43.
  - Earlier rounds: what the lists hold besides, such as the smithy's W1 to W8 and W10, the translation's X21 to X32, B10, S25, S26 and the campaign options (A12, P28).

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game. Its first lines name its six other files. First in line:

1. A town's first menu: Space on a person beside it (T37), Period on an option (M52) and on a person or a party (T30), the keep and back (M51), Ctrl plus M to the map and back (M34). The same while you wait (M32, M33).
2. The party screen with P on the map: the two rows in front of your troops and their lists (P73 to P76), Talk on a companion (P49), F1 (P53), Period on a companion (P54), a captured lord's buttons (P50, T26), the other side (P43, P44).
3. The inventory: U on an animal (P68 to P71) and on grain (P72). A barter: whether they would accept (P57), a whole group (P67), "Auto Offer" (P58), quality and typed gold (P46, P47).
4. The kingdom screen: a row for each name (X80 to X82), Period (X66, X68), Enter (X58), Support (X57), a war's strategy (X51, X69), the election over a conquered town (X52, X70).
5. A siege that you command: the list of engines (X59 to X63), the camp (X46, X47, X61), the menu and the time (X45), the encounter panel (X48, X72), who comes into sight (X53), the assault (X65). In another lord's siege the same list (X64).
6. The map: W, A, S and D (M44), G at a town's gate (M47), F1 (M20), an army's row (M22), M where you stand (M43), a party you follow (M27), and the notices (M28, M30, M31, M45, M46, M48).
7. When their notice comes: a child's education (M36, M37) and an offer of marriage (M38, M39). In an army, Slash and the army's panel (M40 to M42, M50, X71).
8. The encyclopedia (P45, P63 to P65). Recruiting (T34, T35). In a new campaign, character creation (X42, X76 to X79). At the main menu, the keys (A27, A28, A30 to A38, A40, A41).

## Next

1. What the owner's notes bring. No bigger task begins before them.
2. The troop deployment mode, `docs/DEPLOYMENT.md`, once the owner's design is there. The engines' places as an assault begins need no answer.
3. Puluc's waiting pawns (B10). And the next log with a slow opening (Q75), or with the short music of round 158's note 7.
4. The tour's first full run, when the owner takes it up, with Q71 answered first.
5. The translation's next family, from the words still English in `docs/BACKLOG-LANGUAGES.md`; and how Prism speaks a sign alone, when the move to Prism is taken up.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
