# What could be built

Candidates for later rounds, by area. Opened when new work is proposed. What the owner has to decide first is in `docs/OPEN-QUESTIONS.md`; what they have already decided is in `docs/DECISIONS.md`.

New work and refactors are chosen from what the owner is testing where they are in the game. Other places get offline tests only.

The game's screens have a part of their own, `docs/BACKLOG-SCREENS.md`, and so have the languages, `docs/BACKLOG-LANGUAGES.md`.

The number in brackets is the round whose record has the details.

## The plan in progress

`docs/PLAN-ROUND-169.md` has twelve steps with their state, from the review of round 169. Part one, five steps, needs no check in the game: the status, the tests, the order of speech, one check start, guards. Part two, seven steps, cuts the largest classes, and each step waits for the owner's word.

`docs/PLAN-2026-12.md`, the plan before it, is done since round 144. It had eight steps: the documents; tooling; one shared piece for the sound systems; tests for the screens no test runs; research on translation and on an unattended tour in the game; the mission behavior; wiring; the screen builders.

- The input system: `docs/INPUT-SYSTEM.md` has its stages and where each stands. [146]
- Alt as part of a key a player chooses, left out in round 153: Left Alt is the game's Show Indicators in a scene, and on many keyboards Right Alt comes with Ctrl. What goes before what then needs the modifiers counted first; a comment in `src/BannerlordAccess/Services/KeyChord.cs` marks the place. [153]
- The unattended tour's next parts: the tabs of a screen, by the owner's choice; then the campaign's options and the mod's own options screen. `docs/UNATTENDED-TOUR.md` has what the first tour leaves. [131]
- When the root cannot be made, the start writes why and no part of the mod runs. Before round 132 each part made before the failure went on running, speech and the screens' narration too when they were made by then. Whether speech should start on its own first is open. [132]

## Sound

The plan and its state are in `docs/SOUND-ENGINE.md`. Next pieces:

