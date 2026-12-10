# Round 133: the wiring's check, and the campaign options screen

Started 2026-12-10. State: done.

## The owner's notes

Given in the assistant's words, as always.

1. They went through every point of the branch's check from round 132 in the game.
2. On the way they opened the campaign options screen from the pause menu. The mod reads its rows, but nothing on it can be changed; they mentioned it because the log would show it anyway.

## What the log showed

- The logs were copied aside before anything else. The session ran the branch's build, made from e199322. Its log has no warning and no error, and its last line counts its lines.
- Every point of the check is in it: the options screen and the quiz at the main menu; on the map the four status keys and the encyclopedia from the party screen; in a town the sound check, the brackets, Equals, the beacon's key, the sweep and F on a door; on a horse "Horse on course."; a practice fight in the arena. No battle was fought, so the order panel waits on its own field tests.
- On the campaign options the rows said their names alone, and Space did nothing. The screen's registration read ValueAsString, which the game fills for a slider only, and it changed nothing.
- Two field tests leave the list, shown by the log. S15: a door chosen from the list and taken with F; the game used the passage, and the next scene loaded. H5: in first person, the line after the horse's turn shows the view 146 degrees off the path, the first number that is not zero, and the view was put on the path.
- The watch list. No warning or error. Nothing private in either log, by `tools/log-privacy.ps1`. No sweep in words alone, none dropped. The sound output opened in 913 ms. No beacon line after a bracket press without tracking, and no way that ends in "none": a scan found neither, and found both when they were planted.
- The beacon's reads: on the routes across the town a minute averaged 3.4 to 4.4 ms a read, as the sound plan expects there. One minute of 5 reads averaged 11.94 ms while the pause menu and the quests opened and the scene was left. The longest was 16.33 ms, under the line of 18.
- A file the branch had deleted, the gate of the portrait lock sentry, had come back into the working folder during the owner's session, with its old date. It matched the deleted version byte for byte and would have broken the build. It was moved into the scratch folder; git still has it. Of all the files the branch deleted, only this one came back.

## What was decided, and why

- The merge: on the owner's word that every point of the check was tested, the branch was merged into `main` by a fast forward and pushed.
- After a change on the campaign options, the other options it moved are said after the new value: one is named with its new value, more are counted. The screen shows the new values without a word, so this is an addition. The owner chose it in the question dialog, as proposed.
- The last stage of character creation reads and changes the same options, with the same keys. Enter and Escape stay the game's there. The owner chose it in the question dialog, as proposed.
- Space does not read the row again afterwards. A toggle says its new value by itself, and a button opens the game's question, which speaks for itself; a reading of the row could talk over it.
- The new field tests take ids never used before, P28 and A12. A11 and P27 stood for other tests in earlier rounds.

## What was done

- The campaign start screen read its toggles, sliders and selectors by code of its own. That code is now one class, shared with the campaign options, and the start screen says what it said before.
- The campaign options read each row with its kind and value, as in "Difficulty Presets, selector, Bannerlord, 3 of 4". Left and Right change a row through its own setters, as the game's widgets do. A closed row says the game's reason and stays as it is.
- Space switches a toggle or presses a button; on a selector or a slider it says that Left and Right change it. Period reads the row's description with the game's reason or warning.
- The same on character creation's last stage, where Enter goes on and Escape goes back, as the game has them.
- The manual, two field tests, the decisions and the keys. The status, written anew.

## How it was verified

All of it verified on the development machine.

- Read from the game's code, v1.5.7: the rows and their order, the preset and how it moves the difficulty rows, how a row's reason and hint are made, the prefab, the keys of both screens, and the pause menu's entry, "Campaign Options".
- The nine tests of the campaign options failed before the code was written. Three rules were put under test after it: a reason on lines of its own, a walk that starts over where the cursor lands, and a row without a description. All three tests failed when their code was broken.
- 4147 tests pass, 11 more than before the round.
- Each new rule was broken on purpose in a scratch clone: 26 breaks, all caught.
- The build, made from cbb0e02, passed a check start: the main menu was reached, the game closed by itself when asked, and the log had 33 lines, with no warning or error and nothing private.
- Each of the round's commits built and passed by itself before the push. The privacy scan found nothing open.

## Left open

- Not verified in the game: the campaign options, from the map (P28) and at character creation (A12).
- The game closes no choice of a campaign option in v1.5.7. Were one closed, the walk would stop on it as on the campaign start screen; a test holds that with a made-up closed choice.

## What awaits the owner

- P28: on the map, Escape, then Campaign Options. Each row with its kind and value; Right on a difficulty row, then on Difficulty Presets; Space on a toggle; Ironman Mode closed, with its reason; Period on a row; Space on Reset Tutorial, then No; close, and open again.
- A12: in a new campaign, the last stage of character creation. The same rows, with Ironman Mode open there; Enter and Escape as before.

## The commits

`git log --grep="^Round 133:"` lists them, newest first: 8 in all, this record the last. The merge of round 132's branch made no commit of its own.
