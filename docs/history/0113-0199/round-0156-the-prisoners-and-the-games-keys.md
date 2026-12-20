# Round 156: the prisoners, and the game's keys

Started 2026-12-20, finished 2026-12-21. State: finished.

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

## What was done

- The record was opened with the notes, the log and the answers: 96a7352.
- The lone ".": a menu that comes back is named by the first part of its text that says something, as round 150 ruled for a menu's opening, and with none nothing is said. d7ef938.
- Note 3: everyone the game's name markers name is listed by the brackets at any distance, prisoner lords in a dungeon among them; everyone else within 75 meters, as before. The names are read from the game's own marker list, whether Alt is held or not. Pulses keep their reach of 60 meters. 46859c3.
- Stage three of the input plan, its first step: the Controls tab lists the game's own keys after the mod's, as the game's own key tab lists them for the keyboard, in its groups and words. A new key is judged, swapped within its group after a question, and kept in the game's own key file, as the game's tab does on Done. 8b3453d.
- The first check start ran the game's explanation of a key into the default: "Charge Forward The default is W." The two are now joined as sentences. 6217a37.
- Stage three, its second step: where the mod names a key of the game's, it names the one the game binds now, in the words of its options. That is the order panel's overview, a formation's card, a set's and an order's key and Return, and Space in a wait. Such words stand as written while each key has its default, and are left out where the action has no key. 5925667.
- The status, the backlog and this record: the round's last commit.

## What was verified, and how

Verified on the development machine:

- Each new test was seen failing first, and the whole suite ran before each commit: 6297 tests at the round's start, then 6300, 6315, 6358, 6359 and 6369.
- Breaks on purpose in a scratch clone, each rule broken alone: 6 for the menu and the people, 17 for the Controls tab, and 19 for the spoken keys. Each was caught.
- Check starts on the build of 6217a37, and again on the build of 5925667: the main menu, no warning, and the game closed by itself each time; the console's check passed. The options check read 47 keys of the mod's and 91 of the game's on the Controls tab, the first of the game's "Move Forward: W" under "Action, the game's keys", and Period on it "Up Double Press: Charge Forward. The default is W."
- Before each push, every commit not yet pushed was built and tested by itself, the commits were compared, and the privacy scan ran. Its only findings are the hooks path in the repository's local git settings, which a push never sends.

Not verified:

- Nothing of the round has been heard in the game: A32 to A37, F28 and S39 await the owner, and S37 and T20 in part.
- The order panel's reading of the keys it shows runs only in a battle. Its words are tested; its reading of the game's panel is not, offline.

## Measurements

- The owner's log: 5985 lines, 4003 of them spoken, and one warning: the sound output's twelfth slow opening, 7093 ms.
- The game's own key tab lists 91 keys for the keyboard, in the check start's options check.
- The first bracket press in the dungeon held the game for 909 ms, and a siege's took 22 ms.

## Left open

- Q97 and Q98: two choices made while building the Controls tab, put to the owner as the round ends.
- Round 155's answers are built in a round of their own: `docs/DECISIONS.md` marks them "To build".
- Where a slow bracket press spends its time: the backlog.