- Pulses are built, and their first numbers come from the owner's ear: four at once, and one and a half seconds for all who are no enemies. How fast an enemy's go beside the player, and how far they reach, are named numbers that wait for the field. [143, 144, 149]
- A limit on pulses' two reads of the scene, if the log's lines ask for one. A look walks every person of the scene four times a second, also in a battle of hundreds; whether the game offers a cheaper way to ask for the people near a place has not been read. [144]
- One clock for sound that never goes back. Pulses, the beacon, the sweep, the watchdog and the director's holds read the computer's clock; when it is set back while the game runs, a hold or a next beat lies ahead of it, and the system waits out the difference. Pulses' rule of 40 milliseconds no longer waits so, since round 144. The mend at the core is one clock behind the seam they all have. Found by reading the code; no session has shown it. [144]
- The path beacon's cost line still says "in the last minute or less". Its minute is the computer's and runs on while the game is paused, so the line can count reads older than a minute. Pulses' lines give the seconds of their stretch since round 144, and the beacon's could do the same. Its averages are right either way. [144]
- Battles recorded to a file while a fight goes on, and replayed in the tests and as listening tests. [100]
- A sound of its own for each kind of thing that is no person: a door, a seat, an item, a horse. Today they share the ping. [111, 121]
- A second look at the three sounds for people: the owner calls them a good start and not yet perfect. [122]
- The hearing quiz's later forms: height and distance; the two headphone renderings scored side by side; turning to face a hidden sound; speech against a crowd of sounds. [106]
- What is in the way: a person, something solid with its distance, a person on the next stretch of the path, the test for being stuck. The research is done: "The walk that stopped" in `docs/history/0113-0199/round-0121-sounds-for-people.md`. The owner's word is to measure first: the log's "Way to" lines. [94, 121]
- The first stop with both ways in the log came in round 136, at a town's gate. The owner walked on and pressed M, and nothing changed until they turned and went around. From that spot the way without width runs through a point that the way for the body's width leaves out; the second steps aside first. In that town all 21 ways differed for the body's width, so a difference alone tells nothing; more stops decide it. [136]
- A second stop with both ways in the log came in round 154, on the way to a person in a castle's keep, with M four times from one spot. As at the gate, the way without width turns at a point 0.6 m away that the way for the body's width leaves out. The second steps 0.9 m aside first and is 1.2 m longer, 10.47 m against 9.30. The log cannot tell whether the character had stopped against something. [154]
- Warnings for attacks, gated by the attacker's own target. [105]
- Plain stereo evened out: the mod corrects a cue's level by direction in that rendering, held by a test through the real library. The numbers are in `docs/SOUND-ENGINE.md`. Noted for later by the owner's word. [143]
- From the Grim Dawn mod, for what is in the way: tones for where the walkable ground ends in each direction, a sound of its own for a way that is straight, bent or missing, and things in sight before things out of sight. The game's calls for each are in round 143's record. [143]
- A script that turns the attack timing log into numbers: how long a wind-up lasts, whom each attacker was after. The earlier ones were written for one session and are gone. [105]
- Switching the rendering while the game runs. [111]
- Opening the sound output before the first scene, where a cue is on from the settings. The output has taken three, four and eleven seconds to open, and the first tick or sweep of a session waits for it. The log now names each step. At one check start, of 1508 ms: 1145 ms loading the library file from the game's folder, 194 ms making and writing the library's settings and ear data there, 167 ms the device, its ear data and its context. Why the loading is slow is not known; a session with a slow opening has to show the same before anything is moved or loaded early. [124]
- The same opening, measured again on the development machine. Loading the library file took 462 to 1265 ms at four starts, and each was the first start after a deploy had written the file again. At two later starts, each with no deploy since the start before it, it took 48 and 8 ms. A deploy writes the file anew each time, and the file is always the same. Not built: the deploy could leave an unchanged library file alone. [125]
- The owner's next session was such a first load too: 732 ms, of the 969 ms the output took to open. Whether the openings of three, four and eleven seconds were such loads is still not known: none has come back since the line names the steps. [126]
- Two more such first loads, at the check starts of round 127 on the development machine: 1416 and 1572 ms, of the 1844 and 1939 ms the output took to open. They lie above the range of round 125. [127]
- The owner's session of round 136 was slow for another step: 3523 ms to open, of them 2602 ms making and writing the library's settings and ear data in the game's folder, and 761 ms loading the library. The session before it took 25 ms for that step, and one check start 194 ms. [136]
- The owner's session of round 144 was slow in that same step: 12342 ms to open, at a tavern's start, of them 10801 ms on the library's files and 1322 ms loading the library. The step wrote two files that are the same at every start. On the development machine making the ear data takes 1 to 5 ms and writing its 80159 bytes under 1 ms. That the writes took the time was a guess, and round 145's session speaks against it. [144, 145]
- Since round 144 a file that is already right is left alone, and the log says which were written. It did not cure the slow opening. The owner's session of round 145 was the slowest yet, with both files left as they were: 16310 ms to open, at a tavern's start, of them 6903 ms on the library's files, 7900 ms loading the library and 878 ms opening the device. [144, 145]
- What the two slow steps share: each reads files in the game's folder, and each ran while a scene had just started. The cause is not proven. Since round 145 the step on the files says what each of its five parts took: making the folders, composing what the two files hold, comparing or writing them, deleting the library's old log, and naming the settings to the library. The next slow opening then tells the processor's work from the wait for the drive. [145]
- The opening in round 158's log, the thirteenth slow one, is the first that names a slow part among the five: 8524 ms, of them 5056 loading the library and 3106 on its files, where deleting the library's old log alone took 3065. Composing and comparing the two files took 38. A deletion has next to nothing to compute, so that step waited, for the drive that the game lies on or for something that watches its files. The log cannot tell the two apart. [158]
- What that opens, not built and to be weighed: the library's own log beside the player's files, and the library loaded from there too, so that neither step touches the game's folder. The opening of the device, slow in rounds 154 and 156, is another matter. [158]
- On the development machine the output opened in 764 to 1939 ms at six check starts, the last of them in round 145 at the main menu: 902 ms, of them 38 ms on the library's files and 655 ms loading the library, which was its first load after a deploy. The five parts took 0, 4, 14, 18 and 1 ms there. [124, 127, 144, 145]
- Opening the sound output at the main menu is built and off, by the owner's word of round 145: why the opening is slow is to be understood first. A line in the mod's settings file switches it on by hand, and no row does. Where its switch lives once it is on for good is Q75. [145]
- The hearing quiz and the options screen's sound preview have a cue made as it is first played, on the game's thread, unless another system has made it: 0.05 to 0.3 seconds, once for each cue. Both play where the game stands still, at the main menu and under the options screen. A supply of their own, like the beacon's and the sweep's, would have the cues made beforehand. [125]
- The options screen's sound preview, in one narrow case: a sound is chosen while the sound output is still opening, and the screen is closed and opened again before the output is there. The sound then plays once into the reopened screen. Its comment says that none plays once the screen has closed. Shown by a test in a scratch clone; it is as old as the screen. Forgetting the choice as the screen closes would mend it. [125]
- Noise in a cue sound, such as a hiss or a breath: the synthesizer has none. Since round 121 a cue can swell, be rough or be a chord. [103, 121]
- The library's cheaper binaural modes for crowds, not tried yet. [102]
- More measures that stand in for hearing: which directions would be confused; how much a crowd of cues covers speech. [103]

