# Round 156: the prisoners, and the game's keys

Started 2026-12-20. State: open.

## The owner's notes

Three notes on the build of 8c98d8a, which carries rounds 153 and 154, given here in the assistant's words.

1. The governor could be changed.
2. The warning at the edge of the area came, in a fight.
3. Prisoner lords in a town of the owner's could not be found: is there a way to talk to them, or must one walk through the dungeon?

The log was to be read for oddities and held against the field tests. Then the input plan goes on, though stage two has not been heard yet.

## What the log showed

- One warning: the sound output took 7093 ms to open, 4504 of them loading the library and 2447 opening the device. It is the twelfth slow opening (Q75).
- Note 1: the governor's list stayed open twice, a choice brought the game's question both times, and Escape said "Canceled." T20 keeps only Period on a hero.
- Note 2: in a siege, "You are leaving the area! 10 seconds. Back: behind you to the right, 1 meter", then "Back inside." S37 keeps the rest: staying out until the count ends.
- Note 3: in Poros's dungeon the brackets listed four guards and the door, and none of its three prisoners. Read from the game's code and files, v1.5.7: the game seats a prisoner lord only at a spot marked for prisoners, and that dungeon's eleven such spots lie 85 to 202 meters from its door. The mod listed people within 75 meters; the log shows the door 33 meters away at the farthest.
- Also read from the game's code, v1.5.7: the dungeon menu's panel lists prisoner lords but offers no talk on a prisoner, so a sighted player walks to the cell. The game's name markers, shown with Alt, mark every lord in the scene at any distance.
- A lone "." was spoken as the encounter menu came back after a talk on the map. It is the text of the game's menu "encounter_meeting", which stands during such a talk (read from the game's code, v1.5.7).
- The first bracket press in the dungeon held the game for 909 ms; in the siege the same press took 22 ms. The log cannot tell where the time went. Likely the game's path search, which the press asks for its first target.
- The attack timing log has riders' attacks now: 89 of its 247 lines.
- In the log as well: a project's row with what it is for (T17), "Already at Max" (T18), the reserve's line and its answer after gold was paid (T19), "Denars" in a menu's option (A24), and after Ready the battle's orders before "Combat mode on." with no "No formation selected." (F27). Not opened: the Controls tab, the election, a war's panel.

## What was decided

- Note 3: everyone the game's name markers mark is listed at any distance, lords and prisoners among them; everyone else within 75 meters, as before. The owner's word.
- Stage three: a new key for one of the game's actions is changed and kept as the game's own Keybindings tab does it, in the game's own key file. The owner's word, after the two ways were weighed against each other.
- A key that another action of the same group of the game's has is swapped, as the game does, after a question. The owner's word.
- Backspace on a row of the game's, and "Put all keys back", put back keyboard keys only, the mod's and the game's; a controller's never. The owner's word.

## Progress

- The record is opened. The answers are in `docs/DECISIONS.md` and `docs/INPUT-SYSTEM.md`.
- Next, tests first: a menu's text of signs alone is left unsaid; the named people at any distance; then stage three, the game's keys on the Controls tab, and the mod's lines that name a key of the game's.
