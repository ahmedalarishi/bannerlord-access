# Round 134: the campaign options in the game, and the trainers of the tutorial

Started 2026-12-11. State: done.

## The owner's notes

Given in the assistant's words, as always.

1. They played with round 133's build and asked for the logs to be read.
2. Where the logs show that all is in order, the work may be merged.
3. In the tutorial, with characters now sorted into friendly, neutral and hostile, they could not find the trainer for the exercise they wanted.

## What the log showed

- The logs were copied aside before anything else. The session ran round 133's build, made from cbb0e02: 3723 lines, no warning and no error. `tools/log-privacy.ps1` found nothing private in either copied log.
- Character creation's last stage (A12): the rows with kind and value, Left and Right with the moved preset named, toggles, the reason of a disabled row, Enter. Not shown: Period, and Escape back.
- The map's pause menu (P28): the screen, its 13 rows, the preset counts, the disabled rows with the game's reasons, Escape. Not shown: Right on a difficulty row, Space on a toggle, Period, the reset of the tutorial, opening it twice.
- A gap: switching Enable Birth and Aging off disabled Hero Battle Death Chance without a word. The row says it when reached.
- The order panel in two field battles and a hideout: the cards on Backspace, the active marks, the order line, "Orders closed.", and the transfer screen opened and closed with its amount and rows. F3 and F4 left the field tests; of F2, F5 and F6 what was not shown stays. F1, a mounted or fleeing enemy, was not in the log.

## What the watch list found

- The order line twice for Move, Charge and Engage, never for the other orders. The cause, read from the game's code (v1.5.7): for those three the game's troop controller writes its own line inside the order, before the event the mod listens to. So the game's line is spoken first, and the mod's interrupts it within 3 ms. The narrator's comment said the repeat falls away; for these three it does not.
- "Commanding:" counted the player and named a formation that holds only the player, as in "Cavalry 12" beside the card's "3: Cavalry 11". The game's cards leave both out (read from its code, v1.5.7).
- Ctrl plus M took 223 ms as the beacon went off, with no garbage collection and under 1 ms of log and speech. By elimination it is the settings file, read and written on the game's drive at each switch. The session before, the same key took 23 ms.
- The rest as before: the sound device paused only at loading screens and stalls; the beacon's course reads stayed under 7 ms; the horse turns and the sweep as expected. Attack timing now has field battles, a hideout and a thrown stone; a rider is still missing.
- 164 lines of "No descriptor for", 27 kinds, all layers of the game that hold no rows. The watch list's note of them was out of date and now names them.
- "busy" after a trainer's name is the note for a person F cannot talk to (round 92), not an unworded activity.

## The trainers

- All five trainers carry the game's one name, Training Master. The lists sort them by the game's teams: the melee trainer is on the opposing team all the time, the ranged and the mounted trainer on the player's side, and the two of advanced melee move between the teams as their training goes; during each bout both are on the opposing team. Nothing tied a trainer to its course, so a player could track the wrong one and leave an area, which takes the weapons away.
- Each trainer's spot lies inside its own area's volume boxes, by 1.1 to 2.6 meters: computed from the training field's scene file with the game's own test (v1.5.7). That made the area's name a possible way to tell them apart.
- The game's objectives call the two of advanced melee the rookie trainer, the easy one, fought first, and the veteran trainer, the normal one, fought second.
- The manual said a trainer is hostile only while you spar. That was wrong for the melee trainer.

## What was decided, and why

- Nothing was merged: round 133 went to `main` and was pushed in its own round, and both other branches are already contained in `main`.
- Four questions went to the owner in the question dialog, together, before the building.
- The trainers: a word of the mod's own for each, by the game's character id. The owner chose it over the proposal, which was the game's name of the area a person stands in. The ranged trainer reads "Ranged trainer", where the dialog's example said "Archery trainer": the word echoes the game's name of its area, Ranged Training.
- The two of advanced melee read "Rookie trainer" and "Veteran trainer", the game's words. The owner chose it as proposed.
- A campaign option that a change disables or enables is not named after the change. The owner chose it over the proposal.
- "Commanding:" counts as the cards do. The owner chose it as proposed. The game's rule has a second case: while the game steers the player's body, the player's own formation keeps its card. The shared rule has that case too.
- The doubled order line waits for the ear first (F12); what to do if it is heard twice is in the backlog. The settings write is in the backlog with its remedy, for when such a line comes again.

## What was done

- A table of the mod's words for people the game names alike, by character id, and the rule that names a person by it. The list of people uses it, so "Reached", M and tracking say the same word.
- The order panel's words hold the game's rule for a card and its number. The cards and "Commanding:" both use it.
- The narrator's comment says what the log showed.
- The manual, the decisions, the backlog and the field tests. The status, written anew.

## How it was verified

All of it verified on the development machine.

- Read from the game's code, v1.5.7: the trainers' ids, teams and objectives; the cards' rule and count; the path of an order's line. Read from the training field's scene file: each trainer's spot inside its own area.
- The 21 new test cases were run against the old behavior first: 11 failed, and the other 10 hold what stays as it was.
- 4168 tests pass, 21 more than before the round.
- Each new rule was broken on purpose in a scratch clone: 9 breaks, all caught.
- The build, made from 5d4f70c, passed a check start: the main menu was reached, the game closed by itself when asked, and the log had 33 lines, with no warning or error and nothing private. Its second line names the commit.
- Each of the round's commits built and passed by itself before the push. The privacy scan found nothing open.

## Left open

- Not verified in the game: the trainers' words (S25), "Commanding:" (F11), and whether the line of Charge is heard twice (F12).
- The case of the player's own card while the game steers the player's body is under test, and has not been seen in the game.
- The trainers' words are English only, until their family of the translation.

## What awaits the owner

- S25: in the tutorial's training field, the Friendly and the Hostile lists.
- F11: in a battle, standing in a formation, its digit and "Commanding:".
- F12: Charge, then Follow Me, by ear.
- The rest of A12 and P28, and F1, F2, F5, F6.

## The commits

`git log --grep="^Round 134:"` lists them, newest first: 8 in all, this record the last.