## Options screen candidates

Each is one entry in `Narration/ModOptions.cs` and one consumer.

- The path beacon's own volume; how wide "on course" is.
- The sweep's pace, its pause before what is behind, how many things it plays.
- How many people pulse at once, how fast beside the player, and how far pulses reach. [144]
- What Period reads, said by itself behind the row, so that nobody has to press it: the owner's idea, for later. It came from the details of a person and a party beside a menu. [167]
- How much the pitch drops with distance.
- What F acts on: the latest choice from either list, or the nearby list only. [94]
- Screen type words such as "Dialog" and "Selection" before a screen's own text, or not. [94]
- The loading line: off, the start of a load, or its start and its end. [96]
- How a direction is worded: the word with exact degrees as today, or another style. [2026-07-17]
- What Space says after it moved something: what was done, as today, or nothing, as before round 147. [147]
- How long an arrow is held before it goes on, and how many steps a second it then takes: half a second and ten today. [149]
- Whether an objective, a hint and the like are said again after a held key cut them off. With NVDA's "Speech interrupt for typed characters" switched off nothing is cut off under a letter, and the second time is one too many. [149]
- Home and End in a text field: the mod's jump to an end, as since round 151, or the game's own move, one letter first. [151]

## The campaign map

- What `tools/dev/unknown-screens.py` still names and a player could miss, held against the game's code, v1.5.7: the game's own popup for a new key on its options screen, whose keys the mod's Controls tab has; and a ship's page of the encyclopedia, shown only where a module brings ships (`KeybindingPopupVM`, `EncyclopediaShipPageVM`). [159]
- The Retreat, the place at the foot of Mount Erithrys where the player's character can retire or hand over to an heir, is in no list of the brackets, so G has no way to it. Steering there with the arrow keys does not help: the game opens a place only for a party that was sent to it. So with the keyboard nobody can retire. A row of its own while the map shows the place would do, as a hideout has. Read from the game's code and files, v1.5.7. The owner's answer to Q104: it waits here for now. [160, 161]
- A campaign in which the mod's Enter closed the first execution of the search for the family, before round 159: the button's deed did not take place, and the talk with the brother opens from it (`RescueFamilyQuestBehavior.OnGalterExecutionIsDone`). So the quest may stand still there. Read from the game's code, v1.5.7, not seen in the game. Nothing is built for such a save. [158, 159]
- Behind a story notice a game's time key that a player moved to another key, and a scene's own keys, are silent. So is Escape where the notice has no "Forget It". The game reads none of them there. [158, 159]
- A "Your parties" travel category from the game's tracker list: the clan's parties, caravans and the kingdom's armies anywhere on the map. The owner ranked it above the rest of this list. [90, 91]
- Battle sites and wreckages as a travel category. [88]
- A menu that turns into captivity in place, as at a surrender, is read before the game starts its wait, so its hint may lack Space and the map (M18). [152]
- Typing the world seed on the campaign start screen. [88]
- Ferry and mooring menus: generic menu narration should cover them; confirm when met. [88]
- A bracket press on the map builds the row of every settlement to say one of them. The first press of one session took 474 milliseconds. Since round 158 the quests are read for the places in view only; the log's "Slow key press:" lines tell what a press takes now. [121, 158]
- Space beside a destination while time is paused: where the party arrives within the tick after the key, the mod reads the time once the game's time mode is Stop again, says "Paused.", and the town's menu follows. True when read, it sounds like a refusal. Seen at one town in the logs of rounds 136 and 138; older logs, with the arrival a few ticks later, said that time ran. Which call of the game stops the time on the way into a town is not read yet. One cure is to say nothing once a menu has begun. [138]
- Following a party with the camera (Alt with a click), tracking one, and a parley from afar (Ctrl with a click): the game has them for the mouse, and the mod has no key. The tooltip's lines about held keys are left out until then. Read from the game's code, v1.5.7. [158]
- A sound for a party that comes into sight, in the place of its line or before it. [158]
- Where a followed party went: "Temion's Party entered Poros." The game's figure vanishes at the gate, and the mod says "out of sight" for both. [158]
- Whether an enemy in sight comes nearer or rides after the player. The game's tooltip says what a party in sight is doing; Period reads that. [158]
- The parties that joined an army have rows of their own under Parties, though the screen shows no name for them. They could be left out, or stand under the army. [158]
- The tooltip's longer view, behind the key that the tooltip itself names: Period reads the shorter one. For a far town that the player knows nothing about, only the longer one has a line for its troops, with question marks and so with a size. Read from the game's code, v1.5.7. [158]
- After an assault that ended without a winner, the siege's menu said its old text and then its new one, one right after the other. Seen once, in round 158's log. [158]
- A sound of the mod's own for a notice of the map, beside the game's. Left out of round 158. [158]
- The notice of a clan member held in a blood feud: its click marks the settlement on the map and moves the camera there. Under a menu only the mark is left, and nothing says it. [158]
- A settlement that comes to the player by a barter is told by its notice too, though the player has just made that barter: what the game gives with the notice does not tell it from one that falls to the player without a word. [158]

