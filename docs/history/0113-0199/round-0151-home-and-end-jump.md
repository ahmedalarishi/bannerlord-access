# Round 151: Home and End jump

Started 2026-12-18, finished 2026-12-18. State: finished.

## The owner's notes

The owner answered Q79, asked at the end of round 150: the mod is to make Home and End jump to the start and the end of a text field at any frame rate, with Shift selecting up to there, as the proposal said. The game's own code moves them one letter first, and jumps only right after an arrow or at more than about 66 frames a second.

## What was done

- Home and End are the mod's in a text field (0e58cb9). Home puts the cursor at the start and End past the last letter, at once, and Shift with them, the left or the right one, selects from the cursor to there. The letter where the cursor lands is said, or "blank", or what came into the selection or went out of it. The ruling stands in the decisions, and Q79 left the open questions.
- The console check presses the mod's Home in the console's field and reads it back (adbd2fc), and the check start wants the cursor at 0.
- A21 follows the new keys, step by step as the code has them.

## Why it was built this way

- The game's field heeds only the left Shift, read from its code, v1.5.7. While the game still saw Home, it would undo a few frames later a selection made with the right Shift. So the filter keeps Home and End from the game while a field has the keyboard, and the mod makes the whole jump. With the filter switched off, which the option for the combat mode does, the jump still overrides the game's own move; only the right Shift's selection is then not sure.
- No new mode was needed. The field's keys are asked for only while a field has the keyboard, and the question is the claim, as for the combat mode's own switch. So their chords are taken in the mode that is always on.
- The widget's own move is nothing but public calls on its text: the cursor set, and without Shift the selection dropped. The jump makes the same calls, and the compiler holds them to the game. A test of the widget's protected move by its name was written first, for a way by reflection, and left with that way.
- A plain chord's claim holds whatever is held with it, so the claim on Home keeps Shift plus Home from the game as well. The Shift chords still name their mode, as a true declaration; breaking that changes nothing, so it was not one of the breaks.

## How it was verified

- Each new rule was seen failing first: five tests of the keys, the root and the search box, then the console check's two.
- Six breaks on purpose in a scratch clone, all caught. The adapter cannot run offline; the console check runs it in the game.
- 5888 tests pass.
- Each commit was built and tested by itself. The first try found the status naming this record before the record was in the repository: it had been opened in the working folder only. The status went into the record's commit, as in round 149.
- Verified on the development machine: three check starts with the build of adbd2fc reached the main menu without a warning. In the console's check the mod's Home put the cursor of the game's own field at the start, 0 of 17, and the commands after it were answered.
- Not heard in the game yet: A21.

## Beside the note

- The backlog still named a text dialog's cursor keys as silent, which round 150 had finished; that line left it. In its place stand the game's field heeding only the left Shift and the left Ctrl, and an option for the jump, as a candidate.

## What stays open

- Round 152 is the input system's stage two, keys you can change, put into the plan dialog first with its two questions.
