# Round 150: text fields and a new character

Started 2026-12-18, finished 2026-12-18. State: finished.

## The owner's notes

1. In character creation F4 said Social 2, while the screen showed 6. F4 does not follow the choices.
2. Where character creation asks for a name, the owner wants a text field to type into, opened perhaps by activating the name, and the same for the encyclopedia.
3. Alt plus Tilde opens the console. Up and Down, PageUp and PageDown, and Tab for completion work in it.
   - 3.2.1. Commands of the campaign group did nothing. The owner asks whether an amount must follow, and where the fault lies, by the log.
   - 3.3. Left and Right in such a text field should say the letters they pass.
4. At the start of the tutorial's battle the mod read the deployment screen's long hint about formations and heroes, where there are none.
5. Inside an article the encyclopedia no longer begins with its name.
6. The training field's announcements are somewhat better.

Beside the notes: look through the log for oddities, hold it against the field tests, give independent tasks to subagents of the strongest model at its highest effort, and say when the input plan's next stage would come.

## The owner's answers

- The name box: Space on the name opens the game's own text box, with the name in it; the dice button becomes a row. The same for the clan's name.
- The encyclopedia's search keeps the game's box and gets a text box's keys: Left and Right read letters, Down goes to the results, Enter opens one, Right no longer does. The owner also meant the search to be reachable as an element at the top of the screen, as the game's search bar is.
- A text box says what NVDA says in Windows: the letter under the cursor, the word with Ctrl, Home and End, and what Shift selects.
- In character creation F4 and F1 read the panel the screen shows; F2 and F3 rest there. The owner doubted that the game keeps the hero at 2 until the end and asked for a second check: read again from the game's code, v1.5.7, it does. The game sets every attribute to 2 as creation begins and adds the choices only after the last step; the panel adds them up as they are made, which is what the screen showed.
- Enter on the deployment screen is the mod's alone.
- No guard for a box that opens under a run of keys: in the log the family name's box was on the screen 62 ms after the Space that ended the talk, before the two Spaces that typed into it. Where the box is up, the game's way holds, by the owner's word.
- The input plan's next stage, keys you can change, is the next round.

## How the round was done

- The owner's two logs were copied aside before anything started the game.
- Six subagents of Opus 5.5 at its highest effort, as the owner asked, read the game's code and the log. Their main claims were checked against the game's code of v1.5.7 and against the log.
- The round was cut in two steps: first the faults the log showed, which needed no word of the owner's, pushed at its checkpoint (a6ff6f5); then what the owner's answers decided.

## What became of each note

1. F1 and F4 read the panel of the choices in character creation, which adds them up as they are made; F2 and F3 rest there. bae81d1. The game itself keeps the hero at 2 until creation ends, read again from its code: what the screen showed was that panel. X42.
2. A name in character creation is a row: Space opens the game's own dialog with the name in it, Enter keeps the new one, Escape the old. The dice is the row "Randomize", and the clan's name works the same way. 06fc655, X43. The encyclopedia's search keeps the game's box and is also a row at the top of every page. d37e2a3, P40.
3. The console is confirmed: its key, Up and Down, PageUp and PageDown and Tab by the owner's word; the commands' answers and Escape by the log. A19 keeps only its question.
   - 3.2.1. A typed backslash, which the mod echoed as a bare sign that NVDA keeps quiet, makes a command unknown, and so does an amount joined to the name. A command typed right is refused while the campaign's cheat mode is off. The game's form is the command, a space and the amount. Every sign is said by its name since step one. af04ed8.
   - 3.3. In a text box the arrows say where the cursor went, as NVDA does. 12173d5, A21.
4. The deployment screen speaks only once the game shows it, by the game's own flag; in the tutorial's battles the game never does. 59551a6, F24. Enter on that screen is the mod's alone now, so the Enter that begins a battle no longer opens the event log. 55ff229, F8.
5. The encyclopedia's pages inside it, without "Encyclopedia", are confirmed. P38 keeps the opening from another screen.
6. The training field is somewhat better, by the owner's word. X40 stays, and asks what still sounds wrong.

## What the log showed

The log is of the build df76e4f, the last of round 149. It has two warnings: the slow opening of the sound output, and one from the watch on the engine's console, mended in a9e2939. Each fault it showed was mended in step one, one commit for each:

- the deployment screen speaks only once the game shows it (59551a6);
- "Loading." is not said again after a key: it came again 15 times, 13 of them 4.9 to 9.4 seconds after the load began (a790c4d);
- the formation line waits behind the order panel's list, which it cut off 1 to 6 ms after it began, four times (c3ed5fd);
- one troop is "1 troop" (37ccd70), and the game's three dots stay where a hint follows (43ed499);
- a search result says its kind in the pages' words, "hero" and "troop" (ddd47cd), and Escape in the search leads back to the page where the game shows results, as the game's own Escape does (35d5077);
- every typed sign is said by its name, so a backslash is heard (af04ed8);
- the console's watch leaves the engine's window alone without a press of its key, and names in the log the keys something else took (a9e2939);
- a part with no letter or digit does not pass for a screen's text, so the encounter's menu after a talk waits for its words (7bd6c42);
- a menu's hint names only the panel that is there and the option Tab chooses, read from the game's code (fea3061);
- a banner that names the person in its text leaves the portrait's name out (8214e95);
- the review stage says that Enter continues, to the campaign options (59fa165);
- "Hands empty." waits while an object of the scene is used (8e0d898).

Found in the same log while step two was built: the game's tip about its search bar came five times. The story's tutorial for the search waits for the game's own click on the box, which the mod's search never made. The mod's search now tells the game, as the click does. d37e2a3.

## Step two, what the owner's answers decided

- F1 and F4 read the panel of the choices in character creation (bae81d1).
- Enter is the mod's alone on the deployment screen, by a second mode beside the combat mode that the screen in front switches (55ff229).
- A name in character creation is a row that opens the game's dialog (06fc655).
- In a text field the arrows say where the cursor went (12173d5). The mod reads the field that has the keyboard and compares it with the frame before; a key that moved nothing says where the cursor stands, after two frames for the game. The field's keys are a place of their own in the catalog, and the rows behind give way to them. The check start's console check reads the console's field.
- The encyclopedia's search is a row at the top of every page; Right opens no result; without a match the arrows say what was typed, without the hint (d37e2a3).
- A test for the keys that select over a whole selection, which a break on purpose found missing (7cca4b9).

## Read from the game's code, v1.5.7

- Character creation sets every attribute to 2 as it begins and adds the choices only after its last step. The panel beside the choices adds them up as they are made.
- The game's text field moves its cursor itself, with the left Ctrl and the left Shift only. Home and End move one letter first, and jump only within half a second of an arrow, or, even in a tap, at more than about 66 frames a second. `docs/KEYS.md` has it; Q79 asks whether the mod should make them jump.
- The search box's click calls the navigator's method for an activated search, and the story's tutorial for the search completes on it.
- A campaign command takes its amount after a space, and the campaign commands need the cheat mode, which ends that campaign's achievements.

## How it was verified

- Every new rule was seen failing first, with one slip: the key sweep's tests for the text box were written before the wiring, but first run after it, so they were not seen failing then. The break that leaves the field's keys unread turned 8 tests red, the sweep's among them.
- Each new rule was broken on purpose once in a scratch clone: step one 46 breaks, step two 45. Of step two's, one was not caught at first, Ctrl plus A taken for a letter's key, and two did not compile. A test was added for the first, the other two were written again, and the three were run once more. In the end all 45 were caught.
- 5886 tests pass.
- Verified on the development machine: three check starts with the build of d37e2a3 reached the main menu without a warning, a plain one, one that opened the console and one that opened the options. The console's check read the game's own field in the game: the completed command, with its cursor at 17 of 17.
- Nothing of this round has been heard in the game yet. The field tests list it.

## What left the field tests

- By the log: T4, the village's panel; T15, the notable's name in recruiting; X41, the steps of the story; M9, a story notice dismissed with Enter; F21, a battle's end; F22, a battle's start.
- By the owner's word, in part: A19 keeps only its question; P38 keeps the opening from another screen; X40 stays with a question.
- Contradicted by the log, and mended: F8, Enter on Ready, and M10, the encounter's menu after a talk. Both stay until a log shows them.
- New: A21, A22, M17, T16, P40, F24, F25, S38, X42, X43.

## Chosen by the assistant, and easily undone

- A key of a text field that moves nothing says where the cursor stands again, as NVDA does at an edge.
- Without a match the search's arrows say what was typed, without the hint.
- The row's word is "Search", for the magnifier on the game's box. It stands first on the home page and the lists, and after Forward on an entry's page, in the bar's own order.
- Home and End in a text field stay the game's, as they are, until the owner answers Q79.
- "blank" and "unselected" stay English until their family is translated; the backlog keeps them with the names of the signs.

## What stays open

- Q79, Home and End in a text field.
- The next round is the input system's stage two, keys you can change. It goes into the plan dialog first, with its two questions: which keys stay fixed, and whether an action may have two keys.