## Scenes

- Riding guidance beyond the beacon; a door needs a dismount first. [98]
- A key that sets the game's "Lock Target" on the chosen enemy. [107]
- The weapon in an enemy's hand as a status; enemies beyond 75 meters; enemy formations as targets; the player's own troops apart from allies. [105]
- The weapon wheel that a held U opens. [96]
- "Nothing to interact with nearby." while the character is on the way into a seat. It is true for that moment: the game offers the seat's own action once the character sits. The line could wait for that. [147]
- F names a trainer of the tutorial by the game's name, "Training Master cannot be talked to right now.", after the lists and "Reached" said "Melee trainer". The look at them says the game's name too, as the screen does. The words of `Services/PersonNames.cs` could serve F's answers as well. [149]
- A "ground lookup" in a scene: slope, water, surface. [84]
- "No walkable path" one to two meters from a fighter at an arena's edge: three lines in one log, and the beacon said "Reached" right after. Round 145's log has six more from one spot at an arena's edge, in a practice round: "none, the game says no, between two faces", for three of the four enemies there. The bracket list said "No walkable path found" for all four. The body's width changed nothing. In the same fight ways were found from a spot 6.2 m away, 42 seconds before; in an earlier fight in that arena, one from 1.2 m beside the spot. [129, 145]
- That spot, read from the arena's files outside the game and not checked against the running game: it lies over no face of the floor, in a notch of the mesh at the foot of the platform's wall. The platform's nearest face is 0.04 m away on the flat and 7.03 m up; the floor's nearest is 0.46 m away. Five arenas have two such parts that no way joins, and one has seven. So the game very likely names the platform's face for the start. [145]
- Since round 145 the line says on which island each face lies and how high, and what the game answers from the body's own place, which is how the game asks for its own people. The mend follows the first such line: ask from the body's own place, or look for the nearest face within a height. The game has a call for the second, and its own code never uses it. [145]
- A scene in which you sneak shows what the mod does not say. In a prison break and in the hideout you enter unseen: over each enemy how alarmed they are, and while one is alarmed "Mission will fail in:" with the seconds left to deal with them. In disguise, and when you follow somebody: how much you stand out, "You are suspicious" at its most, and "You are about to lose the target." Read from the game's code, v1.5.7 (`MissionAgentAlarmStateVM`, `MissionStealthFailCounterVM`, `MainAgentDetectionVM`, `MissionLosingTargetVM`). [159]
- The training field's panel shows more than the mod says: the steps of the training, each with what is done, and a timer. Read from the game's code, v1.5.7: `ObjectiveItems` with `ObjectiveText`, `IsActive`, `IsCompleted` and steps of their own, and `TimerText`. Each step could be a line of the panel's declaration (`ScreenDescriptor.OverlayLines`). [149]
- Real words for the animations the log still names as unworded. [94]
- Whether the game gives a person's number in a scene to someone new once that person is gone. The mod finds a person again by that number alone: for tracking, for the brackets and for pulses. If a number comes back within one scene, a tracked person who left could become someone else without a word. Not read from the game's code yet. For pulses the harm would be a quarter of a second at the most. [144]

