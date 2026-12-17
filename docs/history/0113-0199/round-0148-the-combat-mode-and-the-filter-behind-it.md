# Round 148: the combat mode, and the filter behind it

Started and finished 2026-12-17. State: finished.

## The owner's word

Given in the assistant's words, as always. It is the answer to round 147's last question, which stage of the input system comes next.

- **The combat mode.** Keys that can be changed had been chosen first; the owner then changed that. What was chosen: first the filter that can keep a key from the game, then the mode itself. In a fight J, K, L, I and H are the fight's alone, and the game's "Can't access" lines are not said.

No session in the game came with it, so there was no new log.

### The answers of this round's dialog

Asked after the research, before anything was built.

- **One build, with the mode on from the start.** Before, the filter was to come alone first. It measures itself all the same. A row on the options screen puts the keys back.
- **It comes on by itself wherever the player fights**: where the game marks a fight, where it marks stealth, and on the training field.
- **A switch by hand holds until the next change**, a fight that begins or ends, or the scene's end. It can be pressed again at any time, for a look at the journal for instance.
- **P and B are taken as well**, only while the mode is on.

What held from before: `docs/INPUT-SYSTEM.md`, stages four and five, for the way and its safeguards; `docs/DECISIONS.md`, under "Keys", for the switch by itself and by Ctrl plus Tilde.

## What was built

In the order it was built, tests first.

- **The last two direct reads of the keyboard** go through the mod's own seam (6ee8c6b). Behind a filter they would have seen what the game sees.
- **Whose a press is** (52dc8c6). A press has one owner from the moment the key goes down until it is up. A claim on a key is over three frames after the last question, so a part of the mod that stops asking cannot leave a dead key. Escape, Shift, Ctrl, the mouse and the way to the options are never taken.
- **A key names its mode in the catalog** (900c9c2). A key table's question is the claim, so no other list says which keys are taken.
- **The filter** (dc6cdf0), in front of the one object that the game asks for every key. A keeper puts it in, watches that the game asks it, and says once when it does not. It measures itself.
- **The combat mode** (7e2eda2) and the marks it goes by; its keys and the scene's side of it (fb925fc); the row on the options screen, which also leaves out the filter (df0cdc7).
- **The check start** looks for the filter's line and prints what it costs, or that the settings leave it out.

### Chosen by the assistant, and easily undone

- A talk, a barter and a scene that is only watched leave the mode as it was. So a round begun out of the talk after a round brings no new word: it was said last as on. The deployment before a battle is no fight yet. An ambush that is discovered is a new fight, so a switch by hand ends there. Between a tournament's rounds the game keeps its mark, so there it goes on.
- After a fall the fight's keys say "You are down. The battle continues." while the mode is on, as the other keys of the body do. Ctrl plus Tilde still works then.
- In the game's photo mode the mode rests.
- The words: "Combat mode on.", "Combat mode off.", "Combat mode is switched off in the mod's options.", and "Combat mode is not available: the game hears the fight's keys as well.", which is said once a session where it would have come on.
- The row is called "Combat mode" and stands first on the Scenes tab.

## Two gaps, found by reading the game's code once more

Both were in code that was finished and tested. No offline test could find them, since they lie in what the game does.

1. **A fight that ended unseen** (3fb2591). The mode looked at the game's mark once a frame. At the end of an arena's round the game takes the mark away and begins the talk with the arena's master in one go. So a round begun out of that talk counted as the same fight, and a switch by hand held over both. The game tells every change, also two in one frame, and the mode now takes it from there.
2. **A fight without a mark** (28e9be0). The duel in an arena that a quest asks for, as with the suspect of the spy quest, is marked as a town is. The letters did not fight there. All 34 scenes that the game's code opens were then gone through: only the training field and the duels are fights without a mark.

A town entered in disguise has no mark either, and is no fight: its guards cannot be killed. The mode stays off there, and the manual says so.

## Measured

On the development machine, at the main menu, in two starts:

- One question to the keyboard took 0.026 and 0.025 microseconds with the filter, 0.019 and 0.027 without it. The difference is no larger than the scatter of the measure.
- The game asked 33 and 32 questions in a frame, 75 at most, over about 4000 frames each time.

How many questions a scene asks is in the owner's next log.

## How it was verified

On the development machine:

- Each rule was seen failing first, by its own tests.
- 66 breaks on purpose in a scratch clone. 65 were caught by a test, and one did not compile: two marks with one number.
- Each commit was built and tested by itself. The whole suite: 5337 tests pass.
- The commits were compared with each other. One repeat was real, the same broken keyboard in two classes of tests, and it is one fake now. The privacy scan found nothing open.
- Two check starts with the finished code. With the mode on, the filter stood in its place from loading on. With the mode off in the settings, the filter was left out, and the log said so. Neither had a warning. The settings file was put back as it was.

By the owner: nothing yet.

## What is open

- The whole of it in the game: F16 to F20, and X38 for the places that need something first. The parts that hang on the running game have no offline test: the mark, photo mode, a fall.
- Whether anything else answers to Ctrl plus Tilde (F17). The game's console is said to be on Alt plus Tilde, by what players write on the web.
- C, N and U are not among the seven: in a fight they still draw the game's "Can't access" line.
- The mode's sentences are English in every language. The backlog lists them.

Lasting facts now stand in `docs/KEYS.md` (what the game marks), `docs/INPUT-SYSTEM.md` (stages four and five), `docs/DECISIONS.md` and the manual, under "The combat mode".
