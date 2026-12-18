# Round 150: text fields and a new character

Started 2026-12-18. State: open.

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

## Progress

- The owner's two logs are copied aside. The newest is of the build df76e4f, the last of round 149, and has two warnings: the slow opening of the sound output, and one from the watch on the engine's console.
- Research is done. Six subagents read the game's code and the log; their main claims were checked against the game's code of v1.5.7 and against the log.
- The round is cut in two steps. First the faults the log shows, which need no word of the owner's. Then what the owner's answers decide: F4 in character creation, a text box for names, the caret in a text box, the encyclopedia's search, Enter on the deployment screen, a guard for a box that opens under a run of keys, and when the input plan's next stage begins.
- Step one is built, one commit for each fault the log showed, each seen failing first:
  - the deployment screen speaks only once the game shows it, by its own flag (59551a6);
  - "Loading." is not said again after a key (a790c4d);
  - the formation line waits behind the order panel's list, which it cut off 1 to 6 ms after it began, four times in the log (c3ed5fd);
  - one troop is "1 troop" (37ccd70), and the game's three dots stay where a hint follows (43ed499);
  - a search result says its kind in the pages' words, "hero" and "troop" (ddd47cd), and Escape in the search leads back to the page where the game shows results, as the game's own Escape does (35d5077);
  - every typed sign is said by its name, so a backslash is heard (af04ed8);
  - the console's watch leaves the engine's window alone without a press of its key, and names in the log the keys something else took (a9e2939);
  - a part with no letter or digit does not pass for a screen's text, so the encounter's menu after a talk waits for its words (7bd6c42);
  - a menu's hint names only the panel that is there and the option Tab chooses, read from the game's code (fea3061);
  - a banner that names the person in its text leaves the portrait's name out (8214e95);
  - the review stage says that Enter continues, to the campaign options (59fa165);
  - "Hands empty." waits while an object of the scene is used (8e0d898).
- Each new rule of step one was broken on purpose once in a scratch clone: 46 breaks, all caught by their tests.
- Note 3.2.1, by the log: a typed backslash was echoed by the mod as the bare sign, which NVDA keeps quiet at its default level. A command that carries one comes back as unknown, and so does one with the amount joined to the name. Campaign commands need the game's cheat mode. The game's form is the command, a space, then the amount.
- The empty search list re-reads its whole hint on Up and Down. It goes with the search's new keys in step two.
- Against the field tests, by the log: T4, T15, X41, M9, F21 and F22 are shown whole. A19 and P38 are confirmed in part by the owner's word. F8 and M10 are contradicted.
