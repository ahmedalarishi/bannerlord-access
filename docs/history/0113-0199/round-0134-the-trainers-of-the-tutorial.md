# Round 134: the campaign options in the game, and the trainers of the tutorial

Started 2026-12-11. State: in progress.

## The owner's notes

Given in the assistant's words, as always.

1. They played with round 133's build and asked for the logs to be read.
2. Where the logs show that all is in order, the work may be merged.
3. In the tutorial, with characters now sorted into friendly, neutral and hostile, they could not find the trainer for the exercise they wanted.

## Progress

- The logs were copied aside before anything else. The session ran round 133's build, made from cbb0e02. Its log has 3723 lines, no warning and no error.
- Nothing awaits a merge: round 133 went to `main` and was pushed in that round, and both other branches are already contained in `main`.
- `tools/log-privacy.ps1` found nothing private in either copied log.

### What the log shows

- Character creation's last stage (A12): the rows with kind and value, Left and Right with the moved preset named, toggles, the reason of a disabled row, Enter. Not shown: Period.
- The map's pause menu (P28): the screen, its 13 rows, the preset counts, the disabled rows with the game's reasons, Escape. Not shown: Right on a difficulty row, Space on a toggle, Period, the reset of the tutorial, opening it twice.
- A gap: switching Enable Birth and Aging off disabled Hero Battle Death Chance without a word. The row says it when reached.
- The order panel in two field battles and a hideout: the cards on Backspace (F2), the active marks (F3), the order line (F4), "Orders closed." (F5). The transfer screen opened and closed, with the amount and the rows (F6, in part).

### What the watch list found

- The order line twice for Move, Charge and Engage, never for the other orders. The cause, read from the game's code (v1.5.7): for those three the game's troop controller writes its own line inside the order, before the event the mod listens to. So the game's line is spoken first and the mod's interrupts it within 3 ms. Whether it is heard once or twice is not known. The narrator's comment said the repeat falls away; for these three it does not.
- "Commanding:" counted the player and named a formation that holds only the player. The cards leave both out, as the game's own cards do: they count a formation without the player, and list none that holds the player alone (read from the game's code, v1.5.7).
- Ctrl plus M took 223 ms as the beacon went off, with no garbage collection. By elimination it is the settings file, read and written on the game's drive at each switch. The session before, the same key took 23 ms.
- The rest as before: the sound device paused only at loading screens and stalls; the beacon's course reads stayed under 7 ms; the horse turns and the sweep as expected. Attack timing now has field battles and a thrown stone; a rider is still missing.
- "busy" after a trainer's name is the note for a person F cannot talk to (round 92), not an unworded activity.

### The trainers

- All five trainers carry the game's one name, Training Master. The lists sort them by the game's teams: the melee trainer is on the opposing team all the time, and the others move between the teams as their training goes. Nothing tied a trainer to its course, so a player could track the wrong one and leave an area, which takes the weapons away.
- Each trainer's spot lies inside its own area's volume boxes, by 1.1 to 2.6 meters: computed from the training field's scene file with the game's own test (v1.5.7).
- The manual says a trainer is hostile only while you spar. That is wrong for the melee trainer.

### Where it stands

- Next: the owner's word on how a trainer is told apart, on the two trainers of advanced melee, on naming a row a change disables or enables, and on "Commanding:". Then the tests, the code and the documents.