## Battles

- The troop deployment mode: a mode of its own beside regular play and combat, by the owner's word of round 153, for the time before a battle in which the troops are placed. The game's keys and the mod's there would each have one owner, as in a fight. What the game has for it, the rows and the keys proposed, and the steps are in `docs/DEPLOYMENT.md`. [153, 162]
- Siege deployment in the order of battle: which engine stands on which place as an assault begins. It belongs to that mode and is its next step, now that the engines are chosen on the campaign map. [88, 158, 162, 163]
- On a battle's deployment screen Space presses the mod's row, and while it is held it also lifts the game's camera (its key 14, read by `MissionScreen` in the game's code, v1.5.7). For that mode to settle. [160]
- The screens that pass unspoken: the health and ammunition readout, the kill feed, the leave prompt, the spectator controls after falling. [69]
- The hint, the story's notice and the news still speak at each change event, and leave a burst of changes to the scheduler's window for repeats. Whether they should wait for the frame, as the objectives, the scoreboard and the battle orders do, is not looked into. "Loading." must not wait: a load can hold the frame. [129, 149]
- The scoreboard is read in totals: for each side who remains, who died and who is wounded. The board also counts who fled and who can be upgraded, and has the same numbers for every party and every troop. [149]
- Formation filters on the deployment screen; formations as navigation targets. [67]
- If F12 shows the line of Charge heard twice: leave the game's own line of an order unspoken where the mod says it, for Move, Charge and Engage. [134]

## Screen readers

- What the mod says by itself under a held key is cut off at the key's next repeat (read from NVDA's source). Only the overlays' lines are said again: the arrival at a target while W is held, what the player's body does and the game's message log are not. One rule for all of them would be to say again, as the key comes up, what came in the last two seconds or so. The manual names NVDA's setting that helps. [149]
- Screen readers that Tolk does not know (ZDSR, BoyPCReader, PC-Talker): a speech provider of the mod's own behind `ISpeechProvider`, or a move to a library that knows them. Needs someone who runs one. [104]
- How Prism, the speech library the owner plans to move to, speaks a sign alone, and whether it can ask the screen reader for a single character, as NVDA's own echo does. Round 152 sent a sign as itself, and NVDA left most signs silent at its default level of punctuation. [154]

## Before a release

- A beta choice in the setup program: the newest build of the main branch in place of the last release. Weighed in round 115: worth doing once the repository is public, since a private repository's files need a sign-in, and once there are testers. [115]
  - First form: pre-releases published on the owner's word, and a checkbox that takes them.
  - Builds of every commit, published by themselves, only after continuous integration exists and runs the privacy scan of built files on each.
  - Against it: a broken build can silence speech until the player switches back, so the way back to the last release has to be one spoken step.

