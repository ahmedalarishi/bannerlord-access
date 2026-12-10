# Round 133: the wiring's check, and the campaign options screen

Started 2026-12-10. State: in progress.

## The owner's notes

Given in the assistant's words, as always.

1. They went through every point of the branch's check from round 132 in the game.
2. On the way they opened the campaign options screen from the pause menu. The mod reads its rows, but nothing on it can be changed; they mentioned it because the log would show it anyway.

## Progress

- The logs were copied aside before anything else. The session ran the branch's build, made from e199322, and its log has no warning and no error.
- The log shows the check's points: the options screen and the quiz at the main menu; on the map the four status keys and the encyclopedia from the party screen; in a town the sound check, the brackets, Equals, the beacon's key, the sweep and F on a door; on a horse "Horse on course."; a practice fight in the arena. No battle was fought, so the order panel waits on its own field tests.
- A file that the branch had deleted, the gate of the portrait lock sentry, had come back into the working folder during the owner's session, with its old date. It matched the deleted version byte for byte and would have broken the build. It was moved into the scratch folder; git still has it.
- The campaign options screen was researched in the game's code, v1.5.7. The owner answered both questions with the proposals: a change names the one other row it moved, with its new value, and counts several; and character creation's last stage gets the same rows and keys.
- The branch of round 132 was merged into `main` by a fast forward and pushed, on the owner's word that every point of the check was tested.
