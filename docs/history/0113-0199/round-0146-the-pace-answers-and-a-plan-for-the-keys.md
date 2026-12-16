# Round 146: the pace answers, and a plan for the keys

Started 2026-12-16. State: open.

## The owner's notes

Given in the assistant's words, as always. They came after the five sound files of round 145. No session in the game came with them, so there is no new log.

On the five sound files, by their numbers:

1. Way one is the one to keep, the pace that follows the distance. Still, one of its signs could go: perhaps that very pace.
2. Both paces play the people one after the other, and that is what is not wanted. What was proposed under file 1 is to be tried, and judged from there.
3. Yes. This is nearer to what was proposed, and may be exactly it.
4. Yes, all of it could be told.
5. Yes.

Two notes beside them:

- **1.** An input system. The mod's keys have become many. Later a key may have to move, or a key of the mod and a key of the game may have to change places. Some keys may have to be kept from the game for a while: a combat mode in which J, K, L and I do only the mod's work, and not the game's journal, clan and inventory. A keyboard that is not QWERTY should work too. Asked for: an outline in plan mode, clean and efficient, in the code's present style.
- **2.** The mod's options screen is to have tabs, and to be moved through as the game's options and the appearance screen are: with Tab, and with the first row that the mod made for such screens, where Left and Right change the page. The controls need those pages too.

## What the research found

### In the mod's own code

- Nine key tables under `src/BannerlordAccess/Input` read keys, and each names its keys in its code. Nothing gives a name to what a key does, and no binding is stored. Two files outside that folder read a key too: the smithy's patch and the order panel's reader.
- A key the game also reads acts in both. The mod keeps a key from the game in two places only: under its own options screen, which takes the whole keyboard and pauses the game, and in the smithy, where a patch answers the game's own method.
- 157 lines of the source hold a spoken text that names a key, in 42 files. That is a count by a pattern, quoted texts with a key's word in them, and no proof.
- The options screen is one list of 21 options under four sections: 15 under Sound, 4 under Scenes, 1 under Speech, 1 under Diagnostics.
- The game's own key binding tab is not read aloud: the mod says "Not narrated yet" there. So a blind player cannot move a key of the game on the game's own screen today.
- A screen's tabs have their machinery already: a descriptor names how a tab is turned and what is said after it, Tab and Shift plus Tab turn it from anywhere, and the appearance screen and the kingdom screen have a first row on which Left and Right turn it.

### In the game's code, v1.5.7

- **One reader.** Every key read of the game's managed code goes through its static input class, and that class asks one object, anew at every call. The object stands in a private field of the type `IInputManager`. The engine sets it once, at its start. The game itself puts an empty one in its place while its on-screen keyboard is up. A search of every library in the game's folder for the field's name found it in the input library alone.
- **Typed letters** do not come that way. The engine hands them to the focused text field as a list of characters of its own.
- **One layer has the keys in a frame**, the focused one. The contexts of all other layers answer "not pressed".
- **The panel keys in a scene** are read in one method, the tick of `MissionSingleplayerViewHandler`: banner, character, inventory, encyclopedia, kingdom, clan, quests, party and fleet. Nothing of the game's own switches that reading off. Whether a panel opens or the game answers "Can't access" is decided after the key was read.
- **A fight, by the game's own word.** A mission has a mode. The game sets it to Battle when a fight begins: in a battle, as an arena's practice round starts, in a town's fights, in a hideout, in a tournament's rounds. It puts the old mode back after a town's fight. In the modes Battle, Deployment, Duel and CutScene the game refuses the panels.
- **The game's bindings.** They are kept in categories, and saved in the file `BannerlordGameKeys.xml` in the game's own folder for configurations. A player can move game keys only. A game key has one keyboard key and no modifier, and it fires whatever modifier is held. A game key's key can be changed while the game runs, and marked for saving; an event follows the save.
- **The game's key binding tab** takes the first key that comes up. A clash inside one group swaps the two keys and says so. A clash across groups is only noted in a tooltip. Changes hold on Done and are taken back on Cancel.
- **Names.** The game's key codes have the values of a keyboard's positions, and to name a key the game asks its engine for the key's virtual code. So the game seems to bind by position and to name by the keyboard's layout.

### Not settled by reading

- Whether the engine follows the keyboard's layout when it reads and names a key. The managed code hands that to the engine. A run has to show it.
- In which order the engine calls the game's four steps of a frame.

## Progress

The research is done. Next: the questions that have to be asked, and the plan, put to the owner in plan mode. Nothing of this round is built yet.