- The time before each line of the log is written by the culture of the thread that logs. Tried outside the game: under another culture the same call writes it another way. The line "Build:" writes its time one way everywhere, so the two would not match in such a log. The setup program's log writes its times the same way. Not read: whether the game sets a culture of its own. Writing every time one way changes what a log shows, so it waits for the owner's word. [127]

- The sound library's lines without its log file. Asked of the bundled library itself, v1.25.2, on the development machine: its lookup for its own functions, `alcGetProcAddress` with no device, gives one named `alsoft_set_log_callback`. The library's file does not export that name. By its name it hands the library's log lines to the program that asks.
  - Not read: what it does, whether the lines that the library writes at its start arrive that way, and whether the file is still needed then.
  - If it holds, the library's own log need not be written, and no file would name a sound device. The owner's word in round 128 was a sentence in the manual, so this stays here as what could be built before a release. [127, 128]


The checklist is in `docs/BUILDING-RELEASE.md`, under "Before a first public release".

## Code, deferred from the review of round 112

- Two extractions from the coordinator: the search session and the popup mechanics.
- Fakes that are written again in many test files.
- A second assembly, so that the compiler keeps pure code and game-facing code apart.
- Grouping the descriptor's options.
- Interfaces and fakes for the adapters that have none.
- A pass through the history for explanations a player would want and that only the record holds.
- The setup program has no log service, and the guard over the catches does not read it. A few of its 29 catches keep silent on purpose, most with the reason beside them; four files, `Speech.cs`, `SteamClient.cs`, `Core/ModuleManifest.cs` and `Core/ReleaseFeed.cs` under `src/BannerlordAccess.Setup`, have some without one. [164]

## Code and tests, deferred from the review of round 169

`docs/CODE-REVIEW-ROUND-169.md` has the findings, and `docs/PLAN-ROUND-169.md` what is built of them. These are the smaller ones that no step of the plan takes up.

Tests:

- Five tests repeat what another one holds: a row past the end, in the party roster's list and in the recruitment's; the practice panel's first step; the scheduler's first announcement; the achievements' switch. And the row for leaning on a wall stands twice in the words for what a character does. [169]
- What the mod's own screens share is tested once for each of five screens: that something else may refuse to let one open, and that Slash and Escape close it. It belongs to the tests of their base. [169]
- 22 members of the tests' stand-ins are read by nobody, and 5 of their setters are used by nobody. [169]
- 21 types of the game besides the selector have more than one stand-in in the tests. [169]
- Four tests hold exact pieces of the code that chooses a thing's sound and a character's list, in three files. A harmless rename fails them, and a value that is worked out right and then not used passes them. Better, when that code is next touched: the choice in a pure class, with a test. [169]
- A third setting of the test run, tests without a domain of their own, would save about ten seconds more. It needs 64 test files changed, so that they ask their own assembly for their folder; a guard that no test asks the domain; and the cause of one memory check that failed in one of 12 runs with it. [169]
- What tests only read, prepared once, and two long classes split: 2 to 6 seconds. The game's snapshot for the tests of the game files' script; the scratch repository of the push scan's tests; the names of the game's members; the repository's folder, asked of git once; and the three real runs of the check of each commit in classes of their own. [169]
- Hints for three rules of the privacy scan that run their pattern on every line. Over the whole repository: 9.4 seconds where it takes 11.7, with the same hits. The scan before a push gains too. Each hint needs a test that a planted hit is still found. [169]
- The listening files' tests in three classes, and fewer rendering threads there. Written down, not measured. [169]
- Three test names say other than their test asserts, all among the tests of single keys. [169]
- The reads by name outside `Narration`, in the adapters and the hooks, stand mostly in no exact test: 35 of the 40 that a helper held against the game by hand. All 40 are in the game, v1.5.7. A table of type and member that a test walks would fit there, since those adapters have no stand-ins. [169]
- The guard for the code that works without the game is a pattern. A check by the runtime over all of that code would be a proof: every type is made ready to run, and none may ask for a library of the game's. Tried once: 1,077 types and 6,521 methods in 3.3 seconds. [169]
- `tools/privacy-scrub-check.py` is held by no test. [169]
- `tools/compare-commits.ps1` knows a file by the lines that name it in a change. So a binary file, a pure rename and an empty file that two commits change are not listed, and a name with a space is printed with a tab behind it. And `-Round 7` takes a commit whose body, not its subject, has a line that begins "Round 7:". None of this has happened in this repository. [169]
- `tools/dev/game-api-diff/resolve.py` tells a path that leads through a type like the game's selector of something as missing, though it is there. [169]

