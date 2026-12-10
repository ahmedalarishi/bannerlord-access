# Round 130: the trial's build in the game

Started 2026-12-10. State: open.

## The owner's notes

Given in the assistant's words, as always. They played one session with the build of the translation's trial, acc7029.

1. In the smithy they changed which smith works, and everything there worked.
2. In a trade, Period on a piece of equipment also gave its quality.
3. The campaign start screen that Sandbox opens: everything they tried seemed to work.
4. At the arena, Tab now speaks, and Ctrl plus O reads the practice fight's counts.
5. With the game set to German the mod spoke German in general. One English word was left, "selector".
6. On the map they went to the farthest view with Page Up and Page Down.
7. Shift plus G on water said that the party cannot go there.
8. They take it that some field tests are closed now, and ask that the log be held against the list for any others.

## Progress

- The two logs are copied aside and read whole. The newer one is one session with the build acc7029: no warning, no error, no log line over 1 ms on the game's thread. `tools/log-privacy.ps1` finds no folder of the user's own and no sound device in it.
- Shown by the log, with the owner's word where the note gives it: A11, M6, M7, T6, T7, W9, W11, F14, F15, P12, and the watch item of round 129 on a comma after a full stop. A4 is shown but for Period on a group's name and Escape from the advanced options; W3 but for a held key; W4 but for Period on the Blade row; X21 but for the three words the options screen does not have.
- Found, read from the game's code, v1.5.7: the trade's filter row names Armors and "Shields and ranged" the wrong way round. The game numbers its filters in the order of its buttons, and the mod's list had those two swapped.
- Found, read from the game's code: in a trade, the row of an item leaves the list at once when its last one is taken or given. The mod finds a trade row by its place, so the next key then acts on the row that took its place. The moment in the log where Left said "You have none to give back." fits that only in part, and is not settled.
- A privacy finding, told to the owner first: the log holds the name of the computer's graphics card, spoken from the options screen.
- Looked into, no fault: the dialog read twice and "You are down" said twice are each the answer to a key.
- Waiting for the owner's answers, then the building.