Code:

- A sound that moves, stops or loops stands on the sound device's seam, and nothing in the mod calls it. Whether the warnings in a fight need a sound that moves is asked when step 5 of the sound plan is designed. If not, the three leave the seam and its stand-in, and stay on the device for the listening files. [169]
- 15 small members that nobody uses, or tests alone, among them the speech controller's `IsReady`, the quiz score's `Replays`, the registry's `overwrite`, and a log field that is written and never read. Two more stand on seams, and nobody asks through them. [169]
- The five settings of the tabbed options' description keep their first value everywhere. They can be constants. [169]
- The clan screen's table of labels has one row since the money rows left, and a column that is always true. [169]
- The order panel's name stands as a text at one place of `src/BannerlordAccess/Hooks/SceneOrders.cs`, where the same file elsewhere uses the catalog's name for it. [169]
- The sound device borrows the speech library's class to load a library, against that class's own comment. [169]
- Five summaries stand above another member than the one they describe, all in the source. [169]
- 15 comments tell what was overtaken since: a settings file that falls back to its defaults, a slaughter still to be thought through, the game's keys waiting for a later round, and field-test names that are on no list any more. They go with the rule for comments of the plan's step 5. [169]
- F11 gets no answer while the sound output is opening for another part of the mod. The pins of step 3 found it, and no test holds it. The mend is a spoken line, which the owner hears first. [169]
- A line is cut off by another of the same frame in six places, which the pins of step 3 hold as the code has them: the map's first line by a time key's answer; the name of the screen that is back by a status key's answer; in the hearing quiz, "Left, then right." and a direction's name by a key's answer; and a screen's name by "Options closed." or by the notices' closing line, where Escape falls into the frame in which that screen comes. Each needs a key in the very frame of the other line. [169]
- A menu over the map is asked nine times a frame whether it shows a row. The pins of step 3 found it. [169]
- The check of a declaration at registration does not look into the declaration of its search, as it does into the others inside it. [169]
- The guard for the engine's sentences reads the files of the engine's central class. The navigator of grids holds one sentence of its own, "Nothing to do here." [169]
- Both checks at a check start write into the log whether the engine was paused, and nothing judges those lines. [169]
- U on a worn thing says "Unequipped" without looking whether it came off. Read from the game's code, v1.5.7: the game takes nothing off where the character shown is not the player and the thing cannot be transferred, as with a companion's equipment in a warehouse. Not checked in the game. The mend changes what is heard there, so the owner hears of it first: Q135. [169]

The check start and the developer scripts:

- The second critical reading found fifteen things in the newest scripts and guards, and none is mended. `docs/CODE-REVIEW-ROUND-169.md` has them in its section 7, the worst first, each with what a mend needs. The first five are faults of the script for the three checks and of the break script, and come before either is leaned on without reading its output. [169]
- Six ways a check start can fail are held by no test: no new session begins in the log; the game ends before the main menu, or the time runs out; the question about safe mode; a game that runs already; the wait for a tour's end; and a sound device's name found through the sound library's own log. And nobody reads how the game's own process ended. [169]
- A check start closes the first program that bears the game's name. It refuses to begin while one runs, so that program is its own, unless a second game is started while the check runs. Holding the process that the start saw come up would close that gap. Not built: no test without the game can hold it. [169]
- The check start's script looks for NOT outside double quotes, and so leans on the mod writing that word before a line's first quote. Every such line of the three checks does, by reading, and no test ties the two. [169]
- The tests that read logs run the whole of `tools/smoke-start.ps1`. Only its own conditions and the stand-ins beside it keep a process command of a later hand from running in a test. A look through the script's commands before it runs, as `CloseBannerlordScriptTests` has for its file, would hold that. [169]
- The guard for comments reads `src` alone. The tests and the tools have comments that tell history as well, and no list holds them. [169]
- A silent helper that sets `EnterPressesMainRow` is refused with `HasMainRow` named as well: the refusal asks the getter, and not what was written. Only a developer reads it, and a test pins it. [169]
- `Hooks/OrderPanelNarrator.cs` speaks the one word "Back." where it is written. The count of sentences in the code that needs the game does not see a single word. [169]
- The tests have three readers of C# code, and the pattern for the log's calls stands twice: `EveryCatchLogsTests`, `FoldersInOrderTests` and `GameFacingText`. One would do. [169]

## Things to check when their time comes

- A program can clear empty folders out of the temp folder. A repository that was just made has only empty folders for its objects and its branches, and without them git sees no repository. The per-commit check gives each of its clones a branch since round 164. Not covered: the moment between a test's own `git init` and its first commit (`ScratchRepository`, `UnpushedScanTests`, `ManyScriptsFolderScanTests`, `DevToolsTests`). A test failed so once, and passes when it is run again. [158, 160, 164]
- When the game's dialog for a text is next touched: `INameDialog` and `NameKind` ask for an amount as well since round 158, and a name such as `ITextDialog` would be truer. [158]
- When the fleet panel is narrated: what U does in naval scenes, and whether the muted fleet message still tells the truth. [98] And the edge of a naval scene's area: the game measures it from the ship, the mod from the player. [149]
- After a game update: the method in `docs/BUILDING.md`.
- When the mod's start is next touched: it names the sound library's folder by the word `Logs` itself, and the mod's log names its second place by a constant that holds the same word. The two are one folder today, and the manual and the check start rely on that. One name in the code would keep them one. Read in round 128, and left: that round changed no code of the mod. [128]
- When a bracket press is next slow: the "Slow key press:" line could say how much of it went into the game's path search for the first target. The first press in a large dungeon took 909 ms, where a siege's took 22, and the line could not tell. [156]
- When the log's key lines are next touched: Escape's presses, as Space and Ctrl are logged. In round 154's log the pause menu came 0.17 s after the event log closed, and one press could not be told from two. [154]
- A thread of its own for the log: when a session's last line counts lines over 50 ms on the game's thread although the log has left the game's folder. The first session with a scene counted none over 1 ms, with the log in the local app data folder; from round 126 on it lies under Documents. The design that was weighed is in round 124's record. [124, 126]
- A count of long frames in a scene, in the log. Without it nobody can say how often the game itself stands still for a quarter second, and so what a held line of the log adds to that. [124]
- The settings file is read and written on the game's thread at each change: Ctrl plus M took 223 ms once as the beacon went off, and 23 ms in the session before. It lies in the game's folder. When such a line comes again, a write off the game's thread, one at a time and the newest last, would take it away. [134]
- A test that failed once. One commit of round 113 failed one test when it was built and tested by itself. It passed in 17 more runs of that commit and in 9 of the next. The tool had kept no output, so the test is not known. `tools/dev/check-each-commit.py` now names the tests that fail and keeps each run's output: when it happens again, read the name there before anything else. [113]
- It happened again, once, in the check before a push of round 146: `Moving_a_voice_and_playing_on_a_free_one_take_no_memory`, in `tests/BannerlordAccess.Tests/Audio/OpenAlMotionTests.cs`, at a commit that changed a document only. 4528 bytes for a thousand moves, where the test allows fewer than 256. The same commit passed when it ran again. Ruled out by measuring: that the runtime counts a thread's memory wrongly while other threads collect, and that other sound devices opened beside it take part. The cause is not known. [146]
- Not checked: an error of the sound library at some of the moves would take memory, since its line for the log is made at each one, also where it is written once. Since round 146 the test's failure says what the device logged. [146]
